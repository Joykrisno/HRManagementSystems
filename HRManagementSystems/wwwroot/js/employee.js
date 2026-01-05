$(document).ready(function () {
    // Initialize DataTable
    $('#employeeTable').DataTable({
        paging: true,
        pageLength: 5,
        searching: true,
        ordering: true,
        lengthChange: false,
        info: true,
        language: {
            paginate: {
                previous: "<",
                next: ">"
            }
        }
    });

    // Auto-generate Employee Code
    function generateEmpCode() {
        let lastCode = 0;
        $('#employeeTable tbody tr').each(function () {
            let code = parseInt($(this).find('td:first').text());
            if (!isNaN(code) && code > lastCode) lastCode = code;
        });
        $('#EmployeeCode').val(lastCode + 1);
    }

    generateEmpCode();

    // Reset form and regenerate Employee Code
    $('#employeeForm')[0].reset();
    generateEmpCode();
});

// Save or Update Employee
$("#btnSave").click(function (e) {
    e.preventDefault();
    var formData = {};
    $("#employeeForm").serializeArray().forEach(function (item) {
        formData[item.name] = item.name === "IsActive" ? $("#IsActive").is(":checked") : item.value;
    });

    $.ajax({
        url: '/Employee/Create',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(formData),
        success: function (res) {
            if (res.success) {
                toastr.success(res.message, "Success");
                $("#employeeForm")[0].reset();
                $("#btnSave").text("Save");
                setTimeout(function () { location.reload(); }, 1000);
            } else {
                toastr.error(res.message, "Error");
            }
        },
        error: function () {
            toastr.error("Something went wrong", "Error");
        }
    });
});

// Edit Employee
function editEmployee(code) {
    $.get('/Employee/Get', { code: code }, function (res) {
        if (res.success) {
            let e = res.data;
            $('#EmployeeCode').val(e.EmployeeCode);
            $('#FullName').val(e.FullName);
            $('#Email').val(e.Email);
            $('#Phone').val(e.Phone);
            $('#Department').val(e.Department);
            $('#Designation').val(e.Designation);
            $('#JoinDate').val(e.JoinDate?.split('T')[0]);
            $('#Status').val(e.Status);
            $("#btnSave").text("Update");

            // Open accordion
            var accordion = new bootstrap.Collapse('#collapseOne', { toggle: true });
        } else {
            toastr.error(res.message);
        }
    });
}

// Delete Employee
function deleteEmployee(code) {
    if (!confirm("Are you sure to delete?")) return;

    $.ajax({
        url: '/Employee/Delete',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(code),
        success: function (res) {
            if (res.success) {
                toastr.success(res.message);
            } else {
                toastr.error(res.message);
            }
            setTimeout(() => location.reload(), 1000);
        },
        error: function () {
            toastr.error("Something went wrong");
        }
    });
}
