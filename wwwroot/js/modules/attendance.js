//-------Start Attendance Check-In / Out------------
/**
 * Toggles the visibility of attachment and location fields based on office or remote selection.
 */
function toggleLocation() {

    const alreadyCheckedIn = document.getElementById("checkInBtn")?.disabled;

    if (alreadyCheckedIn) {
        return;
    }

    const workLocationRadio = document.querySelector('input[name="workLocation"]:checked');
    if (!workLocationRadio) return;

    const selected = workLocationRadio.value;
    const checkInMode = document.getElementById("checkInMode");
    const attachment = document.getElementById("attachmentSection");
    const location = document.getElementById("locationSection");
    const preview = document.getElementById("previewImage");
    const fileName = document.getElementById("fileNameSpan");
    const fileInput = document.getElementById("fileInput");

    if (selected === "office") {
        if (checkInMode) checkInMode.value = "Standard";
        if (attachment) attachment.classList.add("d-none");
        if (location) location.classList.add("d-none");

        if (preview) {
            preview.src = "";
            preview.classList.add("d-none");
        }

        if (fileName) {
            fileName.textContent = "No image chosen";
        }

        if (fileInput) {
            fileInput.value = "";
        }
    } else {
        if (checkInMode) checkInMode.value = "Remote";
        if (attachment) attachment.classList.remove("d-none");
        if (location) location.classList.remove("d-none");
    }
}

/**
 * Validates check-in inputs and submits the multipart FormData to the server.
 */
function validateCheckIn() {
    const workLocationRadio = document.querySelector('input[name="workLocation"]:checked');
    if (!workLocationRadio) return;
    const selected = workLocationRadio.value;

    const attachmentError = document.getElementById("attachment-error");
    const fileTypeError = document.getElementById("filetype-error");
    const locationError = document.getElementById("location-error");
    const locationLengthError = document.getElementById("location-length-error");

    if (attachmentError) attachmentError.classList.add("d-none");
    if (fileTypeError) fileTypeError.classList.add("d-none");
    if (locationError) locationError.classList.add("d-none");
    if (locationLengthError) locationLengthError.classList.add("d-none");

    const locationDetails = document.getElementById("locationDetails");
    const locationText = locationDetails ? locationDetails.value.trim() : "";

    if (locationText.length > 50) {
        if (locationLengthError) locationLengthError.classList.remove("d-none");
        if (locationDetails) locationDetails.classList.add("is-invalid");
        return;
    } else {
        if (locationDetails) locationDetails.classList.remove("is-invalid");
    }

    if (selected !== "office") {
        const file = document.getElementById("fileInput");
        
        if (locationText === "") {
            if (locationError) locationError.classList.remove("d-none");
            return;
        }

        if (!file || file.files.length === 0) {
            if (attachmentError) attachmentError.classList.remove("d-none");
            return;
        }

        const fileName = file.files[0].name.toLowerCase();
        const valid = fileName.endsWith(".jpg") || fileName.endsWith(".jpeg") || fileName.endsWith(".png");

        if (!valid) {
            if (fileTypeError) fileTypeError.classList.remove("d-none");
            return;
        }
    }

    const formData = new FormData();
    formData.append("WorkLocation", selected);

    const checkInModeObj = document.getElementById("checkInMode");
    formData.append("CheckInMode", checkInModeObj ? checkInModeObj.value : "Standard");
    formData.append("LocationDetails", locationText);

    // const locationDetailsObj = document.getElementById("locationDetails");
    // formData.append("LocationDetails", locationDetailsObj ? locationDetailsObj.value.trim() : "");

    const fileObj = document.getElementById("fileInput");
    if (fileObj && fileObj.files.length > 0) {
        formData.append("Attachment", fileObj.files[0]);
    }

    fetch('/Attendance/DailyCheckIn', {
        method: 'POST',
        body: formData
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                alert(data.message);

                const checkInBtn = document.getElementById("checkInBtn");
                const checkOutBtn = document.getElementById("checkOutBtn");

                if (checkInBtn && checkOutBtn) {
                    checkInBtn.disabled = true;
                    checkInBtn.classList.add("opacity-50");
                    checkOutBtn.disabled = false;
                    checkOutBtn.classList.remove("opacity-50");
                    checkOutBtn.style.cursor = "pointer";
                }
                window.location.href = '/Attendance/AttendanceHistory';
            } else {
                alert(data.message);
            }
        })
        .catch(error => {
            alert("Unexpected error when connecting with server!");
        });
}

/**
 * Processes the daily check-out request after user confirmation.
 */
function validateCheckOut() {

    const checkOutBtn = document.getElementById("checkOutBtn");
    checkOutBtn.disabled = true;

    if (!confirm("Are you sure you want to check out for today?")) {
        checkOutBtn.disabled = false;
        return;
    }

    fetch('/Attendance/DailyCheckOut', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        }
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                alert(data.message);
                checkOutBtn.disabled = true;
                window.location.href = '/Attendance/AttendanceHistory';
            } else {
                alert(data.message);
                checkOutBtn.disabled = false;
            }
        })
        .catch(error => {
            alert("Unexpected error during check-out connection!");
            checkOutBtn.disabled = false;
        });
}

/**
 * Initializes the page events and setups layout triggers.
 */
document.addEventListener("DOMContentLoaded", function () {
    const checkInBtn = document.getElementById("checkInBtn");

    if (checkInBtn && !checkInBtn.disabled) {
        toggleLocation();
    }

    const checkForm = document.getElementById("checkForm");
    if (checkForm) {
        checkForm.addEventListener("submit", function (e) {
            e.preventDefault();
            validateCheckIn();
        });
    }

    const fileInput = document.getElementById("fileInput");

    if (fileInput) {
        fileInput.addEventListener("change", function () {

            const file = this.files[0];
            const preview = document.getElementById("previewImage");
            const fileName = document.getElementById("fileNameSpan");

            if (file) {
                const imageUrl = URL.createObjectURL(file);

                preview.src = imageUrl;
                preview.classList.remove("d-none");
                fileName.textContent = file.name;

                preview.onload = function () {
                    URL.revokeObjectURL(imageUrl);
                };
            } else {
                fileName.textContent = "No image chosen";
                preview.src = "";
                preview.classList.add("d-none");
            }
        });
    }

    const modal = document.getElementById('attendanceModal');

    if (modal) {
        modal.addEventListener('show.bs.modal', function (event) {

            const button = event.relatedTarget;

            document.getElementById('modalWorkLocation').innerText = button.getAttribute('data-worklocation') || "-";
            document.getElementById('modalCheckInMode').innerText = button.getAttribute('data-checkinmode') || "-";
            document.getElementById('modalLocationDetail').innerText = button.getAttribute('data-location') || "-";

            const attachment = button.getAttribute('data-attachment');
            const image = document.getElementById('modalImage');
            const area = document.getElementById('attachmentArea');

            if (attachment && attachment !== "") {
                image.src = attachment;
                area.style.display = "block";
            }
            else {
                image.src = "";
                area.style.display = "none";
            }

        });
    }
});
//---------End Attendance Check-In / Out------------


//-------Start Attendance History Filters-----------

let attendanceCurrentPage = 1;
const recordsPerPage = 10;

/**
 * Initializes pagination and adjusts dropdown state on page load.
 */
document.addEventListener("DOMContentLoaded", function () {
    initPaginationSystem();

    const monthSelect = document.getElementById("monthSelect");
    const infoText = document.getElementById("infoText");
    const yearDisplay = document.getElementById("yearDisplay");

    if (monthSelect && infoText) {
        const razorSelectedMonth = monthSelect.getAttribute("data-selected");
        const urlParams = new URLSearchParams(window.location.search);
        const monthParam = urlParams.get('month');

        const currentDate = new Date();
        const currentYear = yearDisplay ? yearDisplay.innerText.trim() : currentDate.getFullYear();

        if (monthParam) {
            monthSelect.value = monthParam;
        } else if (razorSelectedMonth) {
            monthSelect.value = razorSelectedMonth;
        } else {
            monthSelect.value = currentDate.getMonth() + 1;
        }

        const currentOption = monthSelect.querySelector(`option[value="${monthSelect.value}"]`);
        if (currentOption) {
            const selectedMonthText = currentOption.text;
            infoText.innerText = `${selectedMonthText} ${currentYear}`;
        }
    }
});

/**
 * Computes table metrics and dynamically constructs pagination buttons in the HTML DOM.
 */
function initPaginationSystem() {
    const tableBody = document.querySelector(".custom-table-tbody");
    if (!tableBody) return;

    const rows = tableBody.querySelectorAll("tr");
    const hasNoDataRow = tableBody.querySelector('td[colspan]');
    const totalRecords = hasNoDataRow ? 0 : rows.length;

    const totalPages = Math.ceil(totalRecords / recordsPerPage) || 1;

    const prevItem = document.getElementById('btnPrevItem');
    if (prevItem) {
        prevItem.innerHTML = '';
        const prevBtn = document.createElement('button');
        prevBtn.type = "button";
        prevBtn.className = "btn btn-sm btn-pagination previous-btn py-2";
        prevBtn.style.width = "80px";
        prevBtn.innerText = "Previous";
        prevBtn.onclick = () => handlePreviousAndNext('prev', totalPages);
        prevItem.appendChild(prevBtn);
    }

    const container = document.getElementById('dynamicPageButtons');
    if (container) {
        container.innerHTML = '';
        for (let i = 1; i <= totalPages; i++) {
            const btn = document.createElement('button');
            btn.type = "button";

            if (totalRecords === 0) {
                
                btn.className = "btn btn-sm btn-pagination px-2 py-1 fw-medium btn-primary-active";
                btn.disabled = true;
            } else {
                btn.className = `btn btn-sm btn-pagination px-2 py-1 fw-medium ${i === attendanceCurrentPage ? 'btn-primary-active' : 'inactive'}`;
            }
            btn.innerText = i;

            btn.onclick = () => {
                if (attendanceCurrentPage === i || totalRecords === 0) return;
                attendanceCurrentPage = i;
                renderTableRowsOnly();
            };

            const li = document.createElement('li');
            li.className = `page-item ${i === attendanceCurrentPage ? 'active' : ''}`;
            li.appendChild(btn);
            container.appendChild(li);
        }
    }

    const nextItem = document.getElementById('btnNextItem');
    if (nextItem) {
        nextItem.innerHTML = '';
        const nextBtn = document.createElement('button');
        nextBtn.type = "button";
        nextBtn.className = "btn btn-sm btn-pagination next-btn py-2";
        nextBtn.innerText = "Next";
        nextBtn.onclick = () => handlePreviousAndNext('next', totalPages);
        nextItem.appendChild(nextBtn);
    }

    renderTableRowsOnly();
}

/**
 * Toggles visibility of table rows based on active page index and updates metrics display.
 */
function renderTableRowsOnly() {
    const tableBody = document.querySelector(".custom-table-tbody");
    if (!tableBody) return;

    const rows = tableBody.querySelectorAll("tr");
    if (rows.length === 0) return;

    const hasNoDataRow = tableBody.querySelector('td[colspan]');
    const totalRecords = hasNoDataRow ? 0 : rows.length;
    const totalPages = Math.ceil(totalRecords / recordsPerPage) || 1;

    if (totalRecords > 0) {
        rows.forEach((row, index) => {
            const pageIndex = Math.floor(index / recordsPerPage) + 1;
            if (pageIndex === attendanceCurrentPage) {
                row.style.setProperty('display', 'table-row', 'important');
            } else {
                row.style.setProperty('display', 'none', 'important');
            }
        });
    } else {
        rows.forEach((row) => {
            row.style.setProperty('display', 'table-row', 'important');
        });
    }

    updateTableFooterLabels(totalRecords, totalPages);

    const container = document.getElementById('dynamicPageButtons');
    if (container && totalRecords > 0) {
        const listItems = container.querySelectorAll('li');
        listItems.forEach((li, index) => {
            const pageNum = index + 1;
            const btn = li.querySelector('button');
            if (btn) {
                if (pageNum === attendanceCurrentPage) {
                    li.classList.add('active');
                    btn.className = "btn btn-sm btn-pagination px-2 py-1 fw-medium btn-primary-active";
                } else {
                    li.classList.remove('active');
                    btn.className = "btn btn-sm btn-pagination px-2 py-1 fw-medium inactive";
                }
            }
        });
    }

    updateButtonStates(totalPages);
}

/**
 * Looks up HTML elements by their IDs and accurately updates the metric counters 
 * inside the "Showing X to Y of Z records" footer label layout blocks.
 */
function updateTableFooterLabels(totalRecords, totalPages) {
    const lblStartRecord = document.getElementById('lblCurrentPage');
    const lblEndRecord = document.getElementById('lblTotalPages');
    const lblTotalRecords = document.getElementById('lblTotalRecords');

    if (totalRecords === 0) {
        if (lblStartRecord) lblStartRecord.innerText = "0";
        if (lblEndRecord) lblEndRecord.innerText = "0";
        if (lblTotalRecords) lblTotalRecords.innerText = "0";
    } else {
        const startRecord = ((attendanceCurrentPage - 1) * recordsPerPage) + 1;
        let endRecord = attendanceCurrentPage * recordsPerPage;

        if (endRecord > totalRecords) {
            endRecord = totalRecords;
        }

        if (lblStartRecord) lblStartRecord.innerText = startRecord;
        if (lblEndRecord) lblEndRecord.innerText = endRecord;
        if (lblTotalRecords) lblTotalRecords.innerText = totalRecords;
    }
}

/**
 * Handles page index increments and decrements for the Previous and Next action control events.
 * @param {string} direction - The explicit movement target keyword specification ('prev' or 'next').
 * @param {number} totalPages - The total maximum computed page layout sheets available.
 */
function handlePreviousAndNext(direction, totalPages) {
    if (direction === 'prev') {
        if (attendanceCurrentPage > 1) {
            attendanceCurrentPage--;
        }
    } else if (direction === 'next') {
        if (attendanceCurrentPage < totalPages) {
            attendanceCurrentPage++;
        }
    }
    renderTableRowsOnly();
}

/**
 * Enforces conditional state locks to disable or enable the Previous and Next buttons 
 * based on the active tracking page constraints.
 * @param {number} totalPages - The total maximum computed page layout sheets available.
 */
function updateButtonStates(totalPages) {
    const prevItem = document.getElementById('btnPrevItem');
    const nextItem = document.getElementById('btnNextItem');
    const prevBtn = prevItem?.querySelector('button');
    const nextBtn = nextItem?.querySelector('button');

    const isPrevDisabled = attendanceCurrentPage <= 1 || totalPages <= 1;
    const isNextDisabled = attendanceCurrentPage >= totalPages || totalPages <= 1;

    if (prevItem && prevBtn) {
        if (isPrevDisabled) {
            prevItem.classList.add("disabled");
            prevBtn.disabled = true;
        } else {
            prevItem.classList.remove("disabled");
            prevBtn.disabled = false;
        }
    }

    if (nextItem && nextBtn) {
        if (isNextDisabled) {
            nextItem.classList.add("disabled");
            nextBtn.disabled = true;
        } else {
            nextItem.classList.remove("disabled");
            nextBtn.disabled = false;
        }
    }
}

/**
 * Captures the selected month attribute field from the UI element and shifts the window location context 
 * by appending parameter criteria queries to reload target metrics.
 */
function filterAttendance() {
    const monthSelect = document.getElementById("monthSelect");
    if (monthSelect) {
        window.location.href = `/Attendance/AttendanceHistory?month=${monthSelect.value}`;
    }
}

/**
 * Resets active filtering parameters by scrubbing appended URL parameters and returning execution 
 * session routes back to the default historical attendance landing framework path.
 */
function resetFilter() {
    window.location.href = '/Attendance/AttendanceHistory';
}
//--------End Attendance History Filters------------


//--------Start Attendance Record Filters------------

/**
 * Compiles all currently selected filter criteria parameters into a structured query sequence format.
 * @returns {string} - An encoded URL query string segment matching chosen parameters.
 */
function getFilterQueryString() {
    const month = document.getElementById("monthSelect")?.value || "";
    const year = document.getElementById("yearDisplay")?.textContent.trim() || "";
    const dept = document.getElementById("deptSelect")?.value || "";
    const employee = document.getElementById("employeeSelect")?.value || "";

    let queryString = `month=${month}&year=${year}`;

    if (dept && dept !== "Select Department") {
        queryString += `&dept=${encodeURIComponent(dept)}`;
    }
    if (employee && employee !== "Select Employee") {
        queryString += `&employee=${encodeURIComponent(employee)}`;
    }
    return queryString;
}

/**
 * Handles target window execution shifts to navigate across pagination indexes.
 * @param {number} newPage - The specific target pagination destination index layer to execute.
 */
function changePage(newPage) {
    
    const totalPagesInput = document.getElementById("totalPages");
    const totalPages = totalPagesInput ? parseInt(totalPagesInput.value) : 1;

    if (newPage < 1) newPage = 1;
    if (newPage > totalPages) newPage = totalPages;

    window.location.href = `/Attendance/AttendanceRecord?${getFilterQueryString()}&page=${newPage}`;
}

/**
 * Triggers a fresh database filter pass and reloads structural results by returning layouts back to page index 1.
 */
function filterRecords() {
    window.location.href = `/Attendance/AttendanceRecord?${getFilterQueryString()}&page=1`;
}

/**
 * Flushes active parameter constraints and forces tracking route execution back to default directory baselines.
 */
function resetRecordsFilter() {
    window.location.href = '/Attendance/AttendanceRecord';
}

/**
 * Listens for individual DOM load states to safely register click event triggers on Excel download components.
 */
document.addEventListener("DOMContentLoaded", function () {
    const exportBtn = document.getElementById("exportExcelBtn");
    const deptSelect = document.getElementById("deptSelect");

    if (deptSelect) {
        deptSelect.addEventListener("change", function () {
            const employeeSelect = document.getElementById("employeeSelect");
            if (employeeSelect) {
                employeeSelect.value = "Select Employee";
            }
            filterRecords();
        });
    }

    const tableBody = document.querySelector("table tbody");
    const hasNoRecords = tableBody && tableBody.textContent.includes("No attendance records found.");

    if (exportBtn) {
        if (hasNoRecords) {
            exportBtn.setAttribute("disabled", "disabled");
            exportBtn.style.opacity = "0.35";
            exportBtn.style.backgroundColor = "#f3f4f6";
            exportBtn.style.color = "#9ca3af";
            exportBtn.style.borderColor = "#e5e7eb";
            exportBtn.style.cursor = "not-allowed";
            exportBtn.style.pointerEvents = "none";

            const icon = exportBtn.querySelector("i");
            if (icon) {
                icon.style.color = "#9ca3af";
            }
        }

        exportBtn.addEventListener("click", function (event) {
            if (hasNoRecords || exportBtn.hasAttribute("disabled")) {
                event.preventDefault();
                return false;
            }
            window.location.href = `/Attendance/ExportToExcel?${getFilterQueryString()}`;
        });
    }
});
//--------End Attendance Record Filters------------
