"use strict";
(() => {
  const $ = id => document.getElementById(id);
  const routes = {
    login: "/api/Dashboard/DashboardAuth/Login",
    expenses: "/api/Dashboard/DashboardExpense/GetAllExpense"
  };
  // Keep credentials out of persistent browser storage. Authorization stays on the API.
  let token = null;
  let page = 0;
  let totalPages = 0;
  let activeRequest = null;
  const statuses = {
    PendingManagerApproval: ["بانتظار موافقة المدير", ""],
    PendingFinanceApproval: ["بانتظار موافقة المالية", ""],
    Approved: ["موافق عليه", "approved"],
    Rejected: ["مرفوض", "rejected"]
  };
  const amountFormat = new Intl.NumberFormat("ar", { maximumFractionDigits: 2 });
  function message(id, text, error = false) {
    $(id).textContent = text;
    $(id).classList.toggle("error", error);
  }
  async function request(url, options = {}) {
    const controller = new AbortController();
    activeRequest = controller;
    const timeout = setTimeout(() => controller.abort(), 30000);
    try {
      const response = await fetch(url, {
        ...options, cache: "no-store", signal: controller.signal,
        headers: { Accept: "application/json", "Accept-Language": "ar", ...options.headers }
      });
      if (!response.ok) {
        const error = new Error("HTTP request failed");
        error.status = response.status;
        throw error;
      }
      return await response.json();
    } finally {
      clearTimeout(timeout);
      if (activeRequest === controller) activeRequest = null;
    }
  }
  function errorText(error, login = false) {
    if (error.status === 401) return login ? "تعذّر تسجيل الدخول. تحقق من البريد وكلمة المرور." : "انتهت الجلسة أو لم تعد صالحة. سجّل الدخول مجددًا.";
    if (error.status === 403) return "ليس لديك صلاحية لعرض المصاريف. راجع مسؤول النظام.";
    if (error.status === 400) return login ? "تحقق من البريد الإلكتروني وكلمة المرور وحاول مجددًا." : "تعذّر قبول طلب المصاريف. حاول مجددًا.";
    if (error.status === 429) return "طلبات كثيرة خلال وقت قصير. انتظر قليلًا ثم حاول مجددًا.";
    if (error.status >= 500) return "حدث خطأ في الخادم. حاول مجددًا أو راجع مسؤول النظام.";
    if (error.name === "AbortError") return "انتهت مهلة الطلب. تحقق من الاتصال وحاول مجددًا.";
    if (error instanceof TypeError) return "تعذّر الاتصال بالخادم. تحقق من تشغيل المشروع ومن اتصالك.";
    return "تعذّر قراءة رد الخادم. حاول مجددًا أو راجع مسؤول النظام.";
  }
  function showLogin(text = "", error = false) {
    token = null;
    activeRequest?.abort();
    $("expenses-view").hidden = true;
    $("login-view").hidden = false;
    $("expenses-body").replaceChildren();
    $("password").value = "";
    message("login-message", text, error);
    $("email").focus();
  }
  function titleOf(title) {
    if (!title || typeof title !== "object") return "بلا عنوان";
    return title.ar || title.en || Object.values(title).find(value => typeof value === "string" && value.trim()) || "بلا عنوان";
  }
  async function loadExpenses(targetPage = 0) {
    const requestToken = token;
    $("refresh").disabled = true;
    $("pagination").hidden = true;
    $("table-wrap").hidden = true;
    $("expenses-body").replaceChildren();
    $("count").textContent = "المصاريف";
    $("expenses-view").setAttribute("aria-busy", "true");
    message("expenses-message", "جارٍ تحميل المصاريف…");
    try {
      // The API uses zero-based pages; a unique sort keeps pagination stable.
      const query = new URLSearchParams({ PageNumber: targetPage, PageSize: 20, SortProperty: "Id", IsAsc: true });
      const result = await request(`${routes.expenses}?${query}`, { headers: { Authorization: `Bearer ${requestToken}` } });
      if (token !== requestToken) return;
      if (!Array.isArray(result.data) || !Number.isInteger(result.totalPages) || !Number.isInteger(result.totalDataCount)) throw new Error("Invalid response");
      page = targetPage;
      totalPages = result.totalPages;
      $("count").textContent = `${result.totalDataCount} مصروف`;
      for (const expense of result.data) {
        const row = document.createElement("tr");
        const title = document.createElement("td");
        title.textContent = titleOf(expense.title);
        const amount = document.createElement("td");
        amount.textContent = typeof expense.amount === "number" ? amountFormat.format(expense.amount) : "—";
        const statusCell = document.createElement("td");
        const badge = document.createElement("span");
        const status = statuses[expense.expenseStatus] || ["حالة غير معروفة", ""];
        badge.textContent = status[0];
        badge.className = `badge ${status[1]}`;
        statusCell.append(badge);
        row.append(title, amount, statusCell);
        $("expenses-body").append(row);
      }
      message("expenses-message", result.data.length ? "" : "لا توجد مصاريف لعرضها في هذه الصفحة ضمن صلاحيات حسابك.");
      $("table-wrap").hidden = !result.data.length;
      $("pagination").hidden = totalPages <= 1;
      $("previous").disabled = page <= 0;
      $("next").disabled = page + 1 >= totalPages;
      $("page-label").textContent = `الصفحة ${page + 1} من ${totalPages}`;
    } catch (error) {
      if (token !== requestToken) return;
      if (error.status === 401) showLogin(errorText(error), true);
      else message("expenses-message", errorText(error), true);
    } finally {
      $("refresh").disabled = false;
      $("expenses-view").setAttribute("aria-busy", "false");
    }
  }
  $("login-form").addEventListener("submit", async event => {
    event.preventDefault();
    $("login-button").disabled = true;
    $("login-form").setAttribute("aria-busy", "true");
    message("login-message", "جارٍ تسجيل الدخول…");
    try {
      const result = await request(routes.login, {
        method: "POST", headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email: $("email").value.trim(), password: $("password").value, session: { browserInfo: navigator.userAgent } })
      });
      if (typeof result.token !== "string" || !result.token.trim()) throw new Error("Missing token");
      token = result.token;
      $("password").value = "";
      $("login-view").hidden = true;
      $("expenses-view").hidden = false;
      $("expenses-title").focus();
      await loadExpenses();
    } catch (error) {
      message("login-message", errorText(error, true), true);
    } finally {
      $("login-button").disabled = false;
      $("login-form").setAttribute("aria-busy", "false");
    }
  });
  $("logout").addEventListener("click", () => showLogin("تم تسجيل الخروج من الواجهة."));
  $("refresh").addEventListener("click", () => loadExpenses(page));
  $("previous").addEventListener("click", () => loadExpenses(page - 1));
  $("next").addEventListener("click", () => loadExpenses(page + 1));
})();
