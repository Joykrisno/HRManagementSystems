let viewModal;

$(document).ready(function () {
    viewModal = new bootstrap.Modal(
        document.getElementById('viewModal')
    );
});


// ================= GLOBAL =================
var isEditMode = false;
var currentLeaveId = 0;

// ================= TOASTR CONFIG =================
toastr.options = {
    closeButton: true,
    progressBar: true,
    positionClass: "toast-top-right",
    timeOut: "3000"
};

// ================= HELPERS =================
function showToast(type, message) {
    toastr[type](message);
}

// ================= TOTAL DAYS =================
function calculateTotalDays() {
    const from = $('#FromDate').val();
    const to = $('#ToDate').val();

    if (!from || !to) {
        $('#TotalDays').val(0);
        return;
    }

    const fromDate = new Date(from);
    const toDate = new Date(to);

    if (fromDate > toDate) {
        $('#TotalDays').val(0);
        return;
    }

    const diff =
        Math.ceil((toDate - fromDate) / (1000 * 60 * 60 * 24)) + 1;

    $('#TotalDays').val(diff);
}

// ================= VALIDATION =================
function validateForm() {
    let errors = [];

    if (!$('#LeaveTypeId').val())
        errors.push("Please select a leave type");

    const from = $('#FromDate').val();
    const to = $('#ToDate').val();

    if (!from) errors.push("From Date is required");
    if (!to) errors.push("To Date is required");

    if (from && to) {
        const f = new Date(from);
        const t = new Date(to);

        if (f > t)
            errors.push("From Date cannot be after To Date");
    }

    const reason = $('#Reason').val().trim();
    if (!reason) errors.push("Reason is required");
    if (reason.length < 10)
        errors.push("Reason must be at least 10 characters");

    if (errors.length > 0) {
        $('#validationErrors')
            .removeClass('d-none')
            .html("<ul><li>" + errors.join("</li><li>") + "</li></ul>");
        return false;
    }

    $('#validationErrors').addClass('d-none');
    return true;
}

// ================= MODES =================
function switchToEditMode(id, data) {

    isEditMode = true;
    currentLeaveId = id;

    $('#formTitle').html('<i class="fas fa-edit me-2"></i>Edit Leave');
    $('#LeaveId').val(id);

    $('#LeaveTypeId').val(data.leaveTypeId);
    $('#FromDate').val(data.fromDate.split('T')[0]);
    $('#ToDate').val(data.toDate.split('T')[0]);
    $('#Reason').val(data.reason);

    $('#LeaveIdDisplay').val(id).show().prev('label').show();
    $('#CurrentStatus').val(data.status).show().prev('label').show();

    $('#btnSubmit').hide();
    $('#btnUpdate').show();
    $('#btnCancelEdit').show();

    calculateTotalDays();
    $('#collapseLeaveForm').collapse('show');
}

function switchToNewMode() {

    isEditMode = false;
    currentLeaveId = 0;

    $('#formTitle').html('<i class="fas fa-plus-circle me-2"></i>Apply New Leave');
    $('#leaveForm')[0].reset();
    $('#LeaveId').val(0);

    $('#LeaveIdDisplay, #CurrentStatus').hide()
        .prev('label').hide();

    $('#btnSubmit').show();
    $('#btnUpdate, #btnCancelEdit').hide();

    const today = new Date().toISOString().split('T')[0];
    $('#FromDate').val(today);
    $('#ToDate').val(today);

    calculateTotalDays();
}

// ================= CRUD =================
function editLeave(id) {
    $.get('/LeaveApply/GetLeaveDetails', { id }, res => {
        if (!res.success) {
            showToast('error', res.message);
            return;
        }
        switchToEditMode(id, res.data);
    });
}

// ---------- DELETE ----------
function deleteLeave(id) {

    Swal.fire({
        title: "Delete Leave?",
        text: "This action cannot be undone",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "Yes, delete",
        cancelButtonText: "Cancel"
    }).then(result => {

        if (!result.isConfirmed) return;

        $.post('/LeaveApply/DeleteLeave', { id }, res => {
            if (!res.success) {
                showToast('error', res.message);
                return;
            }

            showToast('success', res.message);
            $('#row-' + id).fadeOut(400, function () {
                $(this).remove();
            });
        });
    });
}

// ---------- SUBMIT ----------
$('#leaveForm').submit(function (e) {
    e.preventDefault();
    if (!validateForm()) return;

    $.post('/LeaveApply/ApplyLeave', {
        employeeId: $('#EmployeeId').val(),
        leaveTypeId: $('#LeaveTypeId').val(),
        fromDate: $('#FromDate').val(),
        toDate: $('#ToDate').val(),
        reason: $('#Reason').val()
    }, res => {

        if (!res.success) {
            showToast('error', res.message);
            return;
        }

        showToast('success', res.message);
        switchToNewMode();
        setTimeout(() => location.reload(), 1200);
    });
});

// ---------- UPDATE ----------
$('#btnUpdate').click(function () {

    if (!validateForm()) return;

    $.post('/LeaveApply/UpdateLeave', {
        leaveId: currentLeaveId,
        leaveTypeId: $('#LeaveTypeId').val(),
        fromDate: $('#FromDate').val(),
        toDate: $('#ToDate').val(),
        reason: $('#Reason').val()
    }, res => {

        if (!res.success) {
            showToast('error', res.message);
            return;
        }

        showToast('success', res.message);
        switchToNewMode();
        setTimeout(() => location.reload(), 1200);
    });
});

// ---------- APPROVE / REJECT ----------
function approveLeave(id) {

    confirmAction("Approve leave?", function () {

        $.post('/LeaveApply/ApproveLeave', { id: id })
            .done(function (res) {

                if (res.success === true || res.success === "true") {
                    toastr.success(res.message || "Leave approved successfully");
                    setTimeout(() => location.reload(), 1000);
                } else {
                    toastr.error(res.message || "Failed to approve leave");
                }

            })
            .fail(function () {
                toastr.error("Server error while approving leave");
            });

    });
}

function rejectLeave(id) {

    confirmAction("Reject leave?", function () {

        $.post('/LeaveApply/RejectLeave', { id: id })
            .done(function (res) {

                if (res.success === true || res.success === "true") {
                    toastr.success(res.message || "Leave rejected successfully");
                    setTimeout(() => location.reload(), 1000);
                } else {
                    toastr.error(res.message || "Failed to reject leave");
                }

            })
            .fail(function () {
                toastr.error("Server error while rejecting leave");
            });

    });
}


function confirmAction(text, callback) {
    Swal.fire({
        title: text,
        icon: "question",
        showCancelButton: true,
        confirmButtonText: "Yes",
        cancelButtonText: "No"
    }).then(r => {
        if (r.isConfirmed) callback();
    });
}

// ================= INIT =================
$(document).ready(function () {

    const today = new Date().toISOString().split('T')[0];
    $('#FromDate').attr('min', today).val(today);
    $('#ToDate').val(today);

    $('#FromDate, #ToDate').on('change', calculateTotalDays);

    switchToNewMode();
});

function viewLeaveDetails(id) {

    $.get('/LeaveApply/GetLeaveDetails', { id: id })
        .done(function (response) {

            if (!response.success) {
                toastr.error(response.message || "Failed to load details");
                return;
            }

            const d = response.data;

            $('#vd-leaveId').text(d.leaveId);
            $('#vd-leaveType').text(d.leaveTypeName ?? d.leaveTypeId);
            $('#vd-fromDate').text(d.fromDate);
            $('#vd-toDate').text(d.toDate);
            $('#vd-totalDays').text(d.totalDays);

            $('#vd-status').html(`
                <span class="badge rounded-pill 
                ${d.status === 'Approved' ? 'bg-success' :
                    d.status === 'Rejected' ? 'bg-danger' : 'bg-warning'}">
                    ${d.status}
                </span>
            `);

            $('#vd-reason').text(d.reason || '-');

            viewModal.show();
        })
        .fail(function () {
            toastr.error("Ajax failed while loading details");
        });
}

