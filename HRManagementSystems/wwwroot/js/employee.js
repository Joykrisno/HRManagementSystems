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


 
