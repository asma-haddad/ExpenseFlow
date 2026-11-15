# مراجعة GetAllExpenseHandler

هذه نتيجة المراجعة السابقة، محفوظة دون إعادة المراجعة أو تعديل كود المشروع. شملت المراجعة الـ Handler والدوال التي يعتمد عليها، وأسفرت عن ثلاث مشاكل مؤكدة.

## 1. عالية — إمكانية تحميل جميع المصروفات دون حد

مسار الملف: `ExpenseFlow.Application/Extensions/DataExtensions.cs` — السطر 52.

اسم الدالة: `PaginateAsync<TSource, TResult>`.

مسار الملف المرتبط: `ExpenseFlow.Domain/Base/Dto/PaginationRequest.cs` — السطر 5.

الخاصية المرتبطة: `PaginationRequest.PageSize`.

القيمة الافتراضية لـ `PageSize` هي `0`، وبهذه القيمة تتجاوز الدالة `Skip/Take` وتحمّل جميع النتائج المسموحة للمستخدم. كذلك لا يوجد تحقق من القيم السالبة أو حد أعلى، وضرب `PageSize * PageNumber` قد يتجاوز سعة `int`.

**اقتراح الإصلاح:** حجم افتراضي مثل `20`، وحد أعلى مثل `100`، والتحقق من `PageNumber >= 0` وحساب الإزاحة بأمان.

## 2. متوسطة — قيمة ترتيب غير صالحة تُنتج خطأ 500

مسار الملف: `ExpenseFlow.Application/Extensions/DataExtensions.cs` — السطر 101.

اسم الدالة: `SortBy<T>`.

مسار ملف الاستدعاء: `ExpenseFlow.Application/Features/Expense/Query/GetAll/GetAllExpenseHandler.cs` — السطر 72.

اسم دالة الاستدعاء: `GetAllExpenseHandler.Handle`.

يُستخدم `SortProperty` مباشرة لبناء الوصول للخاصية دون تحقق. مثلًا `SortProperty=DoesNotExist` يرمي استثناءً، ويحوّله الـ middleware الحالي إلى `500` بدل رفض المدخلات.

**اقتراح الإصلاح:** قائمة محددة لحقول الترتيب المسموحة، وإرجاع `400` للقيم غير المدعومة.

## 3. متوسطة — ترتيب غير ثابت بين الصفحات

مسار الملف: `ExpenseFlow.Application/Extensions/DataExtensions.cs` — السطران 91 و132.

اسم الدالة: `SortBy<T>`.

عند غياب `SortProperty` لا يُضاف أي `OrderBy`؛ التحويل إلى `IOrderedQueryable` لا يرتّب البيانات. وحتى عند الترتيب بـ `Amount` مثلًا، لا يوجد فاصل تعادل فريد، ما قد يؤدي لتكرار سجلات أو تفويتها أثناء التنقل بين الصفحات.

**اقتراح الإصلاح:** ترتيب افتراضي ثابت، وإضافة `ThenBy(x => x.Id)` عندما يكون حقل الترتيب غير فريد.

## نقطة تتطلب تأكيد قاعدة العمل — نطاق صلاحية عرض القسم

مسار الملف: `ExpenseFlow.Api/Authorization/DashboardAuthorized.cs`.

اسم الدالة: `DashboardAuthorized.OnAuthorization`.

مسار الملف: `ExpenseFlow.Application/Features/Expense/Query/GetAll/GetAllExpenseHandler.cs` — السطر 61.

اسم الدالة: `GetAllExpenseHandler.Handle`.

يوجد فحص فعلي للصلاحيات في `DashboardAuthorized` وفلترة داخل الـ Handler. لكن نطاق `ExpenseViewDepartment` الحالي يعني **الأقسام التي يديرها المستخدم**؛ إن كان المطلوب قسم المستخدم نفسه فشرط `ManagerId == UserId` يحتاج تغييرًا. هذه نقطة تتطلب تأكيد قاعدة العمل، وليست خللًا مؤكدًا.

## ملاحظات التحقق وحدود المراجعة

مسار الملف: `ExpenseFlow.Application/Extensions/DataExtensions.cs`.

اسم الدالة: `PaginateAsync<TSource, TResult>`.

العدّ يُنفّذ على الاستعلام المفلتر قبل تقسيم الصفحات.

مسار الملف: `ExpenseFlow.Infrastructure/Data/AppDbContext.cs`.

اسم الدالة: `ApplyLanguageDatabaseFunctions`.

دالة `Search` مسجّلة كدالة قاعدة بيانات.

لم يُعدّل الكود، ولم تُشغّل اختبارات أو استعلامات على قاعدة البيانات أثناء المراجعة.
