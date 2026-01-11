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

    // Manual FormData তৈরি করুন
    var formData = new FormData();

    // Basic Information
    formData.append("EmployeeCode", $("#EmployeeCode").val());
    formData.append("FullName", $("#FullName").val());
    formData.append("Email", $("#Email").val());
    formData.append("Phone", $("#Phone").val());
    formData.append("Department", $("#Department").val());
    formData.append("Designation", $("#Designation").val());
    formData.append("JoinDate", $("#JoinDate").val());
    formData.append("IsActive", $("#IsActive").val() === "1" || $("#IsActive").val() === "true");

    // Personal Information
    formData.append("Gender", $("#Gender").val());
    formData.append("IsMarried", $("#IsMarried").is(":checked"));
    formData.append("SpouseName", $("#SpouseName").val());
    formData.append("Salary", $("#Salary").val());

    // Family Information
    formData.append("FatherName", $("#FatherName").val());
    formData.append("MotherName", $("#MotherName").val());

    // Address
    formData.append("PresentAddress", $("#PresentAddress").val());
    formData.append("PermanentAddress", $("#PermanentAddress").val());

    // Files - IMPORTANT: Controller এর parameter name অনুযায়ী
    var imageFile = $("#ImagePath")[0].files[0];
    var cvFile = $("#CvPath")[0].files[0];

    if (imageFile) {
        formData.append("ImageFile", imageFile);
    }

    if (cvFile) {
        formData.append("CVFile", cvFile);
    }

    // ===========================
    // Debugging: Log formData contents
    // ===========================
    console.log("FormData Contents:");
    for (var pair of formData.entries()) {
        console.log(pair[0] + ': ', pair[1]);
    }

    // ===========================
    // Validate required fields
    // ===========================
    var fullName = $("#FullName").val().trim();
    if (fullName === "") {
        toastr.warning("Full Name is required", "Validation");
        return;
    }

    // ===========================
    // AJAX POST
    // ===========================
    $.ajax({
        url: '/Employee/Create',
        type: 'POST',
        data: formData,
        processData: false,
        contentType: false,
        success: function (res) {
            if (res.success) {
                toastr.success(res.message, "Success");

                // Reset form
                $("#employeeForm")[0].reset();
                $("#imgPreview").hide();
                $("#cvLink").hide();
                $("#btnSave").text("Save");

                // Reload page
                setTimeout(function () {
                    location.reload();
                }, 1000);
            } else {
                toastr.error(res.message, "Error");
            }
        },
        error: function (xhr, status, error) {
            console.error("AJAX Error:", error);
            console.error("Status:", status);
            console.error("Response:", xhr.responseText);
            toastr.error("Something went wrong: " + error, "Error");
        }
    });
});

// ===========================
// Image preview
// ===========================
$("#ImagePath").change(function (e) {
    if (this.files && this.files[0]) {
        var reader = new FileReader();
        reader.onload = function (e) {
            $("#imgPreview").attr("src", e.target.result).show();
        }
        reader.readAsDataURL(this.files[0]);
    }
});

// CV preview
$("#CvPath").change(function () {
    var file = this.files[0];
    if (file) {
        $("#cvLink")
            .attr("href", URL.createObjectURL(file))
            .text(file.name)
            .show();
    } else {
        $("#cvLink").hide();
    }
});

// ===========================
// Optional: Image preview
// ===========================
$("#ImagePath").change(function (e) {
    var reader = new FileReader();
    reader.onload = function (e) {
        $("#imgPreview").attr("src", e.target.result).show();
    }
    reader.readAsDataURL(this.files[0]);
});

// Optional: CV preview link
$("#CvPath").change(function () {
    var file = this.files[0];
    if (file) {
        $("#cvLink").attr("href", URL.createObjectURL(file)).show();
    } else {
        $("#cvLink").hide();
    }
});




// Edit Employee
function editEmployee(code) {
    $.get('/Employee/Get', { code: code }, function (res) {

        if (res.success) {

            let e = res.data;

            // Basic Info
            $('#EmployeeCode').val(e.EmployeeCode);
            $('#FullName').val(e.FullName);
            $('#Email').val(e.Email);
            $('#Phone').val(e.Phone);
            $('#Department').val(e.Department);
            $('#Designation').val(e.Designation);
            $('#JoinDate').val(e.JoinDate ? e.JoinDate.split('T')[0] : '');
            $('#IsActive').prop('checked', e.IsActive);

            // Personal Info
            $('#Gender').val(e.Gender);
            $('#IsMarried').prop('checked', e.IsMarried);
            $('#SpouseName').val(e.SpouseName);
            $('#FatherName').val(e.FatherName);
            $('#MotherName').val(e.MotherName);

            // Address
            $('#PresentAddress').val(e.PresentAddress);
            $('#PermanentAddress').val(e.PermanentAddress);

            // Salary
            $('#Salary').val(e.Salary);

            // Image Preview
            if (e.ImagePath) {
                $('#imgPreview').attr('src', e.ImagePath).show();
            }

            // CV Link
            if (e.CvPath) {
                $('#cvLink')
                    .attr('href', e.CvPath)
                    .text('View CV')
                    .show();
            }

            // Button Text
            $("#btnSave").text("Update");

            // Open Accordion (Edit Mode)
            var accordion = new bootstrap.Collapse('#collapseOne', {
                toggle: true
            });

        } else {
            toastr.error(res.message || "Employee data not found");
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
