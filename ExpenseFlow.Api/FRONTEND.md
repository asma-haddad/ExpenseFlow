# الواجهة المحلية

من جذر المشروع:

```powershell
dotnet run --project ExpenseFlow.Api/ExpenseFlow.Api.csproj --launch-profile http
```

افتح http://localhost:5180/ وسجّل الدخول بحساب موجود. يعرض التطبيق المصاريف المسموح بها للحساب، مع التحديث والصفحات وتسجيل الخروج المحلي. التوكن في ذاكرة الصفحة فقط؛ تحديث الصفحة يتطلب الدخول مجددًا. تسجيل الخروج يمسح التوكن من الواجهة ولا يلغي جلسة الخادم (لا يوجد مسار Logout في هذا التنفيذ).

## عقد الـ API

- `POST /api/Dashboard/DashboardAuth/Login`: JSON يحتوي `email`, `password`, `session: { browserInfo }`. النجاح: `{ "token": "..." }` دون غلاف `data`.
- `GET /api/Dashboard/DashboardExpense/GetAllExpense?PageNumber=0&PageSize=20&SortProperty=Id&IsAsc=true`: ترويسة `Authorization: Bearer <token>` و`Accept-Language: ar`.
- الرد: `{ "pageNumber": 0, "totalPages": 1, "totalDataCount": 6, "data": [...] }`. العدد هنا مثال للشكل فقط؛ الواجهة لا تستخدم بيانات تجريبية.
- كل عنصر يحتوي `title` (قاموس لغات)، `amount`، `expenseStatus`. الحالات: `PendingManagerApproval`, `PendingFinanceApproval`, `Approved`, `Rejected`. لا يحدد الرد عملة.
- الصفحات تبدأ من الصفر. الخادم يطبق `ExpenseViewOwn` أو `ExpenseViewDepartment` أو `ExpenseViewAll`؛ لا ترسل الواجهة معرّف مستخدم أو صلاحيات بديلة.

## التحقق

نجح البناء وفحص JavaScript. أعادت الصفحة والملفات HTTP 200. نجح Login الفعلي بحساب Seeder الموجود، ثم أعاد GetAllExpense ستة مصاريف. أعادت صفحة خارج النطاق قائمة فارغة، وأعاد الطلب دون توكن 401. لم يتوفر متصفح لأتمتة الفحص البصري والتفاعلي، ولم تُختبر أدوار الموظف والمدير بحسابات منفصلة.

أُصلح GetAllExpense حتى لا يستدعي دالة البحث عندما يكون نص البحث فارغًا؛ قاعدة البيانات المحلية تفتقد `public.search(jsonb,text)`. البحث النصي خارج نطاق هاتين الشاشتين وما زال يحتاج إعداد هذه الدالة. معالجة الاستثناءات الحالية في الخادم تحول بعض أخطاء الدخول والصلاحيات إلى 500؛ تعرض الواجهة رسالة خطأ خادم في هذه الحالة.
