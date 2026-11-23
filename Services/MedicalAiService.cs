using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace HospitalManagmentApi.Services;

public class MedicalAiService : IMedicalAiService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MedicalAiService> _logger;

    public MedicalAiService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<MedicalAiService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;

        if (_httpClient.Timeout == Timeout.InfiniteTimeSpan || _httpClient.Timeout > TimeSpan.FromSeconds(30))
        {
            _httpClient.Timeout = TimeSpan.FromSeconds(25);
        }
    }

    public async Task<MedicalTriageResult> AnalyzePatientCaseAsync(
        string patientName,
        string? medicalNotes,
        string? appointmentReason,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["OpenAI:ApiKey"];
        var model = _configuration["OpenAI:Model"] ?? "gpt-4o-mini";

        if (!string.IsNullOrWhiteSpace(apiKey) && apiKey.StartsWith("sk-", StringComparison.Ordinal))
        {
            try
            {
                return await AnalyzeWithOpenAiAsync(
                    apiKey,
                    model,
                    patientName,
                    medicalNotes,
                    appointmentReason,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "OpenAI triage unavailable ({ErrorType}: {ErrorMessage}). Falling back to local analysis.",
                    ex.GetType().Name,
                    ex.Message);
            }
        }
        else
        {
            _logger.LogInformation("No valid OpenAI 'sk-' API key configured; using local triage fallback.");
        }

        return AnalyzeLocally(patientName, medicalNotes, appointmentReason);
    }

    private async Task<MedicalTriageResult> AnalyzeWithOpenAiAsync(
        string apiKey,
        string model,
        string patientName,
        string? medicalNotes,
        string? appointmentReason,
        CancellationToken cancellationToken)
    {
        var prompt = $"""
            You are a clinical triage assistant. Analyze the patient case and return ONLY valid JSON with exact keys:
            "priorityLevel" (one of: "Urgent", "Standard", "Low"),
            "suggestedSpecialty" (concise medical specialty in English or Arabic),
            "summary" (concise clinical triage summary in Arabic).

            Patient Name: {patientName}
            Appointment Reason: {appointmentReason ?? "Not specified"}
            Medical Notes: {medicalNotes ?? "None"}
            """;

        var payload = new
        {
            model,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = "Respond strictly with valid JSON matching the requested schema." },
                new { role = "user", content = prompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(responseBody);

        var contentJson = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(contentJson))
            return AnalyzeLocally(patientName, medicalNotes, appointmentReason);

        using var triageDoc = JsonDocument.Parse(contentJson);
        var root = triageDoc.RootElement;

        var priority = root.TryGetProperty("priorityLevel", out var p) ? p.GetString() ?? "Standard" : "Standard";
        var specialty = root.TryGetProperty("suggestedSpecialty", out var s) ? s.GetString() ?? "General Medicine" : "General Medicine";
        var summary = root.TryGetProperty("summary", out var sm)
            ? sm.GetString() ?? AnalyzeLocally(patientName, medicalNotes, appointmentReason).Summary
            : AnalyzeLocally(patientName, medicalNotes, appointmentReason).Summary;

        return new MedicalTriageResult(priority, specialty, summary);
    }

    private static MedicalTriageResult AnalyzeLocally(
        string patientName,
        string? medicalNotes,
        string? appointmentReason)
    {
        var combined = $"{medicalNotes} {appointmentReason}".ToLowerInvariant();
        var isUrgent = combined.Contains("chest") ||
                       combined.Contains("breath") ||
                       combined.Contains("صدر") ||
                       combined.Contains("تنفس") ||
                       combined.Contains("عاجل");

        var specialty = isUrgent ? "Cardiology" : "General Medicine";
        var priority = isUrgent ? "Urgent" : "Standard";
        var summary = $"ملخص أولي للحالة — المريض: {patientName}. سبب الموعد: {appointmentReason ?? "غير محدد"}. الملاحظات الطبية: {medicalNotes ?? "لا توجد ملاحظات"}.";

        return new MedicalTriageResult(priority, specialty, summary);
    }
}