/**
 * Global state variables for pagination
 */
let currentPage = 1, pageSize = 10;
/**
 * Utility to get DOM element by ID
 * @param {string} id - The ID of the element
 * @returns {HTMLElement|null}
 */
const $ = id => document.getElementById(id);

document.addEventListener("DOMContentLoaded", () => {
    initFilters();
    loadEmployeeOptions();
    setupEventListeners();
    loadLeaveData();
});
/**
 * Attaches event listeners to UI components
 */
function setupEventListeners() {
    $("viewModeSelect")?.addEventListener("change", function () {
        $("leaveHistoryFilters")?.classList.toggle("d-none", this.value !== "LeaveHistory");
        resetPageAndReload();
    });
    document.querySelector(".filter-btn")?.addEventListener("click", resetPageAndReload);
    document.querySelector(".reset-btn")?.addEventListener("click", () => {
        if ($("monthSelect")) $("monthSelect").value = new Date().getMonth() + 1;
        if ($("employeeSelect")) $("employeeSelect").value = "";
        resetPageAndReload();
    });
    $("employeeSelect")?.addEventListener("change", resetPageAndReload);
    $("exportExcelBtn")?.addEventListener("click", () => {
        const mode = $("viewModeSelect").value;
        let url = `/Leave/ExportLeaveToExcel?mode=${encodeURIComponent(mode)}`;
        if (mode === "LeaveHistory" && $("monthSelect") && $("yearSelect")) {
            url += `&month=${$("monthSelect").value}&year=${$("yearSelect").value}`;
        }
        window.location.href = url;
    });
}
/**
 * Resets current page to 1 and refreshes the data table
 */
const resetPageAndReload = () => {
    currentPage = 1; updateBanner(); loadLeaveData();
};
/**
 * Initializes filter dropdowns with default values
 */
function initFilters() {
    if ($("monthSelect")) $("monthSelect").value = new Date().getMonth() + 1;
    if ($("yearSelect")) $("yearSelect").innerHTML = `<option value="${new Date().getFullYear()}" selected>${new Date().getFullYear()}</option>`;
    updateBanner();
}
/**
 * Updates the informational banner based on selected view mode and filters
 */
function updateBanner() {
    if (!$("alertBannerText")) {
        return;
    }
    $("alertBannerText").innerHTML = $("viewModeSelect")?.value === "PendingRequests"
        ? `Showing pending leave requests`
        : `Showing history leave requests for <span class="fw-bold">${$("monthSelect")?.options[$("monthSelect").selectedIndex].text} ${$("yearSelect")?.value}</span>`;
}
/**
 * Fetches leave data from the server and renders the table
 */
function loadLeaveData() {
    const mode = $("viewModeSelect").value; const employeeId = $("employeeSelect") ? $("employeeSelect").value : "";

    let url = `/Leave/GetLeaveRequests?mode=${encodeURIComponent(mode)}&page=${currentPage}&pageSize=${pageSize}&employeeId=${encodeURIComponent(employeeId)}`;
    if (mode === "LeaveHistory" && $("monthSelect") && $("yearSelect")) url += `&month=${$("monthSelect").value}&year=${$("yearSelect").value}`;

    fetch(url).then(res => res.json()).then(data => {
        if (!$("leaveTableBody"))
        {
            return;
        }

        $("leaveTableBody").innerHTML = "";
        const exportBtn = $("exportExcelBtn");
        if (!data.items || !data.items.length) {
            const msg = (mode === "LeaveHistory" && $("monthSelect")) ? `There is no data for ${$("monthSelect").options[$("monthSelect").selectedIndex].text}.` : "No records found.";
            $("leaveTableBody").innerHTML = `<tr><td colspan='8' class='text-center text-secondary py-4 fw-medium'>${msg}</td></tr>`;
            if ($("paginationInfo")) $("paginationInfo").innerText = "Showing 0 to 0 of 0 records";
            if (exportBtn)
            {
                exportBtn.classList.add("disabled", "opacity-50");
                exportBtn.style.pointerEvents = "none";
                exportBtn.setAttribute("aria-disabled", "true");
            }

            if (typeof renderPagination === "function")
            {
                renderPagination(0, 0, 1, 1);
            }
            return;
        }

        if (exportBtn)
        {
            exportBtn.classList.remove("disabled", "opacity-50");
            exportBtn.style.pointerEvents = "auto";
            exportBtn.removeAttribute("aria-disabled");
        }

        const pills = { Pending: "orange-pill", Approved: "green-pill", Rejected: "red-pill" };
        const esc = str => str ? str.replace(/'/g, "\\'") : "";

        data.items.forEach(item => {
            const empId = `EMP${item.user_Id.toString().padStart(3, '0')}`;
            const safeRemark = item.remark ? item.remark.replace(/'/g, "\\'") : '';
            const attachmentFileName = item.attachment || item.attachmentPath || '';
            $("leaveTableBody").innerHTML += `
                <tr class="border-bottom border-light-subtle text-nowrap fs-13">
                    <td class="px-2 py-3">${empId}</td>
                    <td class="px-2 py-3">${item.user_Name}</td>
                    <td class="px-2 py-3">${item.department}</td>
                    <td class="px-2 py-3">${item.leaveType}</td>
                    <td class="px-2 py-3">${item.dateRange}</td>
                    <td class="px-2 py-3 text-center">${item.totalDays}</td>
                    <td class="px-2 py-3 text-center"><span class="border rounded-pill d-inline-block text-center ${pills[item.status] || 'gray-pill'}">${item.status}</span></td>
                    <td class="px-3 py-3 text-center">
                        <a href="javascript:void(0)" class="text-primary fw-medium text-decoration-none" 
                           onclick="handleAdminViewClick('${esc(item.leaveType)}', '${item.startDate}', '${item.endDate}', '${item.totalDays}', '${esc(item.reason)}', '${esc(item.user_Name)}', '${empId}', '${esc(attachmentFileName)}', '${item.leaveRequestId}','${safeRemark}')">View Details</a>
                    </td>
                </tr>`;
        });
        if (typeof renderPagination === "function") renderPagination(data.totalRecords, data.items.length, data.currentPage, data.totalPages);
    }).catch(() => {
        const tbody = $("leaveTableBody");
        if (tbody)
        {
            tbody.innerHTML = `<tr><td colspan='8' class='text-center text-danger'>Unable to load data. Please try again later.</td></tr>`;
        }
    });
}

/**
 * Renders pagination controls for the table
 * @param {number} totalRecords - Total items in database
 * @param {number} currentItemsCount - Items on current page
 * @param {number} page - Current page number
 * @param {number} totalPages - Total available pages
 */
function renderPagination(totalRecords, currentItemsCount, page, totalPages) {
    const info = $("paginationInfo");
    const container = $("paginationContainer");
    const footer = document.querySelector(".table-footer");
    const mode = $("viewModeSelect")?.value;

    if (!info || !container || !footer) return;

    const fromRecord = totalRecords === 0 ? 0 : (page - 1) * pageSize + 1;
    const toRecord = totalRecords === 0 ? 0 : (page - 1) * pageSize + currentItemsCount;
    info.innerText = `Showing ${fromRecord} to ${toRecord} of ${totalRecords} records`;

    const mainContainer = $("leaveManagementContainer");
    const userRole = mainContainer ? mainContainer.getAttribute("data-user-role") : "";
    if (userRole === "HR" || userRole === "Admin" || mode === "PendingRequests")
    {
        footer.style.display = "none";
        return;
    }

    footer.style.display = "flex";
    container.innerHTML = "";
    let pagesToRender = totalPages > 0 ? totalPages : 1;

    const createBtn = (label, targetPage, isDisabled, isActive) => {
        const btn = document.createElement("button");
        btn.className = `btn ${isActive ? 'btn-primary' : 'btn-outline-secondary'}`;
        btn.innerText = label;
        btn.disabled = isDisabled || totalRecords === 0;
        if (!isDisabled && totalRecords > 0)
        {
            btn.onclick = () => changePage(targetPage);
        }
        container.appendChild(btn);
    };

    createBtn("Previous", page - 1, page <= 1, false);
    for (let i = 1; i <= pagesToRender; i++)
    {
        createBtn(i, i, false, i === page);
    }
    createBtn("Next", page + 1, page >= pagesToRender, false);
}

/**
 * Updates current page index and reloads data
 * @param {number} p - The page number to navigate to
 */
const changePage = (p) => { currentPage = p; loadLeaveData(); };

/**
 * Converts date strings to YYYY-MM-DD format for HTML date inputs
 * @param {string} str - Date in MM/DD/YYYY format
 * @returns {string} Formatted date string
 */
const formatToInputDate = (str) => {
    if (!str) return "";

    const parts = str.split('/');
    if (parts.length === 3)
    {
        const month = parts[0].padStart(2, '0');
        const day = parts[1].padStart(2, '0');
        const year = parts[2];
        return `${year}-${month}-${day}`;
    }

    return str;
};

/**
 * Populates and displays the leave details/action modal
 */
function openLeaveModal(mode, leaveType, start, end, total, reason, name, id, file, reqId, remark) {
   
    const leaveSelect = $("modalLeaveType");
    leaveSelect.innerHTML = `<option value="${leaveType}">${leaveType}</option>`;
    leaveSelect.value = leaveType;

    $("modalLeaveRequestId").value = reqId || '';
    $("modalStartDate").value = formatToInputDate(start);
    $("modalEndDate").value = formatToInputDate(end);
    $("modalTotalDays").value = total || '';
    $("modalReason").value = reason || '';
    if (name) $("modalEmpName").value = name;
    if (id) $("modalEmpId").value = id;

    const isView = mode === 'view', isDecision = mode === 'decision';

    $("modalTitle").innerText = isView ? "View Leave Request Details" : isDecision ? "Leave Decision Form" : mode === 'update' ? "Update Leave" : "Request a Leave";
    $("modalSubTitle").innerText = isView ? "Review submitted leave form statements logs." : isDecision ? "Please review the leave request details and provide your decision." : mode === 'update' ? "Modify your pending request parameters below." : "Please fill in the details below to request leave.";
    $("modalSubmitBtn").innerText = mode === 'update' ? "Save Changes" : "Apply";

    $("modalSubmitBtn").classList.toggle('d-none', isView || isDecision);

    if ($("attachmentSection"))
    {
        $("attachmentSection").classList.toggle('d-none', isView || isDecision);
    }

    const adminAttachmentSection = $("adminAttachmentLinkSection");
    const hasValidFile = file && file !== 'null' && file !== '' && file !== 'undefined';

    if (adminAttachmentSection)
    {
        if ((isView || isDecision) && hasValidFile)
        {
            adminAttachmentSection.classList.remove('d-none');
            const attachmentLink = $("modalAttachmentLink");
            if (attachmentLink)
            {
                attachmentLink.href = `/Leave/DownloadAttachment?fileName=${encodeURIComponent(file)}`;
                attachmentLink.className = "btn btn-primary btn-sm px-3 py-1.5 fw-semibold shadow-none";
                attachmentLink.innerText = "Download Attachment";
                attachmentLink.setAttribute('target', '_blank');
            }
        } else
        {
            adminAttachmentSection.classList.add('d-none');
        }
    }
    // --- Remark Section Handling ---
    const remarkSection = $("remarkSection");
    const modalRemark = $("modalRemark");

    if (remarkSection && modalRemark)
    {
        if (isView)
        {
            if (remark && remark !== 'null' && remark !== '' && remark !== 'undefined')
            {
                remarkSection.classList.remove('d-none');
                modalRemark.value = remark;
                modalRemark.toggleAttribute('disabled', true);
                modalRemark.classList.add('custom-bg-light', 'custom-not-allowed');
            } else
            {
                remarkSection.classList.add('d-none');
            }
        }
        else if (isDecision)
        {
            remarkSection.classList.remove('d-none');
            modalRemark.removeAttribute('disabled');
            modalRemark.value = '';
            modalRemark.placeholder = "Enter remark here...";
        }
        else
        {
            remarkSection.classList.add('d-none');
        }
    }
    $("btnAccept").classList.toggle('d-none', !isDecision);
    $("btnReject").classList.toggle('d-none', !isDecision);

    const cancelBtn = document.getElementById('modalCancelBtn');
    if (cancelBtn)
    {
        cancelBtn.innerText = isView ? 'Close' : 'Cancel';
    }
    if (file && (isView || isDecision))
    {
        $("adminAttachmentLinkSection").classList.remove('d-none');
        $("modalAttachmentLink").innerText = "Download Attachment";
        
        $("modalAttachmentLink").href = `/Leave/DownloadAttachment?fileName=${encodeURIComponent(file)}`;
    } else
    {
        $("adminAttachmentLinkSection").classList.add('d-none');
    }

    if (isDecision && $("modalRemark"))
    {
        $("modalRemark").removeAttribute('disabled'); $("modalRemark").value = '';
    }

    [$("modalLeaveType"), $("modalStartDate"), $("modalEndDate"), $("modalReason")].forEach(f => {
        if (!f) return;
        f.toggleAttribute('disabled', isView || isDecision);
        f.classList.toggle('custom-bg-light', isView || isDecision);
        f.classList.toggle('custom-not-allowed', isView || isDecision);
    });

    document.querySelectorAll('.dynamic-star').forEach(s => s.classList.toggle('d-none', isView || isDecision));
    if ($("popupToggle")) $("popupToggle").checked = true;
}

/**
 * Submits the approval or rejection decision to the server
 * @param {string} decision - 'Approved' or 'Rejected'
 */
function handleLeaveDecision(decision) {
    const remark = $("modalRemark").value.trim();

    if (decision === 'Rejected' && remark === "")
    {
        alert("Please enter a remark before rejecting.");
        $("modalRemark").focus();
        return;
    }

    fetch('/Leave/UpdateLeaveStatus', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ LeaveRequestId: $("modalLeaveRequestId").value, Status: decision, Remark: $("modalRemark").value })
    }).then(res => res.json()).then(data => {
        if (data.success)
        {
            alert("Decision saved successfully!"); location.reload();
        }
        else alert("Error: " + data.message);
    });
}

/**
 * Logic to switch between View and Decision mode based on system status
 */
function handleAdminViewClick(leaveType, start, end, total, reason, name, id, file, reqId, remark) {
    const mode = $("viewModeSelect").value === "PendingRequests" ? 'decision' : 'view';
    openLeaveModal(mode, leaveType, start, end, total, reason, name, id, file, reqId, remark);
}

/**
 * Populates the employee filter dropdown
 */
function loadEmployeeOptions() {
    fetch('/Leave/GetEmployees')
        .then(res => res.json())
        .then(data => {
            const select = $("employeeSelect");
            if (!select) return;
            select.innerHTML = '<option value="">All Employees</option>';
            data.forEach(emp => {
                select.innerHTML += `<option value="${emp.id}">${emp.name}</option>`;
            });
        });
}