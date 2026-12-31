(function ($) {
    "use strict";

    const API_BASE = "/api";
    const TOKEN_KEY = "hrms_jwt_token";
    let currentUser = null;
    let cachedEmployees = [];

    function todayIso() {
        const d = new Date();
        const yyyy = d.getFullYear();
        const mm = String(d.getMonth() + 1).padStart(2, "0");
        const dd = String(d.getDate()).padStart(2, "0");
        return `${yyyy}-${mm}-${dd}`;
    }

    function escapeHtml(value) {
        return $("<div>").text(value == null ? "" : String(value)).html();
    }

    function showAlert(message, type) {
        const cls = type === "success" ? "alert-success" : "alert-error";
        const $el = $(`<div class="alert ${cls}"></div>`).text(message);
        $el.on("click", function () { $(this).remove(); });
        $("#alert-container").append($el);
        setTimeout(() => $el.fadeOut(250, () => $el.remove()), 4500);
    }

    function extractError(xhr) {
        if (xhr.responseJSON) {
            if (xhr.responseJSON.message) return xhr.responseJSON.message;
            if (xhr.responseJSON.errors) {
                const list = Object.values(xhr.responseJSON.errors).flat();
                if (list.length) return list.join(" ");
            }
            if (xhr.responseJSON.title) return xhr.responseJSON.title;
        }
        if (xhr.status === 401) return "Session expired or invalid credentials. Please sign in again.";
        if (xhr.status === 403) return "You do not have permission to perform this action.";
        return "Request failed. Please check your input and try again.";
    }

    function apiRequest(options) {
        const token = localStorage.getItem(TOKEN_KEY);
        return $.ajax({
            url: API_BASE + options.url,
            method: options.method || "GET",
            contentType: options.data ? "application/json" : undefined,
            data: options.data ? JSON.stringify(options.data) : undefined,
            headers: token ? { Authorization: `Bearer ${token}` } : {}
        }).fail(function (xhr) {
            if (xhr.status === 401 && options.url !== "/auth/login") {
                logout(false);
            }
        });
    }

    function isHR() {
        return currentUser && currentUser.role === "HR";
    }

    function isManagerOrHR() {
        return currentUser && (currentUser.role === "HR" || currentUser.role === "Manager");
    }

    function applyRoleVisibility() {
        $(".hr-only").toggleClass("hidden", !isHR());
        $(".manager-or-hr-only").toggleClass("hidden", !isManagerOrHR());
        $("#employees-subtitle").text(
            isHR()
                ? "Create, view, and edit employee records and leave balances."
                : isManagerOrHR()
                    ? "View employee directory and current leave balances."
                    : "View your employee profile and current leave balance."
        );
        $("#stat-pending-label").text(
            isManagerOrHR() ? "Pending Leave Requests" : "My Pending Requests"
        );
    }

    function switchSection(section) {
        $(".nav-tab").removeClass("active");
        $(`.nav-tab[data-section="${section}"]`).addClass("active");
        $(".page-section").addClass("hidden");
        $(`#section-${section}`).removeClass("hidden");

        if (section === "dashboard") loadDashboard();
        if (section === "employees") loadEmployees();
        if (section === "attendance") {
            ensureEmployeesLoaded().done(() => loadAttendance());
        }
        if (section === "leaves") {
            ensureEmployeesLoaded().done(() => loadLeaves());
        }
    }

    function setAuthenticatedUI(user) {
        currentUser = user;
        $("#current-user-name").text(user.fullName);
        $("#current-user-role").text(user.role);
        $("#login-view").addClass("hidden");
        $("#app-view").removeClass("hidden");
        applyRoleVisibility();
        $("#att-date").val(todayIso());
        $("#leave-start").val(todayIso());
        $("#leave-end").val(todayIso());
        updateLeaveDaysPreview();
        switchSection("dashboard");
    }

    function logout(showMsg) {
        localStorage.removeItem(TOKEN_KEY);
        currentUser = null;
        cachedEmployees = [];
        $("#app-view").addClass("hidden");
        $("#login-view").removeClass("hidden");
        if (showMsg !== false) showAlert("Signed out successfully.", "success");
    }

    function loadDashboard() {
        apiRequest({ url: "/dashboard/summary" })
            .done(function (d) {
                $("#dash-today").text(d.todayDate);
                $("#stat-total-employees").text(d.totalEmployees);
                $("#stat-active-employees").text(d.activeEmployees);
                $("#stat-attendance-today").text(d.attendanceTodayTotal);
                $("#stat-present-today").text(d.presentToday);
                $("#stat-pending-leaves").text(d.pendingLeaveRequests);
                $("#stat-my-balance").text(d.myLeaveBalanceDays == null ? "—" : `${d.myLeaveBalanceDays} d`);
            })
            .fail((xhr) => showAlert(extractError(xhr), "error"));
    }

    function populateEmployeeDropdowns(employees) {
        const options = employees.map(
            (e) => `<option value="${e.id}">${escapeHtml(e.employeeCode)} — ${escapeHtml(e.fullName)}</option>`
        ).join("");
        $("#att-employee").html(options);
        $("#leave-employee").html(options);
        if (currentUser && currentUser.employeeId) {
            $("#leave-employee").val(String(currentUser.employeeId));
        }
    }

    function ensureEmployeesLoaded() {
        if (cachedEmployees.length > 0) {
            populateEmployeeDropdowns(cachedEmployees);
            return $.Deferred().resolve(cachedEmployees).promise();
        }
        return apiRequest({ url: "/employees" }).done(function (rows) {
            cachedEmployees = rows;
            populateEmployeeDropdowns(rows);
        });
    }

    function loadEmployees() {
        const search = ($("#employee-search").val() || "").trim();
        const url = search ? `/employees?search=${encodeURIComponent(search)}` : "/employees";
        apiRequest({ url })
            .done(function (rows) {
                if (!search) {
                    cachedEmployees = rows;
                    populateEmployeeDropdowns(rows);
                }
                const $tbody = $("#employees-tbody").empty();
                if (!rows.length) {
                    $tbody.append(`<tr><td colspan="9" class="muted">No employees found.</td></tr>`);
                    return;
                }
                rows.forEach(function (e) {
                    const statusBadge = e.isActive
                        ? `<span class="badge badge-success">Active</span>`
                        : `<span class="badge badge-neutral">Inactive</span>`;
                    const actionCell = isHR()
                        ? `<td class="hr-only"><button type="button" class="btn btn-outline btn-sm btn-edit-emp" data-id="${e.id}">Edit</button></td>`
                        : "";
                    $tbody.append(`
            <tr>
              <td><strong>${escapeHtml(e.employeeCode)}</strong></td>
              <td>${escapeHtml(e.fullName)}</td>
              <td>${escapeHtml(e.email)}</td>
              <td>${escapeHtml(e.department)}</td>
              <td>${escapeHtml(e.jobTitle)}</td>
              <td>${escapeHtml(e.hireDate)}</td>
              <td class="num"><strong>${e.leaveBalanceDays}</strong> d</td>
              <td>${statusBadge}</td>
              ${actionCell}
            </tr>
          `);
                });
            })
            .fail((xhr) => showAlert(extractError(xhr), "error"));
    }

    function openEmployeeForm(emp) {
        $("#employee-form-panel").removeClass("hidden");
        if (emp) {
            $("#employee-form-title").text(`Edit Employee — ${emp.employeeCode}`);
            $("#emp-id").val(emp.id);
            $("#emp-code").val(emp.employeeCode).prop("disabled", true);
            $("#emp-first").val(emp.firstName);
            $("#emp-last").val(emp.lastName);
            $("#emp-email").val(emp.email);
            $("#emp-dept").val(emp.department);
            $("#emp-title").val(emp.jobTitle);
            $("#emp-hire-date").val(emp.hireDate);
            $("#emp-balance").val(emp.leaveBalanceDays);
            $("#emp-active").prop("checked", emp.isActive);
        } else {
            $("#employee-form-title").text("Add Employee");
            $("#employee-form")[0].reset();
            $("#emp-id").val("");
            $("#emp-code").prop("disabled", false);
            $("#emp-hire-date").val(todayIso());
            $("#emp-balance").val(15);
            $("#emp-active").prop("checked", true);
        }
    }

    function loadAttendance() {
        const filterDate = $("#attendance-filter-date").val();
        const url = filterDate ? `/attendance?date=${encodeURIComponent(filterDate)}` : "/attendance";
        apiRequest({ url })
            .done(function (rows) {
                const $tbody = $("#attendance-tbody").empty();
                if (!rows.length) {
                    $tbody.append(`<tr><td colspan="7" class="muted">No attendance records found.</td></tr>`);
                    return;
                }
                rows.forEach(function (a) {
                    const badgeClass =
                        a.status === "Present"
                            ? "badge-success"
                            : a.status === "Absent"
                                ? "badge-danger"
                                : "badge-warning";
                    const actionCell = isManagerOrHR()
                        ? `<td class="manager-or-hr-only">
                 <button type="button" class="btn btn-outline btn-sm btn-edit-att"
                   data-id="${a.id}" data-emp="${a.employeeId}" data-date="${a.date}"
                   data-status="${a.status}" data-notes="${escapeHtml(a.notes || "")}">Edit</button>
               </td>`
                        : "";
                    $tbody.append(`
            <tr>
              <td>${escapeHtml(a.date)}</td>
              <td><strong>${escapeHtml(a.employeeCode)}</strong></td>
              <td>${escapeHtml(a.employeeName)}</td>
              <td>${escapeHtml(a.department)}</td>
              <td><span class="badge ${badgeClass}">${escapeHtml(a.status)}</span></td>
              <td>${escapeHtml(a.notes || "—")}</td>
              ${actionCell}
            </tr>
          `);
                });
            })
            .fail((xhr) => showAlert(extractError(xhr), "error"));
    }

    function resetAttendanceForm() {
        $("#att-edit-id").val("");
        $("#attendance-form-title").text("Record Attendance");
        $("#att-employee").prop("disabled", false);
        $("#att-date").prop("disabled", false).val(todayIso());
        $("#att-status").val("Present");
        $("#att-notes").val("");
        $("#att-submit-btn").text("Save Attendance");
        $("#att-cancel-edit-btn").addClass("hidden");
    }

    function updateLeaveDaysPreview() {
        const start = $("#leave-start").val();
        const end = $("#leave-end").val();
        if (!start || !end) {
            $("#leave-days-preview").text("");
            return;
        }
        const s = new Date(start + "T00:00:00");
        const e = new Date(end + "T00:00:00");
        const diffDays = Math.round((e - s) / 86400000) + 1;
        if (diffDays <= 0) {
            $("#leave-days-preview").text("Invalid range: end date must be on or after start date.");
        } else {
            $("#leave-days-preview").text(`Duration: ${diffDays} calendar day(s)`);
        }
    }

    function loadLeaves() {
        const status = $("#leave-status-filter").val();
        const url = status ? `/leaverequests?status=${encodeURIComponent(status)}` : "/leaverequests";
        apiRequest({ url })
            .done(function (rows) {
                const $tbody = $("#leaves-tbody").empty();
                if (!rows.length) {
                    $tbody.append(`<tr><td colspan="9" class="muted">No leave requests found.</td></tr>`);
                    return;
                }
                rows.forEach(function (l) {
                    const badgeClass =
                        l.status === "Approved"
                            ? "badge-success"
                            : l.status === "Rejected"
                                ? "badge-danger"
                                : "badge-warning";
                    const reviewInfo = l.reviewedByName
                        ? `${escapeHtml(l.reviewedByName)}${l.decisionComment ? `<br><span class="muted small">${escapeHtml(l.decisionComment)}</span>` : ""}`
                        : "—";

                    let actionCell = "";
                    if (isManagerOrHR()) {
                        if (l.status === "Pending") {
                            actionCell = `
                <td class="manager-or-hr-only">
                  <div class="action-group">
                    <button type="button" class="btn btn-success btn-sm btn-approve-leave" data-id="${l.id}">Approve</button>
                    <button type="button" class="btn btn-danger btn-sm btn-reject-leave" data-id="${l.id}">Reject</button>
                  </div>
                </td>`;
                        } else {
                            actionCell = `<td class="manager-or-hr-only muted small">Completed</td>`;
                        }
                    }

                    $tbody.append(`
            <tr>
              <td><strong>${escapeHtml(l.employeeName)}</strong><br><span class="muted small">${escapeHtml(l.employeeCode)}</span></td>
              <td>${escapeHtml(l.leaveType)}</td>
              <td>${escapeHtml(l.startDate)}<br><span class="muted small">to ${escapeHtml(l.endDate)}</span></td>
              <td class="num"><strong>${l.totalDays}</strong></td>
              <td class="num">${l.employeeLeaveBalanceDays} d</td>
              <td>${escapeHtml(l.reason)}</td>
              <td><span class="badge ${badgeClass}">${escapeHtml(l.status)}</span></td>
              <td>${reviewInfo}</td>
              ${actionCell}
            </tr>
          `);
                });
            })
            .fail((xhr) => showAlert(extractError(xhr), "error"));
    }

    // Event bindings
    $(function () {
        // Seeded login autofill chips
        $(".seed-chip").on("click", function () {
            $("#login-email").val($(this).data("email"));
            $("#login-password").val($(this).data("pass"));
        });

        // Login form
        $("#login-form").on("submit", function (e) {
            e.preventDefault();
            const $btn = $("#login-btn").prop("disabled", true).text("Signing in...");
            apiRequest({
                url: "/auth/login",
                method: "POST",
                data: {
                    email: $("#login-email").val().trim(),
                    password: $("#login-password").val()
                }
            })
                .done(function (res) {
                    localStorage.setItem(TOKEN_KEY, res.token);
                    setAuthenticatedUI(res.user);
                })
                .fail((xhr) => showAlert(extractError(xhr), "error"))
                .always(() => $btn.prop("disabled", false).text("Sign In"));
        });

        $("#logout-btn").on("click", () => logout(true));

        // Tabs
        $(".nav-tab").on("click", function () {
            switchSection($(this).data("section"));
        });

        // Dashboard refresh
        $("#refresh-dashboard-btn").on("click", loadDashboard);

        // Employee events
        $("#open-employee-form-btn").on("click", () => openEmployeeForm(null));
        $("#cancel-employee-form-btn").on("click", () => $("#employee-form-panel").addClass("hidden"));

        let searchTimer = null;
        $("#employee-search").on("input", function () {
            clearTimeout(searchTimer);
            searchTimer = setTimeout(loadEmployees, 250);
        });

        $(document).on("click", ".btn-edit-emp", function () {
            const id = Number($(this).data("id"));
            apiRequest({ url: `/employees/${id}` })
                .done((emp) => openEmployeeForm(emp))
                .fail((xhr) => showAlert(extractError(xhr), "error"));
        });

        $("#employee-form").on("submit", function (e) {
            e.preventDefault();
            const id = $("#emp-id").val();
            const payload = {
                firstName: $("#emp-first").val().trim(),
                lastName: $("#emp-last").val().trim(),
                email: $("#emp-email").val().trim(),
                department: $("#emp-dept").val().trim(),
                jobTitle: $("#emp-title").val().trim(),
                hireDate: $("#emp-hire-date").val(),
                leaveBalanceDays: Number($("#emp-balance").val()),
                isActive: $("#emp-active").is(":checked")
            };

            const req = id
                ? { url: `/employees/${id}`, method: "PUT", data: payload }
                : {
                    url: "/employees",
                    method: "POST",
                    data: Object.assign({ employeeCode: $("#emp-code").val().trim() }, payload)
                };

            apiRequest(req)
                .done(function () {
                    showAlert(id ? "Employee updated." : "Employee created.", "success");
                    $("#employee-form-panel").addClass("hidden");
                    cachedEmployees = [];
                    loadEmployees();
                    loadDashboard();
                })
                .fail((xhr) => showAlert(extractError(xhr), "error"));
        });

        // Attendance events
        $("#attendance-filter-date").on("change", loadAttendance);
        $("#attendance-clear-filter-btn").on("click", function () {
            $("#attendance-filter-date").val("");
            loadAttendance();
        });

        $(document).on("click", ".btn-edit-att", function () {
            const $b = $(this);
            $("#att-edit-id").val($b.data("id"));
            $("#attendance-form-title").text(`Update Attendance — ${$b.data("date")}`);
            $("#att-employee").val(String($b.data("emp"))).prop("disabled", true);
            $("#att-date").val($b.data("date")).prop("disabled", true);
            $("#att-status").val($b.data("status"));
            $("#att-notes").val($b.data("notes"));
            $("#att-submit-btn").text("Update Attendance");
            $("#att-cancel-edit-btn").removeClass("hidden");
        });

        $("#att-cancel-edit-btn").on("click", resetAttendanceForm);

        $("#attendance-form").on("submit", function (e) {
            e.preventDefault();
            const editId = $("#att-edit-id").val();
            const req = editId
                ? {
                    url: `/attendance/${editId}`,
                    method: "PUT",
                    data: {
                        status: $("#att-status").val(),
                        notes: $("#att-notes").val().trim() || null
                    }
                }
                : {
                    url: "/attendance",
                    method: "POST",
                    data: {
                        employeeId: Number($("#att-employee").val()),
                        date: $("#att-date").val(),
                        status: $("#att-status").val(),
                        notes: $("#att-notes").val().trim() || null
                    }
                };

            apiRequest(req)
                .done(function () {
                    showAlert(editId ? "Attendance updated." : "Attendance recorded.", "success");
                    resetAttendanceForm();
                    loadAttendance();
                    loadDashboard();
                })
                .fail((xhr) => showAlert(extractError(xhr), "error"));
        });

        // Leave events
        $("#leave-start, #leave-end").on("change", updateLeaveDaysPreview);
        $("#leave-status-filter").on("change", loadLeaves);

        $("#leave-form").on("submit", function (e) {
            e.preventDefault();
            const payload = {
                leaveType: $("#leave-type").val(),
                startDate: $("#leave-start").val(),
                endDate: $("#leave-end").val(),
                reason: $("#leave-reason").val().trim()
            };
            if (isManagerOrHR() && $("#leave-employee").val()) {
                payload.employeeId = Number($("#leave-employee").val());
            }

            apiRequest({ url: "/leaverequests", method: "POST", data: payload })
                .done(function () {
                    showAlert("Leave request submitted.", "success");
                    $("#leave-reason").val("");
                    loadLeaves();
                    loadDashboard();
                })
                .fail((xhr) => showAlert(extractError(xhr), "error"));
        });

        // ---------- In-Page Leave Review Panel (Edit Mode — replaces browser prompt) ----------
        let activeLeaveReview = null;

        function openLeaveReviewPanel(leaveId, actionType, rowSummary) {
            activeLeaveReview = { id: leaveId, action: actionType };
            $("#leave-review-panel").remove();

            const isApprove = actionType === "approve";
            const titleText = isApprove ? "Approve Leave Request" : "Reject Leave Request";
            const btnText = isApprove ? "Confirm Approve" : "Confirm Reject";
            const btnClass = isApprove ? "btn-success" : "btn-danger";
            const labelText = isApprove ? "Approval Comment (optional)" : "Rejection Reason (optional)";

            const panelHtml = `
        <div id="leave-review-panel" class="panel mb-md" style="border: 2px solid ${isApprove ? "#16a34a" : "#dc2626"}; padding: 18px 20px; border-radius: 10px; background: #f8fafc;">
          <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:10px;">
            <h3 style="margin:0; color:${isApprove ? "#15803d" : "#b91c1c"};">${titleText}</h3>
            <button type="button" id="btn-cancel-leave-review" class="btn btn-sm" style="background:#e2e8f0; color:#1e293b;">Cancel</button>
          </div>
          <p class="muted small" style="margin:0 0 12px 0;">${rowSummary}</p>
          <div class="form-group" style="margin-bottom:12px;">
            <label for="leave-review-comment" style="display:block; font-weight:600; margin-bottom:6px;">${labelText}</label>
            <textarea id="leave-review-comment" rows="3" maxlength="300" placeholder="Enter your comment here..." style="width:100%; padding:10px; border:1px solid #cbd5e1; border-radius:6px; font-family:inherit; font-size:14px;"></textarea>
          </div>
          <div class="form-actions" style="display:flex; gap:10px;">
            <button type="button" id="btn-submit-leave-review" class="btn ${btnClass}">${btnText}</button>
            <button type="button" id="btn-cancel-leave-review-2" class="btn" style="background:#e2e8f0; color:#1e293b;">Cancel</button>
          </div>
        </div>`;

            // Place cleanly right above the leave requests table panel
            const $tablePanel = $("#leaves-table-body").closest(".panel");
            if ($tablePanel.length) {
                $tablePanel.before(panelHtml);
            } else {
                $("#leave-form").closest(".panel").after(panelHtml);
            }

            document.getElementById("leave-review-panel")?.scrollIntoView({ behavior: "smooth", block: "center" });
            $("#leave-review-comment").trigger("focus");
        }

        function getLeaveRowSummary($btn) {
            const $tr = $btn.closest("tr");
            const emp = $tr.find("td").eq(0).text().replace(/\s+/g, " ").trim();
            const dates = $tr.find("td").eq(2).text().replace(/\s+/g, " ").trim();
            const days = $tr.find("td").eq(3).text().trim();
            return `<strong>Employee:</strong> ${escapeHtml(emp)} &nbsp;|&nbsp; <strong>Dates:</strong> ${escapeHtml(dates)} &nbsp;|&nbsp; <strong>Days:</strong> ${escapeHtml(days)}`;
        }

        $(document).on("click", ".btn-approve-leave", function () {
            const id = Number($(this).data("id"));
            openLeaveReviewPanel(id, "approve", getLeaveRowSummary($(this)));
        });

        $(document).on("click", ".btn-reject-leave", function () {
            const id = Number($(this).data("id"));
            openLeaveReviewPanel(id, "reject", getLeaveRowSummary($(this)));
        });

        $(document).on("click", "#btn-cancel-leave-review, #btn-cancel-leave-review-2", function () {
            activeLeaveReview = null;
            $("#leave-review-panel").remove();
        });

        $(document).on("click", "#btn-submit-leave-review", function () {
            if (!activeLeaveReview) return;
            const { id, action } = activeLeaveReview;
            const comment = ($("#leave-review-comment").val() || "").trim();
            const isApprove = action === "approve";

            apiRequest({
                url: `/leaverequests/${id}/${action}`,
                method: "POST",
                data: { decisionComment: comment }
            })
                .done(function () {
                    activeLeaveReview = null;
                    $("#leave-review-panel").remove();
                    showAlert(
                        isApprove
                            ? "Leave request approved and balance deducted."
                            : "Leave request rejected. Leave balance was not reduced.",
                        "success"
                    );
                    if (isApprove) cachedEmployees = [];
                    loadLeaves();
                    loadDashboard();
                })
                .fail((xhr) => showAlert(extractError(xhr), "error"));
        });


        // Auto-restore session if JWT exists
        if (localStorage.getItem(TOKEN_KEY)) {
            apiRequest({ url: "/auth/me" })
                .done((user) => setAuthenticatedUI(user))
                .fail(() => logout(false));
        }
    });
})(jQuery);