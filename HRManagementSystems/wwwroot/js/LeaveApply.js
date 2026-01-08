
        // Calculate total days
        function calculateTotalDays() {
            const fromDate = new Date($('#FromDate').val());
            const toDate = new Date($('#ToDate').val());

            if (fromDate && toDate && fromDate <= toDate) {
                const timeDiff = toDate.getTime() - fromDate.getTime();
                const dayDiff = Math.ceil(timeDiff / (1000 * 3600 * 24)) + 1;
                $('#TotalDays').val(dayDiff);
            } else {
                $('#TotalDays').val(0);
            }
        }

        // Show alert
        function showAlert(type, message) {
            const alert = `<div class="alert alert-${type} alert-dismissible fade show" role="alert">
                ${message}
                <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
            </div>`;
            $('#alertContainer').html(alert);
            setTimeout(() => $('.alert').alert('close'), 5000);
        }

        // Apply Leave
        $('#leaveForm').submit(async function(e) {
            e.preventDefault();

            const formData = {
                employeeId: $('#EmployeeId').val(),
                leaveTypeId: $('#LeaveTypeId').val(),
                fromDate: $('#FromDate').val(),
                toDate: $('#ToDate').val(),
                reason: $('#Reason').val()
            };

            try {
                const response = await fetch('/LeaveApply/ApplyLeave', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
                    },
                    body: JSON.stringify(formData)
                });

                const result = await response.json();

                if (result.success) {
                    showAlert('success', result.message);
                    $('#leaveForm')[0].reset();
                    $('#collapseLeaveForm').collapse('hide');
                    setTimeout(() => location.reload(), 1500);
                } else {
                    showAlert('danger', result.message);
                }
            } catch (error) {
                showAlert('danger', 'Error: ' + error.message);
            }
        });

        // Get Leave Types for Edit Modal
        async function getLeaveTypesOptions(selectedTypeId) {
            try {
                const response = await fetch('/LeaveApply/GetLeaveTypes');
                const types = await response.json();

                let options = '<option value="">-- Select --</option>';
                types.forEach(type => {
                    const selected = type.leaveTypeId == selectedTypeId ? 'selected' : '';
                    options += `<option value="${type.leaveTypeId}" ${selected}>${type.leaveName}</option>`;
                });
                return options;
            } catch (error) {
                console.error('Error loading leave types:', error);
                return '<option value="">Error loading types</option>';
            }
        }

        // Edit Leave
        async function editLeave(id) {
            try {
                // Get leave details
                const response = await fetch(`/LeaveApply/GetLeaveDetails?id=${id}`);
                const result = await response.json();

                if (!result.success) {
                    showAlert('danger', result.message);
                    return;
                }

                // Get leave types options
                const leaveTypesOptions = await getLeaveTypesOptions(result.data.LeaveTypeId);

                // Create modal content
                const modal = new bootstrap.Modal(document.getElementById('leaveModal'));
                document.getElementById('modalTitle').textContent = 'Edit Leave';

                const editForm = `<form id="editLeaveForm">
                    <input type="hidden" id="editLeaveId" value="${result.data.LeaveId}" />
                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label">Leave Type</label>
                            <select id="editLeaveTypeId" class="form-select" required>
                                ${leaveTypesOptions}
                            </select>
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">From Date</label>
                            <input type="date" id="editFromDate" class="form-control"
                                   value="${result.data.FromDate}" required />
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">To Date</label>
                            <input type="date" id="editToDate" class="form-control"
                                   value="${result.data.ToDate}" required />
                        </div>
                        <div class="col-12">
                            <label class="form-label">Reason</label>
                            <textarea id="editReason" class="form-control" rows="3" required>${result.data.Reason}</textarea>
                        </div>
                        <div class="col-12">
                            <button type="submit" class="btn btn-primary">Update</button>
                            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                        </div>
                    </div>
                </form>`;

                document.getElementById('modalBody').innerHTML = editForm;
                modal.show();

                // Handle update form submission
                document.getElementById('editLeaveForm').addEventListener('submit', async function(e) {
                    e.preventDefault();

                    const updateData = {
                        leaveId: document.getElementById('editLeaveId').value,
                        leaveTypeId: document.getElementById('editLeaveTypeId').value,
                        fromDate: document.getElementById('editFromDate').value,
                        toDate: document.getElementById('editToDate').value,
                        reason: document.getElementById('editReason').value
                    };

                    try {
                        const updateResponse = await fetch('/LeaveApply/UpdateLeave', {
                            method: 'POST',
                            headers: {
                                'Content-Type': 'application/json',
                                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
                            },
                            body: JSON.stringify(updateData)
                        });

                        const updateResult = await updateResponse.json();

                        if (updateResult.success) {
                            showAlert('success', updateResult.message);
                            modal.hide();
                            setTimeout(() => location.reload(), 1000);
                        } else {
                            showAlert('danger', updateResult.message);
                        }
                    } catch (error) {
                        showAlert('danger', 'Error: ' + error.message);
                    }
                });
            } catch (error) {
                showAlert('danger', 'Error: ' + error.message);
            }
        }

        // Delete Leave
        async function deleteLeave(id) {
            if (!confirm('Are you sure you want to delete this leave application?')) return;

            try {
                const response = await fetch('/LeaveApply/DeleteLeave', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
                    },
                    body: JSON.stringify({ id })
                });

                const result = await response.json();

                if (result.success) {
                    showAlert('success', result.message);
                    $(`#row-${id}`).remove();
                } else {
                    showAlert('danger', result.message);
                }
            } catch (error) {
                showAlert('danger', 'Error: ' + error.message);
            }
        }

        // Admin Functions
        async function approveLeave(id) {
            if (!confirm('Approve this leave application?')) return;

            try {
                const response = await fetch('/LeaveApply/ApproveLeave', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
                    },
                    body: JSON.stringify({ id })
                });

                const result = await response.json();

                if (result.success) {
                    showAlert('success', result.message);
                    setTimeout(() => location.reload(), 1000);
                } else {
                    showAlert('danger', result.message);
                }
            } catch (error) {
                showAlert('danger', 'Error: ' + error.message);
            }
        }

        async function rejectLeave(id) {
            if (!confirm('Reject this leave application?')) return;

            try {
                const response = await fetch('/LeaveApply/RejectLeave', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
                    },
                    body: JSON.stringify({ id })
                });

                const result = await response.json();

                if (result.success) {
                    showAlert('success', result.message);
                    setTimeout(() => location.reload(), 1000);
                } else {
                    showAlert('danger', result.message);
                }
            } catch (error) {
                showAlert('danger', 'Error: ' + error.message);
            }
        }

        // View Details
        async function viewLeaveDetails(id) {
            try {
                const response = await fetch(`/LeaveApply/GetLeaveDetails?id=${id}`);
                const result = await response.json();

                if (result.success) {
                    const modal = new bootstrap.Modal(document.getElementById('leaveModal'));
                    document.getElementById('modalTitle').textContent = 'Leave Details';

                    const details = `<div class="row">
                        <div class="col-md-6">
                            <p><strong>Leave Type ID:</strong> ${result.data.LeaveTypeId}</p>
                            <p><strong>From:</strong> ${result.data.FromDate}</p>
                            <p><strong>To:</strong> ${result.data.ToDate}</p>
                            <p><strong>Total Days:</strong> ${result.data.TotalDays || 'N/A'}</p>
                        </div>
                        <div class="col-md-6">
                            <p><strong>Status:</strong> ${result.data.Status}</p>
                            <p><strong>Reason:</strong></p>
                            <p>${result.data.Reason || 'No reason provided'}</p>
                        </div>
                    </div>`;

                    document.getElementById('modalBody').innerHTML = details;
                    modal.show();
                }
            } catch (error) {
                showAlert('danger', 'Error: ' + error.message);
            }
        }

        // Initialize
        $(document).ready(function() {
            // DataTable
            $('#leaveTable').DataTable({
                pageLength: 10,
                responsive: true,
                order: [[6, 'desc']] // Sort by Applied Date descending
            });

            // Event Listeners
            $('#FromDate, #ToDate').on('change', calculateTotalDays);

            // Set min date to today
            const today = new Date().toISOString().split('T')[0];
            $('#FromDate').attr('min', today);
            $('#FromDate').on('change', function() {
                $('#ToDate').attr('min', this.value);
            });
        });
