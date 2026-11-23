# Hospital Management API

RESTful API مبني باستخدام **ASP.NET Core (.NET 10)**، **Entity Framework Core**، و**SQL Server** لإدارة المرضى، الأطباء، المواعيد، وخدمة الفرز الطبي الذكي (`Medical Triage`).

## المعمارية والتقنيات المستخدمة

* **الإطار واللغة:** ASP.NET Core Web API (`.NET 10`) و C#
* **قاعدة البيانات والـ ORM:** SQL Server مع Entity Framework Core و Migrations
* **نماذج نقل البيانات:** `DTOs` مفصولة حسب الكيان لتعزيز العزل وقابلية الصيانة
* **معالجة الأخطاء المركزية:** `GlobalExceptionHandler` المعتمد على `IExceptionHandler` لإرجاع استجابات موحدة بصيغة `ProblemDetails`
* **الفرز الطبي الذكي:** خدمة `IMedicalAiService` / `MedicalAiService` مع آلية تحليل محلية احتياطية (`Fallback`) عند تعذر الوصول للخدمة السحابية
* **التحقق من المدخلات:** التحقق من الحالات المسموحة، التواريخ، وصحة معرفات الربط (`PatientId` و `DoctorId`)

## هيكلة المشروع

* `Controllers/` — نقاط النهاية الخاصة بـ `Patients`، `Doctors`، و `Appointments`
* `DTOs/` — نماذج نقل البيانات مقسّمة إلى `PatientDtos.cs`، `DoctorDtos.cs`، و `AppointmentDtos.cs`
* `Models/` — كيانات قاعدة البيانات (`Patient`، `Doctor`، `Appointment`)
* `Data/` — سياق قاعدة البيانات `HospitalDbContext`
* `Services/` — منطق الفرز الطبي الذكي (`IMedicalAiService` و `MedicalAiService`)
* `Middleware/` — معالج الاستثناءات المركزي `GlobalExceptionHandler`
* `Migrations/` — ترحيلات قاعدة البيانات في Entity Framework Core

## أهم نقاط النهاية (Endpoints)

### المرضى (`Patients`)
* `GET /api/Patients` — جلب جميع المرضى (مع إمكانية البحث عبر `?search=...`)
* `GET /api/Patients/{id}` — جلب بيانات مريض محدد مع مواعيده
* `POST /api/Patients` — إضافة مريض جديد
* `POST /api/Patients/{id}/triage?reason=...` — تحليل حالة المريض عبر خدمة الفرز الطبي

### الأطباء (`Doctors`)
* `GET /api/Doctors` — جلب جميع الأطباء (مع إمكانية الفلترة عبر `?specialty=...`)
* `GET /api/Doctors/{id}` — جلب بيانات طبيب محدد مع مواعيده
* `POST /api/Doctors` — إضافة طبيب جديد

### المواعيد (`Appointments`)
* `GET /api/Appointments` — جلب جميع المواعيد (مع إمكانية الفلترة عبر `?status=...&doctorId=...`)
* `GET /api/Appointments/{id}` — جلب موعد محدد بالمعرف
* `POST /api/Appointments` — حجز موعد جديد مع التحقق من وجود المريض والطبيب وصحة البيانات
* `PATCH /api/Appointments/{id}/status` — تحديث حالة الموعد (`Scheduled`، `Completed`، `Cancelled`) مع التحقق من صحة القيمة (`400 Bad Request` عند الإدخال غير الصالح)
* `POST /api/Appointments/{id}/triage` — تحليل حالة المريض بناءً على بيانات موعد محدد
* `DELETE /api/Appointments/{id}` — حذف موعد محدد

## تشغيل المشروع

1. تأكد من إعداد سلسلة الاتصال (`ConnectionStrings`) في ملف الإعدادات لقاعدة بيانات SQL Server.
2. نفّذ ترحيلات قاعدة البيانات إذا لزم الأمر:
   ```bash
   dotnet ef database update