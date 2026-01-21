 
    let deleteAttendanceId = 0;

    $(document).ready(function() {
        // Load stats
        loadTodayStats();

    // Filter button
    $('#btnFilter').click(function() {
        applyFilters();
            });

    // Reset button
    $('#btnReset').click(function() {
        $('#filterForm')[0].reset();
    applyFilters();
            });

    // Export button
    $('#btnExport').click(function() {
        exportToExcel();
            });

    // Set default dates
    setDefaultDates();
        });

    function loadTodayStats() {
        $.ajax({
            url: '@Url.Action("TodaySummary", "Attendance")',
            type: 'GET',
            success: function (data) {
                $('#presentCount').text(data.presentToday);
                $('#lateCount').text(data.lateToday);
                $('#absentCount').text(data.absentToday);
                $('#totalEmployees').text(data.totalEmployees);
            }
        });
        }

    function applyFilters() {
            const employeeCode = $('#employeeCode').val();
    const fromDate = $('#fromDate').val();
    const toDate = $('#toDate').val();

    // Reload page with filters
    let url = '@Url.Action("Index")?';
    if (employeeCode) url += `employeeCode=${employeeCode}&`;
    if (fromDate) url += `fromDate=${fromDate}&`;
    if (toDate) url += `toDate=${toDate}`;

    window.location.href = url;
        }

    function setDefaultDates() {
            const today = new Date().toISOString().split('T')[0];
    const firstDay = new Date(new Date().getFullYear(), new Date().getMonth(), 1)
    .toISOString().split('T')[0];

    if (!$('#fromDate').val()) $('#fromDate').val(firstDay);
    if (!$('#toDate').val()) $('#toDate').val(today);
        }

    function deleteAttendance(id) {
        deleteAttendanceId = id;
    $('#deleteModal').modal('show');
        }

    $('#confirmDelete').click(function() {
        $.ajax({
            url: '@Url.Action("Delete", "Attendance")/' + deleteAttendanceId,
            type: 'POST',
            headers: {
                'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
            },
            success: function (response) {
                $('#deleteModal').modal('hide');
                location.reload();
            },
            error: function () {
                alert('Error deleting record');
            }
        });
        });

    function exportToExcel() {
            // Simple export implementation
            const table = document.getElementById('attendanceTable');
    const html = table.outerHTML;
    const blob = new Blob([html], {type: 'application/vnd.ms-excel' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'Attendance_Report_' + new Date().toISOString().split('T')[0] + '.xls';
    a.click();
        }


$('#btnSync').click(function () {
    const url = $(this).data('sync-url');
    $.post(url, function (data) {
        toastr.success(data, "Attendance Sync", { timeOut: 3000 });
    }).fail(function () {
        toastr.error("Failed to sync attendance.", "Attendance Sync", { timeOut: 3000 });
    });
});


// Auto-sync
setInterval(function () {
    const url = $('#btnSync').data('sync-url');
    $.post(url, function (data) {
        console.log(data);
    });
}, 5000);

// DataTable
$('#attendanceTable').DataTable({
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

 