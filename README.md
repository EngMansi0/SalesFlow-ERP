<div dir="rtl" align="right">

<p align="center">
  <img src="02_Application/SalesInventory.Web/wwwroot/images/logo.svg" width="90" alt="SALESFLOW ERP">
</p>

<h1 align="center">SALESFLOW ERP</h1>
<p align="center"><b>منظومة إدارة المبيعات والمخازن</b> — مشروع مادة قواعد البيانات 1<br>إعداد: <b>م. محمد أحمد منسي</b></p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet" alt=".NET 10">
  <img src="https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages-1e5bd8" alt="ASP.NET Core Razor Pages">
  <img src="https://img.shields.io/badge/SQL%20Server-2022%20%7C%202025-CC2927?logo=microsoftsqlserver" alt="SQL Server">
  <img src="https://img.shields.io/badge/EF%20Core-10-0d9488" alt="EF Core 10">
  <img src="https://img.shields.io/badge/%D8%A7%D9%84%D9%88%D8%A7%D8%AC%D9%87%D8%A9-%D8%B9%D8%B1%D8%A8%D9%8A%20%7C%20English-0f2a5c" alt="عربي و English">
</p>

---

## 📌 فهرس المحتويات
1. [نبذة عن المشروع](#-نبذة-عن-المشروع)
2. [صور من النظام](#-صور-من-النظام)
3. [التقنيات والبرامج المستخدمة](#-التقنيات-والبرامج-المستخدمة)
4. [هيكل المشروع](#-هيكل-المشروع)
5. [التثبيت على جهاز جديد خطوة بخطوة](#-التثبيت-على-جهاز-جديد-خطوة-بخطوة)
6. [تشغيل النظام كل مرة](#-تشغيل-النظام-كل-مرة)
7. [حل المشاكل الشائعة](#-حل-المشاكل-الشائعة)
8. [قاعدة البيانات](#-قاعدة-البيانات)

---

## 🧾 نبذة عن المشروع
نظام ERP محلي لشركة تبيع وتشتري **أجهزة الكمبيوتر والإكسسوارات**، ولها مخزن رئيسي في القاهرة وفرع في الإسكندرية.

| الوحدة | ما تقدمه |
|---|---|
| البيانات الأساسية | التصنيفات، وحدات القياس، الأصناف بالباركود، المخازن، العملاء، الموردون |
| المبيعات | فواتير بيع متعددة البنود، ترحيل، طباعة A4، مقبوضات العملاء |
| المشتريات | فواتير شراء، ترحيل يزيد المخزون، مدفوعات الموردين |
| المخازن | أرصدة لحظية، كارت الصنف، تسويات، تنبيه حد الطلب |
| التقارير | 9 تقارير: المبيعات، المشتريات، الأرباح، المخزون، الحركات، العملاء، الموردون، أداء الأصناف، النواقص؛ مع الطباعة والتصدير إلى Excel |
| الإدارة | مستخدمون بسبعة أدوار وصلاحيات، وسجل لكل عملية مهمة |

**أهم قاعدة في التصميم:** رصيد المخزون لا يُخزَّن كرقم ثابت، بل يُحسب دائمًا من جدول الحركات (الوارد − المنصرف). والترحيل يتم داخل معاملة آمنة، فلا يمكن البيع بأكثر من الرصيد المتاح.

**البيانات المرفقة:** سنة عمل كاملة (2026) بالعربية: 31 صنفًا، 10 عملاء، 5 موردين، 182 فاتورة بيع، 103 فواتير شراء، 694 حركة مخزون.

---

## 🖼️ صور من النظام

| لوحة التحكم | تفاصيل فاتورة بيع |
|---|---|
| <img src="04_Delivery/screenshots/02_dashboard.jpg" width="420"> | <img src="04_Delivery/screenshots/04_sales_details.jpg" width="420"> |
| **كارت الصنف** | **التقارير** |
| <img src="04_Delivery/screenshots/06_stock_card.jpg" width="420"> | <img src="04_Delivery/screenshots/07_reports.jpg" width="420"> |

---

## 🛠️ التقنيات والبرامج المستخدمة

| الطبقة | التقنية | الدور في المشروع |
|---|---|---|
| قاعدة البيانات | **Microsoft SQL Server** (2022 / 2025) | 16 جدولًا بمفاتيح أساسية وأجنبية وقيود CHECK و UNIQUE |
| لغة الاستعلام | **T-SQL** | سكريبتات إنشاء الجداول وتحميل البيانات |
| الوصول للبيانات | **Entity Framework Core 10** (Database First) | ربط جداول القاعدة بكلاسات C# |
| الخادم | **ASP.NET Core 10 — Razor Pages** بلغة **C#** | منطق العمل، الترحيل، الصلاحيات، التقارير |
| الواجهة | **HTML + CSS + JavaScript** و **Bootstrap 5.3** | واجهة عربية (من اليمين لليسار) وإنجليزية، تعمل على الموبايل |
| الأمان | Cookie Authentication، تشفير PBKDF2، حماية CSRF | تسجيل الدخول وحماية النماذج |
| أدوات التطوير | Visual Studio / VS Code، SSMS، PowerShell، Git | التطوير والإدارة والتشغيل |

---

## 📁 هيكل المشروع
```
SalesInventorySystem/
├── setup.ps1                     ← التثبيت لأول مرة (قاعدة البيانات + الإعدادات + البناء)
├── run.ps1                       ← تشغيل النظام
├── 01_Database/
│   ├── SQL_Scripts/
│   │   ├── 01_CreateSchema.sql        ← إنشاء الجداول الأساسية
│   │   ├── 02_SchemaV2_UsersAudit.sql ← جداول المستخدمين وسجل العمليات
│   │   └── 03_LoadCompanyData.sql     ← بيانات الشركة (2,062 سجلًا)
│   ├── Tools/export_data.py      ← يعيد توليد ملف البيانات من القاعدة
│   └── Maintenance/              ← سكريبت يحذف كل البيانات (لا تشغله إلا عن قصد)
├── 01_Documentation/             ← توثيق النظام والقاعدة والأمان والاختبار
├── 02_Application/SalesInventory.Web/   ← كود التطبيق (Razor Pages)
├── 04_Delivery/                  ← ملف تسليم المادة PDF وصور الشاشات
└── 05_Testing/                   ← تقارير الاختبار
```

---

## 🚀 التثبيت على جهاز جديد خطوة بخطوة
> مناسب لجهاز الجامعة أو لابتوب زميل. يحتاج **Windows 10/11** واتصال إنترنت عند أول تثبيت.

### الخطوة 1 — تثبيت ‎.NET 10 SDK
- حمّله من: https://dotnet.microsoft.com/download/dotnet/10.0 (اختر **SDK x64** لنظام Windows)
- أو من PowerShell:
```powershell
winget install Microsoft.DotNet.SDK.10
```
- تأكد من التثبيت (افتح نافذة PowerShell جديدة):
```powershell
dotnet --list-sdks
```
يجب أن يظهر سطر يبدأ بـ `10.`

### الخطوة 2 — تثبيت SQL Server
إذا كان SQL Server مثبتًا على الجهاز بالفعل فتخطَّ هذه الخطوة.
- حمّل **SQL Server 2022 Express** (مجاني) من: https://www.microsoft.com/sql-server/sql-server-downloads
- عند التثبيت اختر **Basic**، وسيعمل باسم `.\SQLEXPRESS`.
- (اختياري) برنامج **SSMS** لفتح القاعدة ومشاهدة الجداول: https://aka.ms/ssmsfullsetup

> `setup.ps1` يبحث تلقائيًا عن `localhost` ثم `.\SQLEXPRESS` ثم `(localdb)\MSSQLLocalDB`.

### الخطوة 3 — تنزيل المشروع
**الطريقة الأولى (Git):**
```powershell
cd $HOME\Desktop
git clone https://github.com/EngMansi0/SalesFlow-ERP.git SalesInventorySystem
cd SalesInventorySystem
```
**الطريقة الثانية (بدون Git):** من صفحة المشروع على GitHub اضغط **Code ← Download ZIP**، ثم فك الضغط، وافتح PowerShell داخل المجلد ونفّذ هذا الأمر مرة واحدة (حتى يسمح Windows بتشغيل السكريبتات التي جاءت من الإنترنت):
```powershell
Get-ChildItem -Recurse | Unblock-File
```

### الخطوة 4 — التثبيت التلقائي
من داخل مجلد المشروع:
```powershell
powershell -ExecutionPolicy Bypass -File .\setup.ps1
```
السكريبت يقوم بالآتي:
1. يتأكد من وجود ‎.NET 10.
2. يجد SQL Server على الجهاز.
3. ينشئ قاعدة `SalesInventoryDB` والجداول، ويحمّل بيانات الشركة.
4. يطلب منك **كلمة مرور لحساب المدير** (اسم المستخدم `admin`). لو ضغطت Enter بدون كتابة، يولّد كلمة مرور ويعرضها لك مرة واحدة فاكتبها عندك.
5. يبني التطبيق.

> إذا كان اسم السيرفر مختلفًا: `.\setup.ps1 -Server "اسم-السيرفر\INSTANCE"`
>
> السكريبت آمن: **لا يحذف أي شيء**. لو القاعدة موجودة يتركها كما هي، والبيانات تُحمَّل فقط في قاعدة جديدة.

### الخطوة 5 — التشغيل
```powershell
powershell -ExecutionPolicy Bypass -File .\run.ps1
```
سيفتح المتصفح تلقائيًا على **http://localhost:5280**. سجّل الدخول باسم `admin` وكلمة المرور التي اخترتها في الخطوة 4.

---

## ▶️ تشغيل النظام كل مرة
| المطلوب | الأمر |
|---|---|
| تشغيل | `powershell -ExecutionPolicy Bypass -File .\run.ps1` |
| إيقاف | اضغط `Ctrl + C` في نافذة PowerShell |
| من Visual Studio | افتح `02_Application/SalesInventory.Web/SalesInventory.Web.csproj` واختر البروفايل **salesflow** ثم F5 |
| تغيير اللغة | زر **English / عربي** أعلى الصفحة |

---

## 🧩 حل المشاكل الشائعة
| المشكلة | الحل |
|---|---|
| `running scripts is disabled on this system` | شغّل السكريبت بالصيغة `powershell -ExecutionPolicy Bypass -File .\setup.ps1` كما بالأعلى |
| `.NET 10 SDK is not installed` | ثبّت ‎.NET 10 SDK (الخطوة 1)، ثم **افتح نافذة PowerShell جديدة** |
| `No SQL Server found` | ثبّت SQL Server Express (الخطوة 2)، أو اكتب اسم السيرفر: `.\setup.ps1 -Server ".\SQLEXPRESS"` |
| `Login failed for user` | حسابك على Windows ليس له صلاحية على SQL Server. شغّل PowerShell **كمسؤول (Run as administrator)** أو اطلب من مسؤول المعمل إضافة حسابك |
| الصفحة لا تفتح | تأكد أن نافذة `run.ps1` ما زالت مفتوحة، وافتح http://localhost:5280 يدويًا |
| المنفذ 5280 مشغول | النظام يعمل بالفعل في نافذة أخرى؛ `run.ps1` سيفتح المتصفح عليه مباشرة |
| نسيت كلمة مرور المدير | كلمة المرور محفوظة على جهازك في `02_Application/SalesInventory.Web/appsettings.Local.json` |
| أول بناء بطيء | طبيعي، يحمّل حزم NuGet مرة واحدة فقط ويحتاج إنترنت |

---

## 🗄️ قاعدة البيانات
- **الاسم:** `SalesInventoryDB` — **16 جدولًا** و **14 علاقة**.
- **الجداول:** Categories, Units, Products, Warehouses, Customers, Suppliers, SalesInvoices, SalesInvoiceItems, SalesReceipts, PurchaseInvoices, PurchaseInvoiceItems, PurchasePayments, StockMovements, AppUsers, AuditLogs, SchemaVersion.
- **التثبيت اليدوي من SSMS (بديل setup.ps1):** أنشئ قاعدة باسم `SalesInventoryDB`، ثم شغّل داخلها بالترتيب: `01_CreateSchema.sql` ← `02_SchemaV2_UsersAudit.sql` ← `03_LoadCompanyData.sql`.
- رسم الـ ERD والـ ERS وشرح كل الجداول موجود في ملف التسليم: [`04_Delivery/SalesFlow_ERP_DB1_Delivery.pdf`](04_Delivery/SalesFlow_ERP_DB1_Delivery.pdf).
- شرح مبسط للـ ERD والـ ERS وسكريبت SQL مع أسئلة المناقشة: [`04_Delivery/SalesFlow_DB_Explained.pdf`](04_Delivery/SalesFlow_DB_Explained.pdf).
- توثيق تفصيلي: [`01_Documentation/DATABASE_ARCHITECTURE.md`](01_Documentation/DATABASE_ARCHITECTURE.md).

> ⚠️ ملف `05_Testing/e2e_test.py` اختبار آلي يضيف سجلات اختبار، فلا تشغله على قاعدة البيانات الحقيقية.

---

<p align="center">© 2026 — م. محمد أحمد منسي · SALESFLOW ERP</p>

</div>
