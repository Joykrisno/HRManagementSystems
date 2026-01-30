// ==================================================
// GLOBAL VARIABLES
// ==================================================
var isEditMode = false;
var currentLeaveId = 0;
let viewModal;

// ==================================================
// DOCUMENT READY
// ==================================================
$(document).ready(function () {

    // Bootstrap modal
    viewModal = new bootstrap.Modal(
        document.getElementById('viewModal')
    );

    // DataTable
    $(document).ready(function () {
        var table = $('#leaveTable');

        // Only init if table has at least one row
        if (table.find('tbody tr').length > 0) {
            table.DataTable({
                paging: true,
                pageLength: 5,
                searching: true,
                ordering: true,
                lengthChange: false,
                info: true,
                language: {
                    paginate: { previous: "<", next: ">" }
                }
            });
        }
    });


    // Toastr config
    toastr.options = {
        closeButton: true,
        progressBar: true,
        positionClass: "toast-top-right",
        timeOut: "3000"
    };

    // Date init
    const today = new Date().toISOString().split('T')[0];
    $('#FromDate').attr('min', today).val(today);
    $('#ToDate').val(today);

    $('#FromDate, #ToDate').on('change', calculateTotalDays);

    switchToNewMode();
});

// ==================================================
// COMMON HELPERS
// ==================================================
function showToast(type, message) {
    toastr[type](message);
}

// Reset button click -> reload page
$('#btnReset').on('click', function () {
    location.reload();
});


function calculateTotalDays() {

    const from = $('#FromDate').val();
    const to = $('#ToDate').val();

    if (!from || !to) {
        $('#TotalDays').val(0);
        return;
    }

    const f = new Date(from);
    const t = new Date(to);

    if (f > t) {
        $('#TotalDays').val(0);
        return;
    }

    const days =
        Math.ceil((t - f) / (1000 * 60 * 60 * 24)) + 1;

    $('#TotalDays').val(days);
}

// ==================================================
// VALIDATION
// ==================================================
function validateForm() {

    let errors = [];

    if (!$('#LeaveTypeId').val())
        errors.push("Please select a leave type");

    if (!$('#FromDate').val())
        errors.push("From Date is required");

    if (!$('#ToDate').val())
        errors.push("To Date is required");

    const reason = $('#Reason').val().trim();

    if (!reason)
        errors.push("Reason is required");
    else if (reason.length < 10)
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

// ==================================================
// FORM MODES
// ==================================================
function switchToEditMode(id, data) {

    isEditMode = true;
    currentLeaveId = id;

    $('#formTitle').html('<i class="fas fa-edit me-2"></i>Edit Leave');
    $('#LeaveId').val(id);

    $('#LeaveTypeId').val(data.leaveTypeId);
    $('#FromDate').val(data.fromDate.split('T')[0]);
    $('#ToDate').val(data.toDate.split('T')[0]);
    $('#Reason').val(data.reason);

    $('#LeaveIdDisplay')
        .val(id)
        .show()
        .prev('label')
        .show();

    $('#CurrentStatus')
        .val(data.status)
        .show()
        .prev('label')
        .show();

    $('#btnSubmit').hide();
    $('#btnUpdate, #btnCancelEdit').show();

    calculateTotalDays();
}

function switchToNewMode() {

    isEditMode = false;
    currentLeaveId = 0;

    $('#formTitle').html('<i class="fas fa-plus-circle me-2"></i>Apply New Leave');
    $('#leaveForm')[0].reset();
    $('#LeaveId').val(0);

    $('#LeaveIdDisplay, #CurrentStatus')
        .hide()
        .prev('label')
        .hide();

    $('#btnSubmit').show();
    $('#btnUpdate, #btnCancelEdit').hide();

    calculateTotalDays();
}

// ==================================================
// CRUD OPERATIONS
// ==================================================
function editLeave(id) {

    $.get('/LeaveApply/GetLeaveDetails', { id })
        .done(res => {

            if (!res.success) {
                showToast('error', res.message);
                return;
            }

            // Switch to edit mode & fill form
            switchToEditMode(id, res.data);

            // Auto open accordion
            let accordion = document.getElementById('collapseOne');
            new bootstrap.Collapse(accordion, { toggle: true });
        });
}

function deleteLeave(id) {

    Swal.fire({
        title: "Delete Leave?",
        text: "This action cannot be undone",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "Yes, delete"
    }).then(r => {

        if (!r.isConfirmed) return;

        $.post('/LeaveApply/DeleteLeave', { id })
            .done(res => {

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

// ==================================================
// SUBMIT & UPDATE
// ==================================================
$('#leaveForm').on('submit', function (e) {

    e.preventDefault();
    if (!validateForm()) return;

    $.post('/LeaveApply/ApplyLeave', {
        employeeId: $('#EmployeeId').val(),
        leaveTypeId: $('#LeaveTypeId').val(),
        fromDate: $('#FromDate').val(),
        toDate: $('#ToDate').val(),
        reason: $('#Reason').val()
    }).done(res => {

        if (!res.success) {
            showToast('error', res.message);
            return;
        }

        showToast('success', res.message);
        setTimeout(() => location.reload(), 1200);
    });
});

$('#btnUpdate').on('click', function () {

    if (!validateForm()) return;

    $.post('/LeaveApply/UpdateLeave', {
        leaveId: currentLeaveId,
        leaveTypeId: $('#LeaveTypeId').val(),
        fromDate: $('#FromDate').val(),
        toDate: $('#ToDate').val(),
        reason: $('#Reason').val()
    }).done(res => {

        if (!res.success) {
            showToast('error', res.message);
            return;
        }

        showToast('success', res.message);
        setTimeout(() => location.reload(), 1200);
    });
});

// ==================================================
// ADMIN ACTIONS
// ==================================================
function confirmAction(text, callback) {

    Swal.fire({
        title: text,
        icon: "question",
        showCancelButton: true,
        confirmButtonText: "Yes"
    }).then(r => {
        if (r.isConfirmed) callback();
    });
}

function approveLeave(id) {

    confirmAction("Approve leave?", function () {

        $.post('/LeaveApply/ApproveLeave', { id })
            .done(res => {

                if (res.success === true || res.success === "true") {
                    toastr.success(res.message || "Leave approved");
                    setTimeout(() => location.reload(), 1000);
                } else {
                    toastr.error(res.message);
                }
            });
    });
}

function rejectLeave(id) {

    confirmAction("Reject leave?", function () {

        $.post('/LeaveApply/RejectLeave', { id })
            .done(res => {

                if (res.success === true || res.success === "true") {
                    toastr.success(res.message || "Leave rejected");
                    setTimeout(() => location.reload(), 1000);
                } else {
                    toastr.error(res.message);
                }
            });
    });
}

// ==================================================
// VIEW DETAILS (MODAL)
// ==================================================
function viewLeaveDetails(id) {

    $.get('/LeaveApply/GetLeaveDetails', { id })
        .done(res => {

            if (!res.success) {
                toastr.error(res.message);
                return;
            }

            const d = res.data;

            $('#vd-leaveId').text(d.leaveId);
            $('#vd-leaveType').text(d.leaveTypeName ?? d.leaveTypeId);
            $('#vd-fromDate').text(d.fromDate);
            $('#vd-toDate').text(d.toDate);
            $('#vd-totalDays').text(d.totalDays);
            $('#vd-reason').text(d.reason || '-');

            $('#vd-status').html(`
                <span class="badge rounded-pill
                ${d.status === 'Approved' ? 'bg-success' :
                    d.status === 'Rejected' ? 'bg-danger' : 'bg-warning'}">
                    ${d.status}
                </span>
            `);

            viewModal.show();
        })
        .fail(() => toastr.error("Failed to load details"));
}

