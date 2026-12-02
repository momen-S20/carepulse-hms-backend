# CarePulse HMS — Backend API

الواجهة الخلفية (REST API) لنظام **CarePulse HMS** لإدارة المستشفيات، مطورة باستخدام **.NET / ASP.NET Core** و **Entity Framework Core** مع مصادقة **JWT**.

## هيكلية المشروع
- **Controllers:** نقاط النهاية (API Endpoints) الخاصة بالمصادقة، المرضى، المواعيد، الأطباء، والفواتير.
- **DTOs:** نماذج نقل البيانات للفصل بين طبقات النظام.
- **Data & Migrations:** سياق قاعدة البيانات (`DbContext`) وترحيلات الجداول (`Migrations`).
- **Services & Middleware:** منطق الأعمال ومعالجة الطلبات والـ Middleware.
- **Models:** الكيانات الأساسية للنظام.

## طريقة التشغيل محلياً

### 1. ضبط إعدادات الاتصال والـ JWT
راجع ملف `appsettings.json` (أو عرّف الإعدادات في `appsettings.Development.json` محلياً) وتأكد من صحة سلسلة الاتصال بقاعدة البيانات (`DefaultConnection`) وإعدادات `Jwt`.

### 2. تطبيق Migrations وتشغيل قاعدة البيانات
```bash
dotnet ef database update
## المستودع المرتبط (Frontend)
الواجهة الأمامية للنظام متوفرة في المستودع التالي:
- [CarePulse HMS Frontend](https://github.com/momen-S20/carepulse-hms-frontend)