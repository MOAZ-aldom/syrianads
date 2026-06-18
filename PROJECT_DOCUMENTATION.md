# توثيق مشروع SyrianAds — منصة الإعلانات المبوبة السورية
## وثيقة شاملة للفريق التقني

> **ملاحظة:** هذا الملف يشرح المشروع من الصفر لكل عضو في الفريق بغض النظر عن مستواه.
> كل قسم مصمم ليُقرأ باستقلالية تامة.

---

## 📋 جدول المحتويات

1. [نظرة عامة على المشروع](#1-نظرة-عامة-على-المشروع)
2. [التقنيات المستخدمة](#2-التقنيات-المستخدمة)
3. [هيكل المشروع — الملفات والمجلدات](#3-هيكل-المشروع)
4. [قاعدة البيانات — كل الجداول بالتفصيل](#4-قاعدة-البيانات)
5. [كيف يعمل المشروع — رحلة الطلب من المتصفح للسيرفر](#5-كيف-يعمل-المشروع)
6. [Controllers — شرح كل كنترولر](#6-controllers)
7. [Views — شرح كل صفحة](#7-views)
8. [الخدمات والميزات الخاصة](#8-الخدمات-والميزات-الخاصة)
9. [الأمان والحماية](#9-الأمان-والحماية)
10. [تقسيم عمل الفريق](#10-تقسيم-عمل-الفريق)
11. [كيفية تشغيل المشروع على جهازك](#11-كيفية-تشغيل-المشروع)
12. [بيانات الاختبار الجاهزة](#12-بيانات-الاختبار)

---

## 1. نظرة عامة على المشروع

### ما هو SyrianAds؟
SyrianAds هي **منصة إعلانات مبوبة** مخصصة للسوق السورية — على غرار مواقع مثل "OLX" أو "حراج". تتيح للمستخدمين نشر إعلانات بيع وشراء وخدمات، والتواصل مع بعضهم.

### ماذا يستطيع المستخدم أن يفعل؟
- **يسجّل حساباً** ويتحقق من بريده الإلكتروني
- **ينشر إعلاناً** (سيارة، شقة، جوال، خدمة...) مع صور
- **يبحث** عن إعلانات ويصفّيها حسب الفئة والمدينة والسعر
- **يعجب** بإعلان (زر Like)
- **يروّج إعلانه** عن طريق محاكاة دفع ببطاقة بنكية
- **يقدّم شكوى** على إعلان مخالف أو مستخدم مسيء
- **يتلقى إشعارات** عند قبول/رفض إعلانه

### ماذا يستطيع الأدمن أن يفعل؟
- **يراجع الإعلانات** ويقبلها أو يرفضها
- **يحظر المستخدمين**
- **يرد على الشكاوى**
- **يشاهد سجل العمليات** (كل ما فعله الأدمن مسجّل)
- **يشاهد تقارير وإحصائيات** المنصة
- **يعيّن أدمن آخر** ويحدد صلاحياته

---

## 2. التقنيات المستخدمة

### لغة البرمجة والإطار
| التقنية | ما هي؟ | لماذا نستخدمها؟ |
|---|---|---|
| **C# .NET 8** | لغة البرمجة الرئيسية | قوية، سريعة، مناسبة للويب |
| **ASP.NET Core MVC** | إطار العمل | ينظم الكود بنمط Model-View-Controller |
| **Entity Framework Core** | ORM (التعامل مع قاعدة البيانات) | نكتب كود C# بدل SQL مباشرة |
| **SQL Server** | قاعدة البيانات | تخزين جميع البيانات |
| **ASP.NET Identity** | نظام المستخدمين | تسجيل دخول، أدوار، كلمات مرور |

### مكتبات خارجية
| المكتبة | الغرض |
|---|---|
| **MailKit / MimeKit** | إرسال إيميلات (كود التحقق) |
| **SixLabors.ImageSharp** | معالجة الصور المرفوعة |
| **Bootstrap 5** | تنسيق الواجهة (CSS Grid, Flex) |
| **Font Awesome** | الأيقونات |
| **xUnit** | اختبارات الوحدة |

### نمط البرمجة المستخدم: MVC

```
المتصفح → Controller (يستقبل الطلب)
              ↓
         Model (يجلب البيانات من DB)
              ↓
         View (يعرض HTML للمستخدم)
              ↓
        المتصفح (يعرض الصفحة)
```

---

## 3. هيكل المشروع

```
WebApplication19/                     ← المجلد الجذر
│
├── WebApplication19/                 ← المشروع الرئيسي
│   │
│   ├── Controllers/                  ← منطق العمل (Backend)
│   │   ├── HomeController.cs         ← الصفحة الرئيسية والبحث
│   │   ├── AdsController.cs          ← إنشاء/عرض/تعديل الإعلانات
│   │   ├── AccountController.cs      ← تسجيل دخول/خروج/ملف شخصي
│   │   ├── AdminController.cs        ← لوحة الإدارة
│   │   └── ComplaintsController.cs   ← نظام الشكاوى
│   │
│   ├── Models/
│   │   └── Models.cs                 ← تعريف جداول قاعدة البيانات
│   │
│   ├── ViewModels/
│   │   └── ViewModels.cs             ← نماذج بيانات الصفحات
│   │
│   ├── Views/                        ← صفحات HTML (Frontend)
│   │   ├── Home/                     ← Index.cshtml, Category.cshtml, Search.cshtml
│   │   ├── Ads/                      ← Details, Create, Edit, MyAds, Promote
│   │   ├── Account/                  ← Login, Register, Profile, VerifyEmail
│   │   ├── Admin/                    ← لوحة الإدارة الكاملة
│   │   ├── Complaints/               ← Create, MyComplaints, Details
│   │   └── Shared/                   ← _Layout, _AdCard, NotFound
│   │
│   ├── Services/
│   │   ├── EmailService.cs           ← إرسال الإيميلات
│   │   └── AdExpiryService.cs        ← حذف الإعلانات المنتهية تلقائياً
│   │
│   ├── Data/
│   │   └── ApplicationDbContext.cs   ← اتصال قاعدة البيانات + Seed
│   │
│   ├── Migrations/                   ← تحديثات قاعدة البيانات (لا تعدّلها يدوياً)
│   │
│   ├── wwwroot/                      ← ملفات ثابتة (CSS, JS, صور)
│   │   ├── css/site.css
│   │   ├── js/site.js
│   │   └── uploads/                  ← صور الإعلانات والمستخدمين
│   │
│   ├── Program.cs                    ← نقطة بداية التطبيق
│   └── appsettings.json              ← إعدادات (Connection String, Email)
│
├── WebApplication19.Tests/           ← مشروع الاختبارات
│   └── AdValidationTests.cs          ← 10 اختبارات تلقائية
│
├── Dockerfile                        ← لتشغيل المشروع داخل Docker
└── .github/workflows/ci.yml          ← CI/CD — اختبار تلقائي عند كل Push
```

---

## 4. قاعدة البيانات

### ما هو Entity Framework؟
بدل أن تكتب SQL يدوياً مثل:
```sql
SELECT * FROM Ads WHERE Status = 1
```
نكتب C# مباشرة:
```csharp
var ads = await _db.Ads.Where(a => a.Status == AdStatus.Approved).ToListAsync();
```
وEF يتولى تحويله لـSQL تلقائياً.

---

### جدول 1: AspNetUsers (المستخدمون)
هذا الجدول موروث من **ASP.NET Identity** ومضاف عليه حقول خاصة بنا.

| الحقل | النوع | الشرح |
|---|---|---|
| `Id` | string (GUID) | معرف فريد للمستخدم (مثال: "abc-123-def") |
| `Email` | string | البريد الإلكتروني (يُستخدم للدخول) |
| `UserName` | string | نفس البريد الإلكتروني |
| `PasswordHash` | string | كلمة المرور **مشفرة** (لا تُخزن بشكل مقروء) |
| `FullName` | string | الاسم الكامل للمستخدم |
| `ProfileImageUrl` | string? | مسار صورة الملف الشخصي (اختياري) |
| `City` | string? | المدينة (اختياري) |
| `IsBlocked` | bool | هل المستخدم محظور؟ (false افتراضياً) |
| `IsEmailVerified` | bool | هل تم التحقق من البريد؟ |
| `EmailVerificationCode` | string? | كود التحقق المرسل للإيميل (6 أرقام) |
| `VerificationCodeExpiry` | DateTime? | وقت انتهاء صلاحية الكود |
| `AdminPermissionsJson` | string? | صلاحيات الأدمن مخزنة كـJSON |
| `CreatedAt` | DateTime | تاريخ إنشاء الحساب |

**مثال على AdminPermissionsJson:**
```json
{"CanApproveAds":true,"CanDeleteAds":false,"CanManageUsers":true,"CanBlockUsers":false}
```

---

### جدول 2: Categories (الفئات)
```
الفئة الرئيسية: المركبات (Id=1)
    └── الفئة الفرعية: السيارات (Id=7, ParentCategoryId=1)
    └── الفئة الفرعية: الدراجات النارية (Id=8, ParentCategoryId=1)

الفئة الرئيسية: العقارات (Id=2)
    └── شقق للبيع (Id=11, ParentCategoryId=2)
    └── شقق للإيجار (Id=12, ParentCategoryId=2)
```

| الحقل | النوع | الشرح |
|---|---|---|
| `Id` | int | معرف الفئة |
| `NameAr` | string | الاسم بالعربية (مثال: "السيارات") |
| `NameEn` | string? | الاسم بالإنجليزية (مثال: "Cars") |
| `IconClass` | string? | أيقونة Font Awesome (مثال: "fas fa-car") |
| `ParentCategoryId` | int? | null = فئة رئيسية، رقم = فئة فرعية |
| `SortOrder` | int | ترتيب الظهور |
| `IsActive` | bool | هل الفئة نشطة؟ |

**الفئات الموجودة في المشروع:**
- المركبات (سيارات، دراجات، شاحنات، قطع غيار)
- العقارات (شقق للبيع، إيجار، أراضي، محلات)
- الأدوات المنزلية
- الأدوات المستعملة
- الأجهزة الكهربائية (هواتف، حواسيب، تلفاز)
- الخدمات العامة (بناء، تنظيف، تعليم، نقل)

---

### جدول 3: Ads (الإعلانات) — الجدول الأهم
| الحقل | النوع | الشرح |
|---|---|---|
| `Id` | int | معرف الإعلان |
| `Title` | string | عنوان الإعلان (مطلوب) |
| `Description` | string | وصف تفصيلي (مطلوب) |
| `Price` | decimal? | السعر (اختياري — بعض الإعلانات بدون سعر) |
| `PriceCurrency` | string | "SYP" أو "USD" |
| `City` | string? | المدينة |
| `District` | string? | الحي / المنطقة |
| `PhoneNumber` | string | رقم هاتف التواصل |
| `Status` | enum | حالة الإعلان (انظر الجدول التالي) |
| `IsPromoted` | bool | هل الإعلان مروّج (يظهر أولاً)؟ |
| `PromotedUntil` | DateTime? | تاريخ انتهاء الترويج |
| `ExpiresAt` | DateTime? | تاريخ انتهاء صلاحية الإعلان (30 يوم من النشر) |
| `ViewsCount` | int | عدد المشاهدات |
| `RejectionReason` | string? | سبب الرفض (يكتبه الأدمن) |
| `PendingReason` | enum? | لماذا هو في انتظار المراجعة؟ |
| `UserId` | string | FK → مَن نشر الإعلان |
| `CategoryId` | int | FK → في أي فئة |
| `CreatedAt` | DateTime | تاريخ الإنشاء |
| `UpdatedAt` | DateTime | تاريخ آخر تعديل |

**حالات الإعلان (AdStatus):**
```
Pending (0)  → بانتظار مراجعة الأدمن (الحالة عند النشر)
Approved (1) → منشور ومرئي للعامة
Rejected (2) → مرفوض من الأدمن (مع سبب)
Expired (3)  → انتهت صلاحيته (بعد 30 يوم)
Deleted (4)  → حذفه المستخدم قبل الموافقة
Blocked (5)  → حظره الأدمن (كان منشوراً ثم أُخفي)
```

---

### جدول 4: AdImages (صور الإعلانات)
كل إعلان يمكن أن يكون له **أكثر من صورة**. العلاقة: كل صورة تشير للإعلان الذي تنتمي إليه.

| الحقل | الشرح |
|---|---|
| `Id` | معرف الصورة |
| `ImageUrl` | المسار (مثال: `/uploads/ads/abc123.jpg`) |
| `IsMain` | هل هي الصورة الرئيسية؟ |
| `AdId` | FK → إلى أي إعلان تنتمي |

---

### جدول 5: AdLikes (الإعجابات)
نظام الإعجاب يدعم **المستخدمين المسجلين** و**الزوار** في نفس الوقت.

| الحقل | الشرح |
|---|---|
| `UserId` | FK → المستخدم المسجل (null إذا كان زائراً) |
| `SessionId` | معرف الجلسة للزائر (null إذا كان مسجلاً) |
| `AdId` | FK → الإعلان الذي أُعجب به |
| `LikedAt` | وقت الإعجاب |

**الفكرة:** إذا المستخدم غير مسجل → نحفظ SessionId. إذا مسجل → نحفظ UserId. هذا يمنع التكرار.

---

### جدول 6: PaymentTransactions (المعاملات المالية)
محاكاة دفع حقيقية — الإعلان المروّج يظهر أولاً في نتائج البحث.

| الحقل | الشرح |
|---|---|
| `TransactionId` | معرف فريد (GUID تلقائي) |
| `Amount` | المبلغ المدفوع |
| `Currency` | "USD" |
| `Status` | Pending / Success / Failed |
| `CardNumber` | رقم البطاقة المستخدمة |
| `PromotionDays` | عدد أيام الترويج |
| `UserId` | من دفع |
| `AdId` | أي إعلان تم ترويجه |

---

### جدول 7: BankCards (البطاقات البنكية الوهمية)
هذا الجدول يمثل "قاعدة بيانات البنك" في المحاكاة. عند الدفع، نتحقق من البطاقة هنا.

| رقم البطاقة | الاسم | CVV | الرصيد | النتيجة |
|---|---|---|---|---|
| `4111111111111111` | MOAZ ALDOM | 123 | $100 | ✅ ينجح الدفع |
| `4222222222222222` | TEST USER | 456 | $2.5 | ⚠️ ينجح إذا السعر أقل من $2.5 |
| `4000000000000002` | NO BALANCE | 111 | $0 | ❌ يفشل دائماً |

---

### جدول 8: Notifications (الإشعارات)
| الحقل | الشرح |
|---|---|
| `Title` | عنوان الإشعار |
| `Message` | نص الإشعار |
| `IsRead` | هل قرأه المستخدم؟ |
| `UserId` | FK → من يستقبل الإشعار |
| `Link` | رابط للانتقال إليه (مثال: `/Ads/Details/5`) |

---

### جدول 9: Complaints (الشكاوى)
| الحقل | الشرح |
|---|---|
| `Title` | عنوان الشكوى |
| `Message` | تفاصيل الشكوى |
| `Type` | نوع: إعلان مخالف / سلوك مسيء / مشكلة تقنية / دفع / أخرى |
| `Status` | Open → InReview → Resolved → Closed |
| `AdminReply` | رد الأدمن |
| `RepliedAt` | وقت الرد |
| `UserId` | من قدّم الشكوى |
| `AdId` | الإعلان المشكو منه (اختياري) |
| `AdminId` | من ردّ من الأدمن |

---

### جدول 10: AuditLogs (سجل العمليات)
كل عملية حساسة يقوم بها الأدمن تُسجَّل هنا.

| الحقل | مثال |
|---|---|
| `Action` | "ApproveAd" / "RejectAd" / "BlockUser" / "ReplyComplaint" |
| `EntityType` | "Ad" / "User" / "Complaint" |
| `EntityId` | "42" (معرف الكيان المتأثر) |
| `Details` | "تويوتا كامري 2019 — السبب: محتوى مخالف" |
| `AdminId` | من الأدمن الذي نفّذ العملية |
| `CreatedAt` | وقت العملية |

---

## 5. كيف يعمل المشروع

### نمط MVC بالتفصيل

**M — Model (النموذج):**
الكلاسات في `Models.cs` — تصف شكل البيانات وتُترجم لجداول في DB.

**V — View (العرض):**
ملفات `.cshtml` — HTML + Razor syntax (قواعد C# داخل HTML)

**C — Controller (المتحكم):**
الكود الذي يربط كل شيء: يستقبل طلب المتصفح، يجلب البيانات، يُرجع الـView.

### مثال كامل: المستخدم يضغط على إعلان

```
1. المتصفح يرسل:  GET /Ads/Details/42
                              ↓
2. الراوتر يوجّه الطلب لـ: AdsController.Details(id=42)
                              ↓
3. الكنترولر يجلب من DB:
   var ad = await _db.Ads
       .Include(a => a.Images)
       .Include(a => a.User)
       .FirstOrDefaultAsync(a => a.Id == 42 && a.Status == Approved);
                              ↓
4. يزيد عداد المشاهدات:  ad.ViewsCount++;
                              ↓
5. يُرجع الـView:  return View(ad);
                              ↓
6. Views/Ads/Details.cshtml يعرض HTML للمستخدم
```

### ما هو Razor؟
Razor هو طريقة لكتابة كود C# داخل HTML:

```html
<!-- HTML عادي مع Razor -->
<h1>@Model.Title</h1>            ← يطبع قيمة Title من البيانات

@if (Model.Price.HasValue)       ← شرط C# داخل HTML
{
    <span>@Model.Price USD</span>
}

@foreach (var img in Model.Images)  ← حلقة C# داخل HTML
{
    <img src="@img.ImageUrl" />
}
```

---

## 6. Controllers

### HomeController.cs
**المسؤوليات:** الصفحة الرئيسية، البحث، صفحة الفئة

| Action | HTTP | Route | الوظيفة |
|---|---|---|---|
| `Index()` | GET | `/` | الصفحة الرئيسية مع الإحصائيات والإعلانات المروّجة |
| `Category(id, page)` | GET | `/Home/Category/5` | إعلانات فئة معينة مع ترقيم الصفحات |
| `Search(q, city, minPrice, maxPrice, page)` | GET | `/Home/Search` | البحث المتقدم |
| `HttpStatusHandler(statusCode)` | GET | `/Home/Error/404` | صفحات الخطأ المخصصة |

**مثال على Pagination في Category:**
```csharp
const int pageSize = 12;
var query = _db.Ads.Where(a => a.CategoryId == id && a.Status == Approved);
int totalCount = await query.CountAsync();
var ads = await query.Skip((page-1) * pageSize).Take(pageSize).ToListAsync();
```

---

### AdsController.cs
**المسؤوليات:** كل ما يتعلق بالإعلانات

| Action | HTTP | Route | الوظيفة | يحتاج تسجيل؟ |
|---|---|---|---|---|
| `Details(id)` | GET | `/Ads/Details/5` | عرض إعلان محدد | لا |
| `Like(id)` | POST | `/Ads/Like/5` | إعجاب/إلغاء إعجاب | لا |
| `Create()` | GET | `/Ads/Create` | نموذج إضافة إعلان | نعم |
| `Create(model)` | POST | `/Ads/Create` | حفظ الإعلان الجديد | نعم |
| `Edit(id)` | GET | `/Ads/Edit/5` | نموذج تعديل إعلان | نعم (صاحبه) |
| `Edit(model)` | POST | `/Ads/Edit` | حفظ التعديلات | نعم (صاحبه) |
| `Delete(id)` | POST | `/Ads/Delete/5` | حذف إعلان | نعم (صاحبه) |
| `MyAds()` | GET | `/Ads/MyAds` | إعلاناتي | نعم |
| `Promote(id)` | GET | `/Ads/Promote/5` | صفحة الترويج | نعم |
| `Promote(model)` | POST | `/Ads/Promote` | تنفيذ الدفع والترويج | نعم |
| `AdminBlock(id)` | POST | `/Ads/AdminBlock/5` | حظر إعلان | أدمن فقط |

**ميزة هامة — التحقق من الصور:**
```csharp
// عند رفع صور الإعلانات، نتحقق من:
var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
// 1. نوع الملف (لا يقبل .exe أو .php)
// 2. الحجم (أقل من 5MB)
```

---

### AccountController.cs
**المسؤوليات:** المستخدم (تسجيل، دخول، ملف شخصي)

| Action | HTTP | الوظيفة |
|---|---|---|
| `Register()` | GET/POST | تسجيل حساب جديد + إرسال كود تحقق |
| `VerifyEmail(code)` | GET/POST | إدخال كود التحقق (6 أرقام) |
| `ResendVerificationCode()` | POST | إعادة إرسال الكود |
| `Login(model)` | GET/POST | تسجيل الدخول |
| `Logout()` | POST | تسجيل الخروج |
| `Profile()` | GET | عرض الملف الشخصي |
| `UpdateProfile(...)` | POST | تعديل الاسم والمدينة والصورة |
| `ChangePassword(model)` | POST | تغيير كلمة المرور |
| `Notifications()` | GET | صفحة الإشعارات |
| `DeleteNotification(id)` | POST | حذف إشعار واحد |
| `ClearNotifications()` | POST | حذف كل الإشعارات |

**كيف يعمل التحقق من البريد؟**
```
1. المستخدم يسجّل → نولّد كود 6 أرقام عشوائي
2. نرسله للإيميل (Gmail SMTP عبر MailKit)
3. نخزن الكود في DB مع وقت انتهائه (10 دقائق)
4. المستخدم يدخل الكود → نتحقق → نفعّل الحساب
```

---

### AdminController.cs
**المسؤوليات:** كل وظائف الأدمن (يتطلب دور "Admin")

| Action | الوظيفة |
|---|---|
| `Index()` | لوحة التحكم الرئيسية (إحصائيات) |
| `PendingAds()` | الإعلانات بانتظار المراجعة |
| `ReviewAd(id)` | عرض إعلان للمراجعة |
| `ApproveAd(id)` | قبول الإعلان ونشره |
| `RejectAd(id, reason)` | رفض الإعلان مع السبب |
| `AllAds()` | كل الإعلانات |
| `Users()` | كل المستخدمين |
| `BlockUser(id)` | حظر / رفع حظر مستخدم |
| `EditPermissions(id)` | تعديل صلاحيات أدمن |
| `PromoteToAdmin(id)` | ترقية مستخدم لأدمن |
| `DemoteFromAdmin(id)` | إلغاء صلاحيات أدمن |
| `Statistics()` | تقارير وإحصائيات |
| `Complaints(status, page)` | إدارة الشكاوى |
| `ComplaintDetails(id)` | تفاصيل شكوى + رد |
| `ReplyComplaint(id, reply, newStatus)` | الرد على شكوى |
| `CloseComplaint(id)` | إغلاق شكوى |
| `AuditLogs(page)` | سجل العمليات |

**نظام الصلاحيات:**
```
المدير الرئيسي (admin@syrianads.com): كل الصلاحيات
الأدمن العادي: حسب ما يحدده المدير الرئيسي:
  - CanApproveAds    → يمكنه مراجعة الإعلانات
  - CanDeleteAds     → يمكنه حذف/حظر الإعلانات
  - CanManageUsers   → يمكنه إدارة المستخدمين
  - CanViewStatistics → يمكنه رؤية التقارير
  - CanBlockUsers    → يمكنه حظر المستخدمين
```

---

### ComplaintsController.cs
**المسؤوليات:** نظام الشكاوى من جهة المستخدم

| Action | الوظيفة |
|---|---|
| `MyComplaints()` | قائمة شكاوى المستخدم الحالي |
| `Create(adId?)` | نموذج شكوى جديدة (يمكن ربطها بإعلان) |
| `Create(model)` | حفظ الشكوى + إشعار الأدمن |
| `Details(id)` | تفاصيل شكوى واحدة + رد الأدمن |

---

## 7. Views

### نظام Layout
كل الصفحات ترث من `_Layout.cshtml` الذي يحتوي على:
- شريط التنقل العلوي (لوجو، بحث، دخول/خروج)
- قائمة الفئات
- Footer
- روابط CSS و JavaScript

```csharp
// في أي View:
@{
    Layout = "~/Views/Shared/_Layout.cshtml"; // يستخدم الـLayout المشترك
    ViewData["Title"] = "عنوان الصفحة";     // عنوان التبويب
}
```

### نظام ViewData و ViewBag
طريقة لتمرير بيانات من Controller لـView:
```csharp
// في Controller:
ViewBag.TotalAds = 1250;
ViewData["Title"] = "الصفحة الرئيسية";

// في View:
<h1>@ViewData["Title"]</h1>
<span>@ViewBag.TotalAds إعلان</span>
```

---

### صفحة الرئيسية (Views/Home/Index.cshtml)
**تعرض:**
- بانر ترحيبي
- إحصائيات (عدد الإعلانات، المستخدمين، المدن)
- الفئات الرئيسية
- الإعلانات المروّجة (IsPromoted = true)
- آخر الإعلانات

---

### صفحة الفئة (Views/Home/Category.cshtml)
**تعرض:**
- الإعلانات مقسّمة لصفحات (12 إعلان/صفحة)
- أزرار التنقل بين الصفحات (Prev / Next / أرقام)

---

### صفحة البحث (Views/Home/Search.cshtml)
**تعرض:**
- نتائج البحث مع فلاتر (كلمة مفتاحية، مدينة، سعر من-إلى)

---

### صفحة تفاصيل الإعلان (Views/Ads/Details.cshtml)
**تعرض:**
- معرض الصور مع ناف
- السعر، المدينة، رقم الهاتف
- الوصف التفصيلي
- زر الإعجاب مع العداد
- معلومات البائع
- الإعلانات المشابهة

---

### لوحة الإدارة (Views/Admin/)
**الصفحات:**
- `Index.cshtml` — بطاقات الإحصائيات + آخر الإعلانات المنتظرة
- `PendingAds.cshtml` — قائمة الإعلانات بانتظار المراجعة
- `ReviewAd.cshtml` — عرض إعلان كامل مع أزرار قبول/رفض
- `AllAds.cshtml` — جدول كل الإعلانات مع فلاتر
- `Users.cshtml` — جدول المستخدمين مع إجراءات
- `Complaints.cshtml` — جدول الشكاوى مع فلترة بالحالة
- `ComplaintDetails.cshtml` — تفاصيل شكوى + نموذج الرد
- `AuditLogs.cshtml` — سجل العمليات مرقّم
- `Statistics.cshtml` — تقارير وإحصائيات

**الـ Sidebar:** `_AdminSidebar.cshtml` — القائمة الجانبية المشتركة لكل صفحات الإدارة

---

### بطاقة الإعلان المشتركة (_AdCard.cshtml)
يُستخدم هذا الـPartial View في كل مكان يظهر فيه إعلان (الرئيسية، البحث، الفئة...).
يعرض: الصورة الرئيسية، العنوان، السعر، المدينة، عداد المشاهدات، الوقت منذ النشر.

---

## 8. الخدمات والميزات الخاصة

### خدمة البريد الإلكتروني (EmailService.cs)
```
إعدادات البريد موجودة في appsettings.Development.json:
  - السيرفر: smtp.gmail.com
  - البورت: 587
  - الأمان: StartTLS
  - البريد: [بريد Gmail]
  - كلمة المرور: [App Password من Google]
```

**ملاحظة:** في appsettings.json الإنتاجي، الكلمة فارغة للأمان. فقط Development يحتوي عليها.

---

### خدمة حذف الإعلانات المنتهية (AdExpiryService.cs)
```
هذه خدمة BackgroundService تعمل في الخلفية تلقائياً:
- تفحص كل 24 ساعة
- تبحث عن الإعلانات التي: ExpiresAt < DateTime.UtcNow AND Status == Approved
- تغيّر حالتها إلى Expired
- ترسل إشعاراً لأصحابها
```

---

### نظام Rate Limiting (الحد من الطلبات)
```
create_ad: 5 إعلانات كحد أقصى كل 10 دقائق
           (يمنع البريد المزعج والإعلانات الوهمية)

like: 30 إعجاب كحد أقصى كل دقيقة
      (يمنع التلاعب بعداد الإعجابات)
```

---

### نظام الترويج والدفع
```
1. المستخدم يختار خطة (3 أيام $3 / 7 أيام $5 / 14 يوم $8 / 30 يوم $15)
2. يدخل بيانات بطاقته
3. النظام يبحث عن البطاقة في جدول BankCards
4. يتحقق من صحة البيانات (رقم، CVV، تاريخ انتهاء)
5. يتحقق من كفاية الرصيد
6. يخصم المبلغ من الرصيد
7. يضع IsPromoted=true على الإعلان ويحدد PromotedUntil
```

---

### نظام SEO (تحسين البحث)
```html
<!-- في كل صفحة إعلان تلقائياً -->
<meta name="description" content="اشتر تويوتا كامري 2019 في دمشق...">
<meta name="keywords" content="تويوتا، سيارة للبيع، دمشق، سيارات">
<meta property="og:title" content="تويوتا كامري 2019 — SyrianAds">
<meta property="og:image" content="https://syrianads.com/uploads/ads/abc.jpg">
```

---

## 9. الأمان والحماية

### 1. CSRF Protection
**المشكلة:** موقع خبيث يمكنه أن يرسل طلبات بدل المستخدم.
**الحل:** كل Form يحتوي على `@Html.AntiForgeryToken()` وكل POST يحمل `[ValidateAntiForgeryToken]`.

### 2. SQL Injection
**المشكلة:** مهاجم يدخل SQL في خانة البحث.
**الحل:** نستخدم Entity Framework الذي يحمي تلقائياً من SQL Injection.

### 3. تشفير كلمات المرور
كلمات المرور لا تُخزن بشكل مقروء أبداً. ASP.NET Identity يشفّرها بخوارزمية bcrypt.

### 4. التحقق من نوع الصور
```csharp
var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
// لا يقبل .php أو .exe أو أي ملف خطر آخر
// الحد الأقصى: 5MB للإعلانات، 3MB للصورة الشخصية
```

### 5. Authorization
```csharp
[Authorize]                    // أي مستخدم مسجل
[Authorize(Roles = "Admin")]   // أدمن فقط
```

---

## 10. تقسيم عمل الفريق

### هيكل الفريق
```
القائد #7 (أنت): الإشراف العام، القرارات التقنية، مراجعة الكود، التوثيق

Backend (3 أشخاص):
  #1 — Backend Lead: AdsController + ComplaintsController + Services
  #2 — Backend: AccountController + نظام الإيميل + الصور
  #3 — Backend: AdminController + لوحة التحكم + AuditLogs + Tests

Frontend (3 أشخاص):
  #4 — Frontend Lead: Layout + الصفحة الرئيسية + الفئات + البحث
  #5 — Frontend: صفحات الإعلانات (Create/Edit/Details/MyAds/Promote)
  #6 — Frontend: صفحات الحساب + الشكاوى + لوحة الإدارة (Views)
```

---

### 🔵 العضو #1 — Backend Lead (الإعلانات والشكاوى)
**المسؤوليات الرئيسية:**
- `AdsController.cs` — كل عمليات الإعلانات
- `ComplaintsController.cs` — نظام الشكاوى من جهة المستخدم
- `AdExpiryService.cs` — خدمة الحذف التلقائي

**الملفات التي يعمل عليها:**
```
Controllers/AdsController.cs
Controllers/ComplaintsController.cs
Services/AdExpiryService.cs
ViewModels/ViewModels.cs  (جزء)
```

**المهام التفصيلية:**
1. فهم دورة حياة الإعلان (Pending → Approved → Expired)
2. فهم نظام Rate Limiting (5 إعلانات / 10 دقائق)
3. فهم كيف تعمل الصور (رفع، تحقق، حذف)
4. فهم نظام الترويج وعملية الدفع بالكامل
5. فهم ComplaintsController وكيف يُشعر الأدمن

**أسئلة يجب أن يعرف إجابتها:**
- ماذا يحدث عند رفع صورة بحجم 10MB؟ (يُرفض بخطأ)
- ماذا يحدث إذا المستخدم نشر 6 إعلانات في 10 دقائق؟ (Error 429)
- ماذا يحدث عند انتهاء صلاحية الإعلان؟ (BackgroundService يغيّر الحالة لـExpired)

---

### 🔵 العضو #2 — Backend (الحسابات والبريد)
**المسؤوليات الرئيسية:**
- `AccountController.cs` — تسجيل دخول/خروج/ملف شخصي
- `EmailService.cs` — إرسال الإيميلات

**الملفات التي يعمل عليها:**
```
Controllers/AccountController.cs
Services/EmailService.cs
appsettings.Development.json  (إعدادات البريد)
```

**المهام التفصيلية:**
1. فهم دورة التحقق من البريد (إنشاء الكود، إرساله، التحقق منه، انتهاء الصلاحية)
2. فهم كيف يعمل ASP.NET Identity (تسجيل، تسجيل دخول، Hash كلمة المرور)
3. فهم نظام Session (PendingVerifyUserId مخزن مؤقتاً)
4. فهم كيف يتعامل النظام مع محاولات الدخول الفاشلة (Lockout بعد 5 محاولات)
5. فهم نظام الإشعارات (إضافة، قراءة، حذف)

**أسئلة يجب أن يعرف إجابتها:**
- ماذا يحدث إذا فشل إرسال البريد؟ (يُظهر الكود في صفحة التحقق كـfallback)
- كيف يُمنع مستخدم محظور من الدخول؟ (يتحقق في Login: `if (user.IsBlocked) return`)
- كم مدة صلاحية كود التحقق؟ (10 دقائق)

---

### 🔵 العضو #3 — Backend (الإدارة والاختبارات)
**المسؤوليات الرئيسية:**
- `AdminController.cs` — كل وظائف الأدمن
- `WebApplication19.Tests/` — مشروع الاختبارات

**الملفات التي يعمل عليها:**
```
Controllers/AdminController.cs
WebApplication19.Tests/AdValidationTests.cs
Data/ApplicationDbContext.cs  (فهم الـSeed Data)
```

**المهام التفصيلية:**
1. فهم نظام صلاحيات الأدمن (JSON مخزن في DB)
2. فهم OnActionExecutionAsync (تمرير OpenComplaintsCount لكل صفحة أدمن)
3. فهم AuditLog (كل عملية حساسة تُسجَّل)
4. فهم نظام الإحصائيات في Dashboard
5. كتابة اختبارات جديدة عند إضافة ميزات

**أسئلة يجب أن يعرف إجابتها:**
- من يمكنه ترقية مستخدم لأدمن؟ (فقط admin@syrianads.com)
- ما الفرق بين Block و Delete للإعلان؟ (Block = يبقى في DB لكن مخفي، Delete = محذوف بالكامل)
- كيف تعمل الاختبارات؟ (InMemory DB، كل test يأخذ DB جديدة)

---

### 🟢 العضو #4 — Frontend Lead (الرئيسية والبحث)
**المسؤوليات الرئيسية:**
- `_Layout.cshtml` — القالب العام لكل الصفحات
- `site.css` و `site.js` — الأنماط والتفاعل
- `Views/Home/` — الصفحة الرئيسية والفئات والبحث

**الملفات التي يعمل عليها:**
```
Views/Shared/_Layout.cshtml
Views/Shared/_AdCard.cshtml
Views/Home/Index.cshtml
Views/Home/Category.cshtml
Views/Home/Search.cshtml
wwwroot/css/site.css
wwwroot/js/site.js
```

**المهام التفصيلية:**
1. فهم نظام CSS Variables (الألوان، الظلال، الـradius)
2. فهم Dark Mode (localStorage يحفظ التفضيل)
3. فهم IntersectionObserver (animations عند الـscroll)
4. فهم نظام Pagination في Category page
5. فهم _AdCard الـPartial View وكيف يُستخدم في أماكن متعددة

**المتغيرات الرئيسية في CSS:**
```css
--bg-dark: #0a0a0a          /* خلفية المحتوى */
--primary: #7c3aed          /* البنفسجي الرئيسي */
--accent: #06d6a0            /* الأخضر المائل */
--neon: #a78bfa             /* بنفسجي فاتح */
--danger: #f43f5e            /* الأحمر */
--warning: #fbbf24           /* الأصفر */
```

---

### 🟢 العضو #5 — Frontend (صفحات الإعلانات)
**المسؤوليات الرئيسية:**
- صفحات إنشاء وتعديل وعرض الإعلانات
- صفحة الترويج والدفع
- صفحة إعلاناتي

**الملفات التي يعمل عليها:**
```
Views/Ads/Create.cshtml
Views/Ads/Edit.cshtml
Views/Ads/Details.cshtml
Views/Ads/MyAds.cshtml
Views/Ads/Promote.cshtml
Views/Ads/AllAds.cshtml
```

**المهام التفصيلية:**
1. فهم نموذج إضافة الإعلان (رفع صور متعددة، حقول ديناميكية)
2. فهم صفحة التفاصيل (معرض الصور، زر Like بـAJAX، الإعلانات المشابهة)
3. فهم صفحة الترويج (أزرار الخطط، نموذج بطاقة الدفع، التحقق من CVV)
4. فهم `MyAds` (حالات الإعلانات الملونة، أزرار التعديل/الحذف)
5. التعامل مع validation errors في النماذج

**ميزة Like بـJavaScript:**
```javascript
// عند الضغط على زر Like:
// 1. يرسل POST لـ /Ads/Like/5
// 2. يستقبل JSON: { liked: true, count: 42, percentage: 33.5 }
// 3. يحدّث الـUI بدون ريفريش
```

---

### 🟢 العضو #6 — Frontend (الحساب والشكاوى والإدارة)
**المسؤوليات الرئيسية:**
- صفحات الحساب (تسجيل، دخول، ملف شخصي)
- صفحات الشكاوى (المستخدم والأدمن)
- Views الخاصة بلوحة الإدارة

**الملفات التي يعمل عليها:**
```
Views/Account/Register.cshtml
Views/Account/Login.cshtml
Views/Account/Profile.cshtml
Views/Account/VerifyEmail.cshtml
Views/Account/Notifications.cshtml
Views/Complaints/Create.cshtml
Views/Complaints/MyComplaints.cshtml
Views/Complaints/Details.cshtml
Views/Admin/*.cshtml
Views/Admin/_AdminSidebar.cshtml
Views/Shared/NotFound.cshtml
```

**المهام التفصيلية:**
1. فهم صفحة Register (قواعد التحقق، رسائل الخطأ)
2. فهم صفحة VerifyEmail (عداد الوقت، زر إعادة الإرسال)
3. فهم صفحة Profile (رفع صورة، تعديل البيانات)
4. فهم Admin Views (الجداول، الفلاتر، التأكيدات)
5. فهم نظام Flash Messages (Success/Error/Info/Warning)

---

## 11. كيفية تشغيل المشروع

### المتطلبات
- **Visual Studio 2022** أو **VS Code** مع C# extension
- **.NET 8 SDK** — تحميل من: https://dotnet.microsoft.com/download
- **SQL Server** (LocalDB يكفي للتطوير — يأتي مع Visual Studio)
- **Git** لإدارة الكود

### خطوات التشغيل (أول مرة)

**1. استنسخ المشروع:**
```bash
git clone [رابط المشروع]
cd WebApplication19
```

**2. تحقق من appsettings.Development.json:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SyrianAdsDb;Trusted_Connection=True"
  },
  "EmailSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "SenderEmail": "[البريد]",
    "SenderName": "SyrianAds",
    "Password": "[كلمة مرور التطبيق]"
  }
}
```

**3. طبّق Migrations (ينشئ قاعدة البيانات):**
```bash
cd WebApplication19
dotnet ef database update
```

هذا الأمر:
- ينشئ قاعدة البيانات تلقائياً
- ينشئ كل الجداول
- يُضيف الفئات وبيانات البطاقات والأدمن الأساسي

**4. شغّل المشروع:**
```bash
dotnet run
```
أو من Visual Studio: اضغط F5

**5. افتح المتصفح على:**
```
https://localhost:7xxx
```

**6. بيانات الأدمن:**
```
البريد: admin@syrianads.com
كلمة المرور: Admin@123456
```

### تشغيل الاختبارات
```bash
cd WebApplication19.Tests
dotnet test
```
يجب أن ترى: **Passed: 10, Failed: 0**

---

## 12. بيانات الاختبار

### حسابات جاهزة

| البريد | كلمة المرور | الدور |
|---|---|---|
| `admin@syrianads.com` | `Admin@123456` | أدمن رئيسي |
| `demo@syrianads.com` | `Demo@123456` | مستخدم عادي |

### بطاقات الدفع للاختبار

| رقم البطاقة | اسم الحامل | CVV | تاريخ الانتهاء | الرصيد | النتيجة |
|---|---|---|---|---|---|
| `4111 1111 1111 1111` | MOAZ ALDOM | 123 | 12/27 | $100 | ✅ ينجح |
| `4222 2222 2222 2222` | TEST USER | 456 | 10/26 | $2.5 | ⚠️ يعتمد على المبلغ |
| `4000 0000 0000 0002` | NO BALANCE | 111 | 01/26 | $0 | ❌ يفشل |

### إعلانات جاهزة
عند أول تشغيل للمشروع، تُضاف تلقائياً **8 إعلانات** تجريبية في فئات مختلفة.

---

## ملاحظات هامة للفريق

### قواعد عامة يجب أن يلتزم بها الجميع

1. **لا تعدّل ملفات Migrations يدوياً أبداً** — EF يديرها تلقائياً
2. **استخدم `DateTime.UtcNow` دائماً** وليس `DateTime.Now`
3. **كل POST جديد يجب أن يحمل `[ValidateAntiForgeryToken]`** — أمان
4. **لا تضع كلمة مرور البريد في appsettings.json** — فقط في Development
5. **عند إضافة ميزة جديدة تعدّل قاعدة البيانات:**
   ```bash
   dotnet ef migrations add DescriptiveName
   dotnet ef database update
   ```

### كيف تتشارك الكود مع الفريق؟
```bash
# قبل أي عمل — اجلب آخر تحديثات
git pull origin main

# بعد العمل — ارفع تغييراتك
git add .
git commit -m "وصف واضح للتغيير بالعربي أو الإنجليزي"
git push origin [اسم-فرعك]
```

### إذا طلعت مشكلة في قاعدة البيانات
```bash
# حذف DB والبدء من جديد (سيُحذف كل البيانات)
dotnet ef database drop
dotnet ef database update
```

---

*هذا الملف تم إنشاؤه في 2026-06-18 ويوثّق الإصدار الكامل من SyrianAds.*
