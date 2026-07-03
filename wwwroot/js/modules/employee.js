/**
 * validateProfileForm
 * @returns {boolean}
 */
function validateProfileForm() {
    var phone = document.getElementsByName("NewPhoneNumber")[0].value.trim();
    var address = document.getElementsByName("NewAddress")[0].value.trim();

    if (phone === "" && address === "") {
        alert("Please fill out at least one field (Phone or Address) to submit.");
        return false; 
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

    function loadEmployeeData() {
        const status = statusSelect ? statusSelect.value : "Active";
        const dept = deptSelect ? deptSelect.value : "All";

        fetch(`/Employee/GetFilteredEmployees?status=${status}&department=${dept}`)
            .then(response => response.text()) 
            .then(html => {
                tableBody.innerHTML = html;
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
        alert("Import finished with errors. Error report has been downloaded.");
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
        console.error("Error:", error);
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
 * Departmetn selection for department head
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

    const userId = parseInt(userIdEl?.value);
    const isDeptHead = isDeptHeadEl?.checked || false;

    console.log("Dropdown element:", deptSelect);
    console.log("Dropdown value:", deptSelect ? deptSelect.value : "ID ကို ရှာမတွေ့ပါ");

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
        ManagedDeptId: isDeptHead ? parseInt(document.getElementById("targetDeptSelect").value) : null
    };

    console.log("Sending Payload:", payload);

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
        console.error("Submission error:", error);
        alert("An error occurred. Please check the console.");
    }
}

$(document).ready(function () {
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
    $('#regPhone, #popupNewPhone').mask('00-000-000-000');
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
    $('#frmUpdateEmployee').on('submit', function () {
        var phone = $('#regPhone').cleanVal();
        $('#regPhone').val(phone);

        var nrc = $('#regNrc').cleanVal();
        $('#regNrc').val(nrc);
    });
}

/**
 * Fetches available position and department options.
 */
function loadRegistrationOptions() {
    fetch('/Admin/GetRegistrationData')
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

document.getElementById("registerToggle").addEventListener("change", function () {
    if (this.checked) {
        loadRegistrationOptions();
    }
})