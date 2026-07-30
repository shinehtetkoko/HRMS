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
 * Soft Delete Employee
 * @param {number} userId
 * @param {string} userName
 */
async function deleteUser(userId, userName) {
    if (!confirm(`Are you sure you want to delete "${userName}"? This record will be hidden from the directory.`)) {
        return;
    }

    const token = document.getElementById("RequestVerificationToken")?.value;

    const formData = new FormData();
    formData.append("userId", userId);

    try {
        const response = await fetch('/Admin/DeleteUser', {
            method: 'POST',
            headers: {
                'RequestVerificationToken': token
            },
            body: formData
        });

        const result = await response.json();

        if (response.ok && result.success) {
            alert(result.message);
            window.location.reload();
        } else {
            alert("Error: " + (result.message || "Failed to delete employee."));
        }
    } catch (error) {
        alert("An error occurred while deleting the employee.");
    }
}
async function restoreUser(userId, userName) {
    if (!confirm(`Are you sure you want to restore "${userName}" back to Active employees?`)) {
        return;
    }

    const token = document.getElementById("RequestVerificationToken")?.value;
    const formData = new FormData();
    formData.append("userId", userId);

    try {
        const response = await fetch('/Admin/RestoreUser', {
            method: 'POST',
            headers: { 'RequestVerificationToken': token },
            body: formData
        });

        const result = await response.json();
        if (response.ok && result.success) {
            alert(result.message);
            window.location.reload();
        } else {
            alert("Error: " + (result.message || "Failed to restore employee."));
        }
    } catch (error) {
        alert("An error occurred while restoring the employee.");
    }
}
/**
 * Employee Filter, Reset, Export Management
 */
document.addEventListener("DOMContentLoaded", function () {
    const $ = id => document.getElementById(id);
    const filterBtn = document.querySelector(".filter-btn");
    if (filterBtn) {
        filterBtn.addEventListener("click", function (e) {
            if (!window.location.pathname.includes('/Admin/EmployeeDirectory')) {
                return;
            }
            e.preventDefault();
            const status = $("statusSelect")?.value || "Active";
            const dept = $("deptSelect")?.value || "All";
            window.location.href = `/Admin/EmployeeDirectory?status=${encodeURIComponent(status)}&department=${encodeURIComponent(dept)}&page=1`;
        });
    }

    const resetBtn = document.querySelector(".reset-btn");
    if (resetBtn) {
        resetBtn.addEventListener("click", function (e) {
            if (!window.location.pathname.includes('/Admin/EmployeeDirectory')) {
                return;
            }
            window.location.href = `/Admin/EmployeeDirectory?status=Active&department=All&page=1`;
        });
    }


    $("exportExcelBtn")?.addEventListener("click", () => {
        const status = $("statusSelect")?.value || "Active";
        const dept = $("deptSelect")?.value || "All";
        window.location.href = `/Employee/ExportEmployeeToExcel?status=${encodeURIComponent(status)}&department=${encodeURIComponent(dept)}`;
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
            alert("Invalid Template format.");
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

    let resignDate = resignDateEl?.value?.trim() || "";
    let resignReason = resignReasonEl?.value?.trim() || "";

    if (empStatusEl.value === "Resigned") {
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
        Position: positionEl?.value || "",
        Dept_Id: deptIdEl ? parseInt(deptIdEl.value) : null,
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
    });
}

/**
 * Fetches available position and department options.
 */
function loadRegistrationOptions() {
    const roleId = parseInt(document.getElementById("regRoleId").value);

    fetch(`/Admin/GetRegistrationData?roleId=${roleId}`)
        .then(response => response.json())
        .then(data => {
            const posSelect = document.getElementById("regPosition");
            const deptSelect = document.getElementById("regDeptId");

            posSelect.innerHTML = '';
            deptSelect.innerHTML = '';

            if (roleId === 2) {
                data.positions.forEach(pos => {
                    posSelect.innerHTML += `<option value="${pos}">${pos}</option>`;
                });
                if (data.positions.length > 0) {
                    posSelect.value = data.positions[0]; 
                }
                data.departments.forEach(dept => {
                    deptSelect.innerHTML += `<option value="${dept.id}">${dept.name}</option>`;
                });
                if (data.departments.length > 0) {
                    deptSelect.value = data.departments[0].id; 
                }
                posSelect.style.pointerEvents = "none";
                posSelect.style.backgroundColor = "#e9ecef";

                deptSelect.style.pointerEvents = "none";
                deptSelect.style.backgroundColor = "#e9ecef";

            } else {
                posSelect.innerHTML = '<option value="" disabled selected>Select Position</option>';
                data.positions.forEach(pos => {
                    posSelect.innerHTML += `<option value="${pos}">${pos}</option>`;
                });

                deptSelect.innerHTML = '<option value="" disabled selected>Select Department</option>';
                data.departments.forEach(dept => {
                    deptSelect.innerHTML += `<option value="${dept.id}">${dept.name}</option>`;
                });

                posSelect.style.pointerEvents = "auto";
                posSelect.style.backgroundColor = "#ffffff";

                deptSelect.style.pointerEvents = "auto";
                deptSelect.style.backgroundColor = "#ffffff";
            }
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

document.addEventListener("DOMContentLoaded", function () {
    const updateButtons = document.querySelectorAll(".js-update-field-btn");

    updateButtons.forEach(button => {
        const newButton = button.cloneNode(true);
        button.parentNode.replaceChild(newButton, button);
        newButton.addEventListener("click", function () {
            const buttonElement = this;
            const userId = this.dataset.userid;
            const fieldType = this.dataset.fieldtype;
            const actionType = this.dataset.action;

            const url = actionType === 'Approve' ? '/Admin/ApproveProfileUpdate' : '/Admin/RejectFieldUpdate';

            fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                },
                body: `userId=${encodeURIComponent(userId)}&fieldType=${encodeURIComponent(fieldType)}`
            })
                .then(response => {
                    if (response.ok) {
                        alert(fieldType + ' ' + (actionType === 'Approve' ? 'Approved' : 'Rejected') + ' successfully!');

                        const parentContainer = buttonElement.closest('.d-flex');
                        if (parentContainer) {
                            const allButtonsInRow = parentContainer.querySelectorAll('button');
                            allButtonsInRow.forEach(btn => {
                                btn.disabled = true;
                                btn.classList.add('opacity-50', 'cursor-not-allowed');
                            });
                        }
                    } else {
                        alert('Something went wrong!');
                    }
                })
                .catch(error => {
                    console.error('Error:', error);
                });
        });
    });
});