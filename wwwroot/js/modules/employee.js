/**
 * validateProfileForm
 * @returns {boolean}
 */
function validateProfileForm() {
    var phoneInput = document.getElementById("popupNewPhone");
    var addressInput = document.getElementsByName("NewAddress")[0];

    var phone = phoneInput ? phoneInput.value.trim() : "";
    var address = addressInput ? addressInput.value.trim() : "";

    var rawPhone = phone.replace(/[^0-9]/g, '');

    if (rawPhone === "" && address === "") {
        return true;
    }
    return true; 
}

/**
 * Controls the profile notification red dot visibility
 */
document.addEventListener("DOMContentLoaded", function () {
    const currentUrl = window.location.href.toLowerCase();

    if (currentUrl.includes("/employee/profile")) {
        document.cookie = "hasProfileNoti=; path=/; expires=Thu, 01 Jan 1970 00:00:00 UTC; SameSite=Lax;";
    }

    else if (document.cookie.includes("hasProfileNoti=true")) {
        const dot = document.getElementById('profileNotiDot');
        if (dot) {
            dot.classList.remove('d-none');
        }
    }
});

/**
 * Employee Filter, Reset, Export Management
 */
document.addEventListener("DOMContentLoaded", function () {
    const $ = id => document.getElementById(id);  
    const tableBody = $("employeeTableBody");
    if (!tableBody) return;

    function loadEmployeeData(page=1) {
        const statusSelect = document.getElementById("statusSelect");
        const deptSelect = document.getElementById("deptSelect");

        const status = statusSelect ? statusSelect.value : "Active";
        const dept = deptSelect ? deptSelect.value : "All";

        fetch(`/Employee/GetFilteredEmployees?status=${status}&department=${dept}&page=${page}`)
            .then(response => response.text()) 
            .then(html => {
                tableBody.innerHTML = html;

                const exportBtn = document.getElementById("exportExcelBtn");
                const hasRecords = document.querySelectorAll("#employeeTableBody tr").length > 0
                    && !document.querySelector("#employeeTableBody tr td[colspan]");

                if (exportBtn) {
                    exportBtn.disabled = !hasRecords;
                }
            })
            .catch(error => console.error("Error loading data:", error));
    }

    document.querySelector(".filter-btn")?.addEventListener("click", loadEmployeeData);

    document.querySelector(".reset-btn")?.addEventListener("click", () => {
        if ($("statusSelect")) $("statusSelect").value = "Active";
        if ($("deptSelect")) $("deptSelect").value = "All";
        loadEmployeeData();
    });

    $("exportExcelBtn")?.addEventListener("click", () => {
        const status = $("statusSelect")?.value || "Active";
        const dept = $("deptSelect")?.value || "All";
        window.location.href = `/Employee/ExportEmployeeToExcel?status=${status}&department=${dept}`;
    });
});

/**
 * Toggles the visibility of the template link container based on whether a file has been selected.
 */
function toggleTemplateLink(input) {
    const templateContainer = document.getElementById('templateContainer');
    if (templateContainer) {
        templateContainer.style.display = input.files.length > 0 ? 'block' : 'none';
    }
}

/**
 * handleExcelImport
 * @param {any} event
 * @returns
 */
async function handleExcelImport(event) {
    const file = event.target.files[0];
    if (!file) return;

    const formData = new FormData();
    formData.append("file", file);

    const token = document.getElementById("RequestVerificationToken").value;

    const response = await fetch('/Employee/Import', {
        method: 'POST',
        headers: {
            "RequestVerificationToken": token
        },
        body: formData
    });

    if (response.headers.get("content-type").includes("application/vnd.openxmlformats")) {
        const blob = await response.blob();
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = "ErrorReport.xlsx";
        a.click();

        const errorType = response.headers.get("X-Import-Error-Type");
        if (errorType === "InvalidFormat") {
            const wantTemplate = confirm("Invalid Template format. Do you want to download the correct template?");
            if (wantTemplate) {
                window.location.href = '/Employee/DownloadTemplate';
            }
        } else {
            alert("Import finished with errors. Error report has been downloaded.");
        }
    } else {
        const result = await response.json();
        alert(result.message);
        if (result.success) location.reload();
    }
    
}

/**
 * Opens the Employee Edit/Profile popup panel.
 * @param {any} userId
 * @param {any} isMyTeam
 */
async function openEmployeeEditModal(userId, isMyTeam = false) {
    let modalContainer = document.getElementById("editModalContainer");

    if (!modalContainer) {
        modalContainer = document.createElement("div");
        modalContainer.id = "editModalContainer";
        document.body.appendChild(modalContainer);
    }

    try {
        const response = await fetch(`/Admin/GetEditProfilePopup?userId=${userId}&isMyTeam=${isMyTeam}`);

        if (response.ok) {
            const htmlContent = await response.text();
            modalContainer.innerHTML = htmlContent;

            const cssToggle = document.getElementById(`editToggle-${userId}`);
            if (cssToggle) {
                cssToggle.checked = true;
            }

        } else {
            alert("Failed to load employee profile data.");
        }

    } catch (error) {
        alert("An error occurred while opening the profile.");
    }
}

/**
 * Closes the active employee edit popup panel.
 * @param {any} userId
 */
function closeEmployeeEditModal(userId) {
    const toggle = document.getElementById(`editToggle-${userId}`);
    if (toggle) {
        toggle.checked = false;
    }

    setTimeout(() => {
        const modalContainer = document.getElementById("editModalContainer");
        if (modalContainer) modalContainer.innerHTML = "";
        location.reload();
    }, 200);
}

/**
 * Department selection for department head
 * @param {any} checkboxId
 * @param {any} containerId
 */
function toggleDeptSelect(checkboxId, containerId) {
    const checkbox = document.getElementById(checkboxId);
    const container = document.getElementById(containerId);

    if (checkbox && container) {
        if (checkbox.checked) {
            container.classList.remove('d-none');
            container.style.display = '';
        } else {
            container.classList.add('d-none');
        }
    }
}

/**
 * Submit employee update
 * @param {any} event
 */
async function submitEmployeeUpdate(event) {
    event.preventDefault();

    const userIdEl = document.getElementById("hdnUserId");
    const deptSelect = document.getElementById("targetDeptSelect");
    const isDeptHeadEl = document.getElementById('isDeptHeadEdit');
    const empStatusEl = document.getElementById("empStatusEdit");
    const resignDateEl = document.getElementById("txtResignDate");
    const resignReasonEl = document.getElementById("txtResignReason");

    const positionEl = document.getElementById("txtPositionEdit");
    const deptIdEl = document.getElementById("selectDeptEdit");

    const userId = parseInt(userIdEl?.value);
    const isDeptHead = isDeptHeadEl?.checked || false;

    let resignDate = null;
    let resignReason = null;
    if (empStatusEl.value === "Active") {
        resignDate = resignDateEl?.value;
        resignReason = resignReasonEl?.value;
    } else {
        if (!resignDate || !resignReason) {
            alert("Please fill in Resign Date and Reason.");
            return;
        }
    }

    let managedDeptId = null;
    if (isDeptHead && deptSelect && deptSelect.value !== "") {
        managedDeptId = parseInt(deptSelect.value);
    }

    const payload = {
        User_Id: userId,
        AccountStatus: empStatusEl?.value || "Active",
        ResignDateStr: resignDateEl?.value || null,
        ResignReason: resignReasonEl?.value || null,
        IsDepartmentHead: isDeptHead,
        ManagedDeptId: managedDeptId
    };

    try {
        const response = await fetch('/Admin/UpdateEmployee', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        const result = await response.json();

        if (response.ok && result.success) {
            alert(result.message);
            closeEmployeeEditModal(userId);
            window.location.reload();
        } else {
            alert("Error: " + (result.message || "Failed to update profile."));
        }
    } catch (error) {
        alert("An error occurred. Please check the console.");
    }
}

$(document).ready(function () {
    var successMsg = $('#successMessage').val();
    if (successMsg) {
        alert(successMsg);
    }

    initMasks();

    $('#registerToggle, #popupToggle').on('change', function () {
        if ($(this).is(':checked')) {
            setTimeout(initMasks, 100);
        }
    });

    setupEventListeners();
});

/**
 * Initializes input masking format rules for phone number and NRC.
 */
function initMasks() {
    var phoneInput = $('#popupNewPhone, #regPhone');

    phoneInput.unmask();
    phoneInput.off('keydown.cursorFix input.cursorFix');

    phoneInput.mask('00-000-000-000', {
        clearIfNotMatch: false,
        reverse: false
    });

    phoneInput.on('keydown.cursorFix', function () {
        this._oldLength = this.value.length;
        this._oldCursor = this.selectionStart;
    });

    phoneInput.on('input.cursorFix', function () {
        var inputEl = this;
        var savedCursor = inputEl._oldCursor;
        var oldLen = inputEl._oldLength;

        setTimeout(function () {
            var newLen = inputEl.value.length;

            if (oldLen !== undefined && newLen > oldLen) {
                savedCursor += (newLen - oldLen);
            } else if (oldLen !== undefined && newLen < oldLen) {
                savedCursor -= (oldLen - newLen);
            } else {
                savedCursor = inputEl.selectionStart;
            }

            inputEl.setSelectionRange(savedCursor, savedCursor);
        }, 0);
    });

    if ($('#regNrc').length) {
        $('#regNrc').mask('00/AAAAAA(N)000000', {
            translation: {
                'A': { pattern: /[A-Za-z]/ },
                '0': { pattern: /[0-9]/ }
            }
        });
    }
}

/**
 * to clean up input masks and extract raw data values right before form submission.
 */
function setupEventListeners() {
    $('#frmUpdateEmployee, form').off('submit.maskClean');

    $('form').on('submit.maskClean', function (e) {
        var popupPhone = $('#popupNewPhone');
        if (popupPhone.length && typeof popupPhone.cleanVal === "function") {
            var rawPhone = popupPhone.cleanVal();
            if (!rawPhone) rawPhone = popupPhone.val().replace(/[^0-9]/g, '');
            popupPhone.val(rawPhone);
        }

        var regPhone = $('#regPhone');
        if (regPhone.length && typeof regPhone.cleanVal === "function") {
            regPhone.val(regPhone.cleanVal());
        }

        var regNrc = $('#regNrc');
        if (regNrc.length && typeof regNrc.cleanVal === "function") {
            regNrc.val(regNrc.cleanVal());
        }
    });
}

/**
 * Fetches available position and department options.
 */
function loadRegistrationOptions() {
    const roleId = parseInt(document.getElementById("regRoleId").value);

    fetch('/Admin/GetRegistrationData?roleId=${roleId}')
        .then(response => response.json())
        .then(data => {

            const posSelect = document.getElementById("regPosition");
            posSelect.innerHTML = '<option value="" disabled selected>Select Position</option>';
            data.positions.forEach(pos => {
                posSelect.innerHTML += `<option value="${pos}">${pos}</option>`;
            });

            const deptSelect = document.getElementById("regDeptId");
            deptSelect.innerHTML = '<option value="" disabled selected>Select Department</option>';
            data.departments.forEach(dept => {
                deptSelect.innerHTML += `<option value="${dept.id}">${dept.name}</option>`;
            });
        });
}

var registerToggle = document.getElementById("registerToggle");

if (registerToggle) {
    registerToggle.addEventListener("change", function () {
        if (this.checked) {
            loadRegistrationOptions();
        }
    });
}