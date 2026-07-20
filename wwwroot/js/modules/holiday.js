//---------------------------Start Holiday Setup-----------------------------//
document.addEventListener("DOMContentLoaded", function () {
    const holidayTypeSelect = document.getElementById('Holiday_Type');
    const startDateInput = document.getElementById('Start_Date');
    const endDateInput = document.getElementById('End_Date');

    if (!holidayTypeSelect || !startDateInput || !endDateInput) return;
    startDateInput.addEventListener('change', function () {
        if (!startDateInput.value) return;

        let startDate = new Date(startDateInput.value);

        startDate.setDate(startDate.getDate() + 1);

        let minEndDate = startDate.toISOString().split('T')[0];
        endDateInput.min = minEndDate;

        if (endDateInput.value && endDateInput.value < minEndDate) {
            endDateInput.value = minEndDate;
        }
    });

    /**
     * Synchronizes the start and end dates for single-day holidays.
     * Disables the end date input when "SingleDay" is selected.
     * @function handleDateLogic
     * @returns {void}
     */
    function handleDateLogic() {
        if (holidayTypeSelect.value === "SingleDay") {
            if (startDateInput.value) {
                endDateInput.value = startDateInput.value;
            }
            endDateInput.readOnly = true;
            endDateInput.style.backgroundColor = "#e9ecef";
        } else {
            endDateInput.readOnly = false;
            endDateInput.style.backgroundColor = "";
        }
    }
    holidayTypeSelect.addEventListener("change", handleDateLogic);
    startDateInput.addEventListener("change", handleDateLogic);
    handleDateLogic();
});
//---------------------------End Holiday Setup-----------------------------//

/**
 * Resets all input fields within the holiday configuration popup form to their default initialization states.
 */
function resetPopupForm() {
    setTimeout(function () {
        const idInput = document.getElementById('Holiday_Id');
        if (idInput) idInput.value = 0;

        document.getElementById('Holiday_Name').value = '';
        document.getElementById('Holiday_Type').value = 'SingleDay';

        const today = new Date().toISOString().split('T')[0];
        document.getElementById('Start_Date').value = today;
        document.getElementById('End_Date').value = today;

        document.getElementById('recurringYear').checked = false;

        if (typeof handleDateLogic === 'function') {
            handleDateLogic();
        }
    }, 100);
}
