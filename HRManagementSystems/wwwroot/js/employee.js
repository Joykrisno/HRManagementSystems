$(document).ready(function () {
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
});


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


$(document).ready(function () {
    // Auto generate Employee Code
    function generateEmpCode() {
        let lastCode = 0;
        // Optional: fetch last EmployeeCode from table
        $('#employeeTable tbody tr').each(function () {
            let code = parseInt($(this).find('td:first').text());
            if (!isNaN(code) && code > lastCode) lastCode = code;
        });
        $('#EmployeeCode').val(lastCode + 1);
    }

    generateEmpCode();

    // Reset form also updates EmpCode
    $('#employeeForm')[0].reset();
    generateEmpCode();
});

//$("#btnSave").click(function (e) {
//    e.preventDefault();
//    var formData = {};
//    $("#employeeForm").serializeArray().forEach(function (item) {
//        formData[item.name] = item.name === "IsActive" ? $("#IsActive").is(":checked") : item.value;
//    });
//    $.ajax({
//        url: '/Employee/Create',
//        type: 'POST',
//        contentType: 'application/json',
//        data: JSON.stringify(formData),
//        success: function (res) {
//            if (res.success) {
//                toastr.success(res.message, "Success");
//                $("#employeeForm")[0].reset();
//                setTimeout(function () {
//                    location.reload();
//                }, 3000);
//            } else {
//                toastr.error(res.message, "Error");
//            }
//        },
//        error: function () {
//            toastr.error("Something went wrong", "Error");
//        }
//    });
//});


 
