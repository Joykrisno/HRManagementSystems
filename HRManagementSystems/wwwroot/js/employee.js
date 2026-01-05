$(document).ready(function () {
    $('#employeeTable').DataTable({
        paging: true,
        pageLength: 10,
        searching: true,
        ordering: true,
        lengthChange: false
    });
});