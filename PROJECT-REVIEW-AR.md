# المشروع باختصار

تاريخ القراءة: 15 تشرين الثاني 2026. هذا التقرير مبني على الكود الحالي، الاختبارات المكتوبة، وسجل Git المحلي. ما شغّلت build أو اختبارات حتى ما تنكتب ملفات إضافية، وما شغّلت التطبيق أو migrations أو خدمات خارجية. تجاهلت مجلدات البناء، وما نقلت قيم أسرار أو اتصالات. كلمة «منفّذ» هون تعني موجود بالكود؛ ما تعني أنه نجح بتجربة تشغيل.

ExpenseFlow هو API لإدارة مصاريف الموظفين ضمن أقسام: لكل مستخدم دور وصلاحيات، ولكل مصروف تصنيف ومبلغ ووصل وحالة. التصميم يتوقع موافقة المدير ثم المالية، لكن تنفيذ دورة الموافقات لسه ناقص. الموجود أقرب لأساس مشروع مع عمليات إضافة وعرض، وليس نظام مصاريف مكتمل.

ملف الحل:

`ExpenseFlow.sln`

المشاريع الأربعة تستهدف .NET 10:

- **Api:** يستقبل HTTP، يضبط JWT والصلاحيات، ويضم Controllers وmiddleware وSwagger وScalar وHangfire.
- **Application:** طلبات وأوامر MediatR ومعالجات الميزات والخدمات المساعدة. يعتمد مباشرة على Infrastructure ويستخدم DbContext؛ ما في فصل بواجهة repository بينهما.
- **Domain:** نماذج المستخدمين والأدوار والأقسام والمصاريف والموافقات والتدقيق، وحالات العمليات وكائنات النتائج والترجمة.
- **Infrastructure:** EF Core وDbContext وmigrations وتهيئة البيانات ومرسل Firebase.

مسارات تعريف المشاريع:

`ExpenseFlow.Api/ExpenseFlow.Api.csproj`

`ExpenseFlow.Application/ExpenseFlow.Application.csproj`

`ExpenseFlow.Domain/ExpenseFlow.Domain.csproj`

`ExpenseFlow.Infrastructure/ExpenseFlow.Infrastructure.csproj`

الـ README يذكر MySQL، لكن التسجيل الفعلي يستخدم PostgreSQL عبر Npgsql، والحقول المترجمة مخزنة بصيغة jsonb. وجود حزم MySQL ضمن المراجع لا يعني أنها قاعدة التشغيل الحالية.

`README.md`

`ExpenseFlow.Api/Program.cs`

**كيف بيمر الطلب؟** مثال عرض المصاريف:

`GET /api/Dashboard/DashboardExpense/GetAllExpense`

1. يدخل عبر middleware الذي يربط الطلب بمعرّف تتبّع، ثم تسجيل الطلبات والتدقيق ومعالجة الاستثناءات، وبعدها إعدادات CORS وتحديد معدل الطلبات والمصادقة والتفويض.
2. JWT يحدد هوية المستخدم. فلتر الصلاحيات يفحص وجود جلسة للمستخدم وصلاحية مناسبة في قاعدة البيانات.
3. الـ Controller يرسل الطلب إلى MediatR، الذي يستدعي المعالج.
4. المعالج يقرأ صلاحيات المستخدم ويقيّد المصاريف: الجميع، أو الأقسام التي يديرها، أو مصاريفه فقط؛ ثم يبحث ويرتب ويقسم النتائج إلى صفحات.
5. EF Core يحوّل الاستعلام إلى SQL على PostgreSQL، والنتيجة ترجع كـ JSON. فلتر النتائج يضيف معرّف التتبّع للكائنات، والهيدر يحمله أيضاً.

الملفات والكلاسات الرئيسية لهذا المسار:

`ExpenseFlow.Api/Authorization/DashboardAuthorized.cs`

`DashboardAuthorized.OnAuthorization`

`ExpenseFlow.Api/Controllers/Dashboard/DashboardExpenseController.cs`

`DashboardExpenseController.GetAllExpense`

`ExpenseFlow.Application/Features/Expense/Query/GetAll/GetAllExpenseHandler.cs`

`GetAllExpenseHandler.Handle`

`ExpenseFlow.Application/Extensions/DataExtensions.cs`

`DataExtensions.SortBy` و`DataExtensions.PaginateAsync`

`ExpenseFlow.Infrastructure/Data/AppDbContext.cs`

`AppDbContext`

في الإضافة، المعالج ينشئ الكيان ثم يحفظه. مسار الحفظ الحالي يعبّي بيانات الإنشاء والتعديل ويجمع تغييرات الكيان ضمن نطاق التدقيق، وبعد انتهاء الطلب يحاول middleware حفظ سجلات التدقيق. هذا الحفظ منفصل عن حفظ عملية العمل؛ نجاح العملية لا يضمن نجاح سجل التدقيق. العمليات الناجحة التي ترجع Result بلا بيانات ترجع عادة 204.

# شو جاهز وشو ناقص

**1. تسجيل الدخول والتوكنات — منفّذ جزئياً، وفيه خلل أساسي.**

المنفّذ: البحث عن المستخدم بالبريد، إنشاء JWT وrefresh token، وتخزين جلسة. خدمة التوكن فيها تجديد وإلغاء وتدوير للـ refresh token.

الناقص: فحص كلمة السر معلّق؛ المسار الحالي يصدر توكن لمستخدم موجود من دون التحقق من كلمة سره. الـ Login يرجع access token فقط، ولا توجد endpoints منفّذة للتجديد والخروج واستعادة كلمة السر؛ أسماء المجلدات في ملف المشروع ليست ميزات. دالة GenerateToken أيضاً ترمي NotImplementedException. فحص الجلسة يتحقق من وجود جلسة للمستخدم، وليس تطابق التوكن الحالي مع جلسة محددة.

بده تحقق: حالات كلمة السر الصحيحة والخاطئة والمستخدم غير الموجود، انتهاء الجلسات، وتجديد التوكن. إصدار JWT يحاول فك المفتاح كـ Base64 بينما التحقق يستخدم UTF-8 مباشرة؛ إذا كان المفتاح يقبل Base64 يمكن أن يختلف التوقيع عن التحقق. هذا يحتاج توحيد واختبار، بدون عرض قيمة المفتاح.

`ExpenseFlow.Application/Features/Dashboard/Auth/Login/LoginHandler.cs`

`LoginHandler.Handle`

`ExpenseFlow.Application/Services/Token/TokenService.cs`

`TokenService.IssueTokensAsync` و`TokenService.RefreshAsync`

`ExpenseFlow.Api/Extension/ServiceExtension.cs`

`ServiceExtension.AddJwtService`

**2. المستخدمون والأدوار والأقسام — إضافة وعرض موجودان، الإدارة الكاملة ناقصة.**

المنفّذ: إضافة مستخدم واحد أو مجموعة، عرض المستخدمين، عرض الأدوار، وإضافة وعرض الأقسام. الإضافة الفردية تفحص الدور ووجود القسم؛ الموظف يحتاج قسماً، والمدير يمكن ربطه بالقسم بعد الحفظ. توجد تهيئة للصلاحيات والأدوار وروابطها ومستخدم إداري.

الناقص: مسار AddBulk يضع كلمة المرور مباشرة في PasswordHash، بينما الإضافة الفردية وAddRange يستخدمان hashing. BulkInsert يتجاوز مسار SaveChangesAsync المخصص وبياناته وتدقيقه. إضافة الدور نفسها مجرد كلاسات غير مكتملة. لا يوجد CRUD كامل للمستخدمين والأدوار والأقسام، ولا تحقق كافٍ من التكرار ومدخلات الإضافة. عرض المستخدمين ينفذ pagination مرتين ويستبدل النتيجة الأولى.

بده تحقق: منع البريد المكرر، فرض القسم على الموظف، صلاحية المدير المختار للقسم، فشل الجزء الثاني من ربط المدير، وتطابق نتائج الإضافة الفردية والجماعية والتدقيق. صلاحية AddUser حالياً تحمي عرض المستخدمين أيضاً، وهذا يحتاج تأكيد المقصود.

`ExpenseFlow.Application/Features/Dashboard/User/Command/Add/AddUserHandler.cs`

`AddUserHandler.Handle`

`ExpenseFlow.Application/Features/Dashboard/User/Command/AddBulk/AddulkUserHandler.cs`

`AddulkUserHandler.Handle`

`ExpenseFlow.Application/Features/Dashboard/User/Command/AddRange/AddRangeUserHandler.cs`

`AddRangeUserHandler.Handle`

`ExpenseFlow.Application/Services/OpenClosePrinciple/ManagerRoleHandler .cs`

`ManagerRoleHandler.AfterSaveAsync`

`ExpenseFlow.Application/Features/Dashboard/Role/Command/Add/AddRoleHAndler.cs`

`AddRoleHAndler` — فارغ.

**3. التصنيفات — إضافة وعرض فقط.**

المنفّذ: حفظ عنوان مترجم وعرض التصنيفات بصفحات. الناقص: تعديل وحذف وتفاصيل والتحقق من العنوان والتكرار. الـ Controller لا يحمل حماية صلاحيات، ولا توجد سياسة افتراضية عامة تفرض المصادقة في التسجيل الحالي.

بده تحقق: مدخلات الترجمة الفارغة، الصفحات، ومن يجب أن يُسمح له بالإضافة والعرض.

`ExpenseFlow.Api/Controllers/Dashboard/DashboarCatgoryController.cs`

`DashboarCatgoryController`

`ExpenseFlow.Application/Features/Dashboard/Category/Command/Add/AddCategoryHandler.cs`

`AddCategoryHandler.Handle`

**4. المصاريف والموافقات — بداية دورة العمل موجودة، نهايتها غير منفّذة.**

المنفّذ: إضافة مصروف بحالة انتظار موافقة المدير، وعرض مع بحث ونطاق صلاحيات. نطاق القسم يعني الأقسام التي المستخدم مديرها، وليس بالضرورة القسم الذي ينتمي إليه.

الناقص: الإضافة تأخذ UserId من الطلب من دون ربطه بهوية صاحب الطلب أو فحص حق الإضافة نيابة عن غيره. لا يوجد تحقق صريح من مبلغ موجب أو صحة التصنيف والمستخدم قبل الحفظ. يوجد رابط صورة فقط، وليس رفع وصل فعلي. ملفات التفاصيل فارغة، ولا توجد معالجات فعلية للموافقة والرفض وانتقال الحالة إلى المالية، رغم وجود نموذج الموافقات والحالات. التعديل والحذف والتقارير والإحصائيات ليست منفّذة.

بده تحقق: موظف لا يرى مصاريف غيره، مدير لا يرى أقساماً لا يديرها، وصاحب الصلاحية العامة يرى الجميع. اختبارات الإضافة لازم تشمل UserId لمستخدم آخر ومبلغاً سالباً ومعرّفات غير موجودة.

`ExpenseFlow.Application/Features/Expense/Command/Add/AddExpenseHandler.cs`

`AddExpenseHandler.Handle`

`ExpenseFlow.Application/Features/Expense/Query/GetDetails/GetDetailsExpenseHandler.cs`

`GetDetailsExpenseHandler` — فارغ.

`ExpenseFlow.Domain/Model/Expense/ExpenseApprovalModel.cs`

`ExpenseApprovalModel`

**5. البحث والصفحات والترجمة — أدوات موجودة، لكنها تحتاج ضبطاً واختبارات على PostgreSQL.**

المنفّذ: فلترة ديناميكية في بعض القوائم، بحث المصاريف، ترتيب وصفحات، وفلتر عام لإخفاء الكيانات غير الصالحة. الحقول المترجمة مسجلة مع دوال قاعدة بيانات.

الناقص المؤكد: PageSize الافتراضي صفر، وهذا يحمّل كل النتائج المسموح بها؛ لا توجد حدود مناسبة للصفحات. اسم ترتيب غير موجود يرمي استثناء، وغياب الترتيب لا يضيف ترتيباً افتراضياً ثابتاً، ولا يوجد فاصل تعادل فريد بين الصفحات. هذه الملاحظات موجودة أيضاً في المراجعة السابقة وما زالت تنطبق على الكود الحالي.

بده تحقق: القيم السالبة والكبيرة، ثبات الصفحات عند تساوي قيم الترتيب، وترجمة الاستعلامات العربية والإنكليزية. تسجيل دوال اللغة في EF لا ينشئها تلقائياً في PostgreSQL؛ لم أجد إنشاءها ضمن migrations المقروءة، فلا يمكن تأكيد وجودها بقاعدة فعلية.

`ExpenseFlow.Domain/Base/Dto/PaginationRequest.cs`

`PaginationRequest`

`ExpenseFlow.Application/Extensions/DataExtensions.cs`

`DataExtensions`

`REVIEW-AR.md`

**6. التدقيق وتتبّع الطلبات والأخطاء — شغل فعلي حديث مع اختبارات محدودة النطاق.**

المنفّذ: معرّف طلب في الهيدر وJSON الكائني وسياق Serilog وسجلات التدقيق؛ استثناء المصفوفات والملفات والردود الفارغة من تغيير شكل المحتوى. التدقيق يخفي خصائص حساسة، ولا يسجل body أو query الخام، وله endpoint للبحث والعرض.

الناقص: endpoint عرض التدقيق بلا حماية صلاحيات. SaveChangesAsync في DbContext يخفي الدالة الموروثة بدلاً من override، وBulkInsert لا يمر منه. التدقيق مرتبط بالتغييرات المتجمعة وليس سجلاً مستقلاً لكل طلب قراءة. معالج الاستثناءات يحوّل كل الاستثناءات الملتقطة إلى 500، بما فيها أخطاء المجال التي يجب تمييزها مثل عدم العثور والمدخلات والصلاحيات.

الاختبارات الموجودة تفحص حالات نجاح وخطأ وvalidation و401 و403 و404 و429، الحفاظ على الملفات والمصفوفات، تزامن الطلبات، ربط التدقيق وإخفاء الأسرار. لكنها تطبيق فحص مستقل يشغّل خادماً محلياً ويعترض الحفظ ليمنع الاتصال الحقيقي بقاعدة البيانات. حالة 429 مصطنعة، و401/403 تأتي من مصادقة تجريبية؛ ليست اختباراً لصلاحيات المشروع أو limiter الحقيقي. الاختبار نفسه يتوقع 500 لخطأ المجال، فلا يعني نجاحه صحة هذا السلوك.

بده تحقق: حفظ التدقيق فعلياً واسترجاعه، فشل حفظه بعد نجاح العملية، وتغطية الاستثناءات حسب status المقصود. لا توجد هنا اختبارات أعمال مثبتة للمصاريف أو تسجيل الدخول.

`ExpenseFlow.Api/Middleware/AuditLogMiddleware.cs`

`AuditLogMiddleware.InvokeAsync`

`ExpenseFlow.Api/Middleware/CorrelationIdMiddleware.cs`

`CorrelationIdMiddleware.InvokeAsync`

`ExpenseFlow.Api/Filters/CorrelationIdResultFilter.cs`

`CorrelationIdResultFilter`

`ExpenseFlow.Api/Middleware/ExceptionHandlingMiddleware.cs`

`ExceptionHandlingMiddleware.InvokeAsync`

`tests/CorrelationChecks/Program.cs`

`tests/CorrelationChecks/CorrelationChecks.csproj`

مشروع الفحص غير مضاف إلى ملف الحل؛ لذلك بناء الحل وحده لا يثبت بناءه أو تشغيله.

**7. التذكير والإشعارات والخدمات المساعدة — تجارب أولية.**

المنفّذ: إضافة المصروف تجدول مهمة بعد دقيقة. المهمة تبحث عن المصروف والمدير وتكتب رسالة log إذا بقي بانتظار الموافقة. يوجد endpoint منفصل لإرسال إشعار تجريبي وخدمة Firebase وصفحة تجربة.

الناقص: التذكير لا يرسل Firebase أو بريداً، والجدولة تحصل قبل حفظ المصروف، فلا توجد ذرّية بين العمليتين. endpoint الإرسال التجريبي غير محمي. خدمات الملفات وExcel والبريد كلاسات فارغة، ووجود حزم PDF لا يثبت وجود تقرير.

بده تحقق لاحقاً: فشل الجدولة أو الحفظ، عدم إرسال تذكير لمصروف تغيّرت حالته، وصول إشعار إلى جهاز تجريبي، وتوافق حقل Fid المستخدم مع حزمة Firebase المرجعية. لم أشغّل أي اتصال خارجي للتحقق.

`ExpenseFlow.Application/Services/Helper/ExpenseReminderJob.cs`

`ExpenseReminderJob.RemindAsync`

`ExpenseFlow.Infrastructure/Notification/FirebaseNotificationService .cs`

`FirebaseNotificationService.SendAsync`

`ExpenseFlow.Application/Services/File/FileService.cs`

`ExpenseFlow.Application/Services/Excel/ExcelImportService.cs`

`ExpenseFlow.Application/Services/Email/EmailService.cs`

**8. التشغيل وقاعدة البيانات — إعدادات موجودة، جاهزية البيئة غير مثبتة.**

بدء التطبيق يتطلب ملف اعتماد Firebase؛ ويجهّز Hangfire على PostgreSQL. كذلك يفحص migrations ويطبّق المعلّق منها خارج Production ثم ينفذ seeding. لذلك تشغيل التطبيق ليس فحصاً للقراءة فقط، ولم أقم به. توجد migration أولية وأخرى باسم Add null، لكن Up وDown في الثانية فارغتان؛ الاسم لا يثبت تعديل schema.

مسار /health مسجل من دون فحص قاعدة بيانات مخصص. أما HealthController فهو يعرض مستخدمين بصلاحية موافقة المصاريف، وليس اختبار صحة النظام فعلياً.

`ExpenseFlow.Infrastructure/Migrations/20260922172210_Initial.cs`

`ExpenseFlow.Infrastructure/Migrations/20260930042747_Add null.cs`

`ExpenseFlow.Api/Controllers/Dashboard/HealthController.cs`

`HealthController.GetAllUser`

# وين وقفت على الأغلب

**آخر commit محفوظ** هو:

`5c9e71f` — `feat : SomeofApis` — 30 أيلول 2026.

أضاف عمليات التصنيفات والأقسام وإضافة المصروف وعدّل إنشاء المستخدم وربطه بالقسم. قبله:

- `a8dcdc5` بتاريخ 22 أيلول: إضافة AuditLog.
- `e6379ce` بتاريخ 14 أيلول: عرض الأدوار بصفحات.
- `2c08a69` بتاريخ 13 أيلول: role handlers وإنشاء المستخدم وseeding.
- `00bd337` بتاريخ 26 آب: الإضافة الجماعية للمستخدمين.

**الشغل المحلي تجاوز آخر commit بشكل واضح:** دمج إضافة وعرض المصاريف في Controller واحد ونقل Controllers إلى Dashboard، إضافة Hangfire reminder وFirebase notification، وإعادة صياغة AuditLogMiddleware مع CorrelationId وفلتر الردود واختبارات خاصة بها. توجد ملفات جديدة غير متتبعة، وحذف لملفات AutoAssignment التي كانت هياكل فارغة، وتعديلات على إعدادات ومراجع المشاريع. التغيير المحلي في معالج عرض التصنيفات شكلي تقريباً، وليس ميزة جديدة. لم أعرض قيم تغييرات الإعدادات الحساسة.

**قرائن التوقيت:** ملفات correlation والاختبارات وسجل البناء تحمل تواريخ 27 تشرين الأول، وAuditLogMiddleware يحمل توقيتاً لاحقاً في اليوم نفسه. ملف المراجعة العربية السابقة يحمل تاريخ 11 تشرين الثاني ويركّز على عرض المصاريف والصفحات. هذه تواريخ ملفات محلية يمكن أن تتغير بالنسخ؛ ليست بديلاً عن تاريخ commit ولا تثبت ترتيب كل التعديلات.

`build-correlation.log`

السجل يحتوي Build succeeded و0 Error(s)، مع تحذيرات، لكنه سجل قديم وليس تحققاً من كل الملفات الحالية. يتضمن تحذير إخفاء SaveChangesAsync وتحذيرات حزم؛ يلزم تقييمها عند إعادة البناء لاحقاً. لم أجد في سجلي البناء والاستعادة نتيجة تشغيل تثبت مرور جميع اختبارات correlation، ووجود عبارات PASS داخل كود الاختبار ليس نتيجة تشغيل.

**الاستنتاج الأقرب:** كنت تعمل على تحسين التدقيق وتتبع الطلبات مع تجارب إشعارات وتذكير، ثم راجعت مشاكل عرض المصاريف والصفحات. نقطة التوقف الدقيقة غير مؤكدة؛ ما في commit حديث أو ملاحظة صريحة تقول «الخطوة التالية». آخر ميزة أعمال مضافة في Git هي مجموعة عمليات الإضافة والعرض، لكن لا أقدر أسميها آخر ميزة مكتملة ومختبرة. تتبّع الطلبات هو أقرب جزء محلي عنده سيناريوهات تحقق مكتوبة، وليس دليلاً على اكتمال النظام.

# من وين أرجع اليوم

**اختياري لنقطة رجوع واحدة: إعادة فحص كلمة السر داخل تسجيل الدخول.** حتى لو آخر جلسة كانت عن الصفحات، هذا خلل محدد وصغير نسبياً في أساس الهوية التي تعتمد عليها بقية الصلاحيات.

افتح:

`ExpenseFlow.Application/Features/Dashboard/Auth/Login/LoginHandler.cs`

`LoginHandler.Handle`

واستعن بالدالة الموجودة أصلاً:

`ExpenseFlow.Application/Services/Helper/PasswordHelper.cs`

`PasswordHelper.CheckPassword`

**أول خطوة صغيرة تعملها بإيدك لاحقاً:** بعد التأكد أن المستخدم موجود وقبل استدعاء خدمة التوكن، افحص كلمة السر المدخلة مقابل PasswordHash باستخدام الدالة المساعدة. ارفض حالة Failed قبل إصدار توكن أو إضافة جلسة. لا تفك تعليق المقارنة القديمة؛ هي مقارنة نصية وليست تحققاً من hash. إذا رجعت SuccessRehashNeeded، استخدم الـ hash الجديد عند الحفظ. هذا اقتراح عمل لاحق؛ ما عدّلت أي ملف كود ضمن هذه المراجعة.

**كيف تعرف أن الخطوة نجحت؟** بفحص معزول ببيانات وهمية، دون تشغيل Program الرئيسي أو Firebase أو migrations: مستخدم له hash صالح + كلمة سر خاطئة أو فارغة يجب أن يُرفض، ولا تُستدعى IssueTokensAsync ولا تُضاف جلسة أو refresh token. الكلمة الصحيحة تمر إلى خدمة التوكن، والبريد غير الموجود يُرفض. اختبر الدالة المساعدة وحدها أولاً إذا تعذر عزل المعالج، لكن هذا يثبت hashing فقط؛ لا تعتبر الإصلاح مؤكداً قبل اختبار فرع الرفض في المعالج نفسه. حسابات AddBulk الحالية تحتاج معالجة مستقلة لأنها قد تحمل نصاً خاماً في حقل الـ hash.

انتبه لحدود معيار النجاح: معالج الاستثناءات الحالي قد يظهر رفض كلمة السر كـ 500. منع إصدار التوكن هو معيار هذه الخطوة الصغيرة، أما إرجاع status مناسب لخطأ الدخول فيحتاج معالجة الأخطاء واختباراً لاحقاً. لا تبدأ التجربة بتشغيل الـ API الحالي على قاعدة قائمة، لأنه يطبق migrations وseeding تلقائياً كما ذُكر أعلاه.
