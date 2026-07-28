//-----------------------Start Department Setup----------------------------//

/**
 * Global initialization for Department Modals.
 * Sets up Bootstrap modal instances when the DOM is fully loaded.
 */
document.addEventListener('DOMContentLoaded', function () {
    const createModalEl = document.getElementById('createModal');
    if (createModalEl)
    {
        window.createModal = new bootstrap.Modal(createModalEl);
        createModalEl.addEventListener('hidden.bs.modal', function () {
            document.getElementById('input-dept-name').value = '';
        });
    }
});

/**
 * Opens the 'Create Department' modal.
 */
async function openDepartmentModal() {
    if (window.createModal)
    {
        try
        {
            const response = await fetch('/DeptSetup/GetNextId');
            const result = await response.json();

            document.getElementById('input-dept-id').value = result.nextId;
        } catch (error)
        {

        }

        document.getElementById('input-dept-name').value = '';
        window.createModal.show();
    }
}

/**
 * Hides the 'Create Department' modal.
 */
function closeDepartmentModal() {
    if (window.createModal)
    {
        window.createModal.hide();
    }
}
/**
 * Saves department data to the server and handles responses.
 * Performs input validation, submits data as JSON, and alerts 
 * the user of success or error status.
 * @async
 * @param {Event} event - The form submission event.
 * @param {string} redirectUrl - URL to redirect upon success.
 */
async function saveDepartmentData(event, redirectUrl) {
    event.preventDefault();
    const deptNameInput = document.getElementById('input-dept-name');
    const deptName = deptNameInput.value.trim();

    if (!deptName)
    {
        alert("Please enter a department name.");
        deptNameInput.focus();
        return;
    }
    if (deptName.length > 50)
    {
        alert("Department name cannot exceed 50 characters.");
        return;
    }
    try
    {
        const response = await fetch('/DeptSetup/CreateDepartment',
            {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ DepartmentName: deptName })
            });

        const result = await response.json();
        if (result.success)
        {
            alert("Data saved successfully.");
            window.location.href = redirectUrl;
        }
        else if (result.message === "AlreadyExists")
        {
            alert("Department Name already exists.");
        }
        else
        {
            alert("Error saving data: " + (result.message || "Unknown error"));
        }
    } catch (error)
    {
        alert("An unexpected error occurred. Please try again later.");
    }
}
/**
 * Opens the edit modal and populates it with department data.
 * @param {number|string} id - The department ID.
 * @param {string} name - The department name.
 */
function openEditModal(id, name) {
    currentOriginalName = name;
    document.getElementById('edit-dept-id').value = id;
    let formattedId = "DEPT-" + id.toString().padStart(3, '0');
    document.getElementById('edit-dept-id-display').value = formattedId;
    document.getElementById('edit-dept-name').value = name;
    var myModal = new bootstrap.Modal(document.getElementById('editModal'));
    myModal.show();
}
/**
 * Sends the updated department name to the server.
 * Validates that the name has been modified, submits the change 
 * as JSON, and reloads the page upon success or alerts the error message.
 * @async
 * @returns {Promise<void>}
 */
async function updateDepartment() {
    const deptId = document.getElementById('edit-dept-id').value;
    const deptName = document.getElementById('edit-dept-name').value.trim();

    if (!deptName)
    {
        alert("Department name cannot be empty.");
        return;
    }
    if (deptName.length > 50)
    {
        alert("Department name cannot exceed 50 characters.");
        return;
    }
    if (deptName.toLowerCase() === currentOriginalName.toLowerCase())
    {
        alert("Please change the department name to update.");
        return;
    }

    const response = await fetch('/DeptSetup/Edit', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ DepartmentId: deptId, DepartmentName: deptName })
    });

    const result = await response.json();
    if (result.success)
    {
        alert(result.message);
        window.location.reload();
    } else
    {
        alert(result.message);
    }
}
/**
 * Prompts the user for confirmation and attempts to delete a department.
 * * Sends a POST request to the server and handles the response. 
 * If the deletion is successful, the page reloads; otherwise, it displays an error message.
 * * @async
 * @param {number|string} id - The unique identifier of the department to be deleted.
 * @returns {Promise<void>} A promise that completes when the deletion process is handled.
 */
async function confirmDelete(id) {
    if (confirm("Are you sure you want to delete this department?"))
    {
        try
        {
            const response = await fetch('/DeptSetup/Delete/' + id, {
                method: 'POST'
            });
            const result = await response.json();

            if (result.success)
            {
                alert(result.message);
                window.location.reload();
            } else
            {
                alert(result.message);
            }
        } catch (error)
        {
            alert("An error occurred while deleting.");
        }
    }
}
//-------------------------End Department Setup-------------------------------//