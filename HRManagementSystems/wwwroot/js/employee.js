$(document).ready(function () {

    // ============================
    // DATATABLE
    // ============================

    var table = $('#employeeTable').DataTable({
        paging: true,
        pageLength: 5,
        searching: true,
        ordering: true,
        lengthChange: false,
        info: true
    });

    // ============================
    // AUTO EMPLOYEE CODE
    // ============================

    function generateEmpCode() {

        let lastCode = 0;

        table.rows().every(function () {

            let code = parseInt($(this.node()).find('td:first').text());

            if (!isNaN(code) && code > lastCode) {
                lastCode = code;
            }

        });

        $("#EmployeeCode").val(lastCode + 1);

    }

    generateEmpCode();


    // ============================
    // IMAGE PREVIEW
    // ============================

    $("#ImagePath").change(function () {

        var file = this.files[0];

        if (file) {

            var reader = new FileReader();

            reader.onload = function (e) {

                $("#imgPreview").attr("src", e.target.result);

                $("#imagePreviewContainer").show();

            };

            reader.readAsDataURL(file);

        }

    });


    // ============================
    // CV PREVIEW
    // ============================

    $("#CvPath").change(function () {

        var file = this.files[0];

        if (file) {

            $("#cvFileName").text(file.name);

            $("#cvPreviewContainer").show();

        }

    });


    // ============================
    // SPOUSE FIELD SHOW
    // ============================

    $("#IsMarried").change(function () {

        if ($(this).is(":checked")) {

            $("#spouseField").show();

        }
        else {

            $("#spouseField").hide();

            $("#SpouseName").val("");

        }

    });


});


// ===================================
// WIZARD STEP CONTROL
// ===================================

let currentStep = 1;
const totalSteps = 5;

window.changeStep = function (direction) {

    if (direction > 0 && !validateStep(currentStep)) {
        return;
    }

    $(".step-" + currentStep).hide();

    currentStep += direction;

    $(".step-" + currentStep).show();

    $(".step-item").removeClass("active");

    $('.step-item[data-step="' + currentStep + '"]').addClass("active");

    let progress = (currentStep / totalSteps) * 100;

    $(".progress-bar-custom").css("width", progress + "%");

    $("#prevBtn").prop("disabled", currentStep === 1);

    if (currentStep === totalSteps) {

        $("#nextBtn").hide();

        $("#submitBtn").show();

        updateReview();

    }
    else {

        $("#nextBtn").show();

        $("#submitBtn").hide();

    }

};


// ===================================
// STEP VALIDATION
// ===================================

function validateStep(step) {

    if (step === 1) {

        if ($("#FullName").val().trim() === "") {

            toastr.warning("Full Name Required");

            return false;

        }

    }

    return true;

}


// ===================================
// REVIEW SECTION UPDATE
// ===================================

function updateReview() {

    $("#reviewEmpCode").text($("#EmployeeCode").val());

    $("#reviewFullName").text($("#FullName").val());

    $("#reviewEmail").text($("#Email").val());

}


// ===================================
// REMOVE IMAGE
// ===================================

window.removeImage = function () {

    $("#ImagePath").val("");

    $("#imagePreviewContainer").hide();

}


// ===================================
// REMOVE CV
// ===================================

window.removeCV = function () {

    $("#CvPath").val("");

    $("#cvPreviewContainer").hide();

}


// ===================================
// SUBMIT FORM (AJAX)
// ===================================

window.submitForm = function () {

    var form = document.getElementById("employeeForm");

    // Automatically get all form fields
    var formData = new FormData(form);

    // File Inputs
    var img = $("#ImagePath")[0].files[0];
    var cv = $("#CvPath")[0].files[0];

    if (img) {
        formData.set("ImageFile", img);
    }

    if (cv) {
        formData.set("CVFile", cv);
    }

    $.ajax({

        url: "/Employee/Create",

        type: "POST",

        data: formData,

        processData: false,

        contentType: false,

        success: function (res) {

            if (res.success) {

                toastr.success(res.message);

                setTimeout(function () {

                    location.reload();

                }, 800);

            } else {

                toastr.error(res.message);

            }

        },

        error: function () {

            toastr.error("Something went wrong");

        }

    });

};


// ===================================
// EDIT EMPLOYEE
// ===================================

function editEmployee(code) {

    $.get('/Employee/Get', { code: code }, function (res) {

        if (res.success) {

            let e = res.data;

            $("#EmployeeCode").val(e.EmployeeCode);
            $("#FullName").val(e.FullName);
            $("#Email").val(e.Email);
            $("#Phone").val(e.Phone);
            $("#Department").val(e.Department);
            $("#Designation").val(e.Designation);

            $("#btnSave").text("Update");

        }

    });

}


// ===================================
// DELETE EMPLOYEE
// ===================================

function deleteEmployee(code) {

    if (!confirm("Are you sure?")) return;

    $.ajax({

        url: "/Employee/Delete",

        type: "POST",

        contentType: "application/json",

        data: JSON.stringify(code),

        success: function (res) {

            if (res.success) {

                toastr.success(res.message);

                setTimeout(function () {

                    location.reload();

                }, 800);

            }
            else {

                toastr.error(res.message);

            }

        }

    });

}

$("#SameAsPresent").change(function () {
    if ($(this).is(":checked")) {
        $("#PermanentAddress").val($("#PresentAddress").val());
    }
});