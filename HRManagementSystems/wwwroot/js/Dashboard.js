const monthTitle = document.getElementById("monthTitle");
const calendarDays = document.getElementById("calendarDays");

let today = new Date();
let currentMonth = today.getMonth();
let currentYear = today.getFullYear();
let selected = null;

const months = [
    "January", "February", "March", "April", "May", "June",
    "July", "August", "September", "October", "November", "December"
];

function renderCalendar(month, year) {

    monthTitle.innerText = `${months[month]} ${year}`;
    calendarDays.innerHTML = "";

    const firstDay = new Date(year, month, 1).getDay();
    const lastDate = new Date(year, month + 1, 0).getDate();

    let start = (firstDay + 6) % 7; // Monday start

    for (let i = 0; i < start; i++) {
        calendarDays.innerHTML += `<div class="empty"></div>`;
    }

    for (let d = 1; d <= lastDate; d++) {

        let cls = "day";

        if (
            d === today.getDate() &&
            month === today.getMonth() &&
            year === today.getFullYear()
        ) cls += " today";

        calendarDays.innerHTML += `<div class="${cls}" data-day="${d}">${d}</div>`;
    }

    document.querySelectorAll(".calendar-days .day").forEach(day => {
        day.onclick = () => {
            document
                .querySelectorAll(".calendar-days .day")
                .forEach(d => d.classList.remove("active"));

            day.classList.add("active");
            selected = day.innerText;
        };
    });
}

document.getElementById("prevMonth").onclick = () => {
    currentMonth--;
    if (currentMonth < 0) {
        currentMonth = 11;
        currentYear--;
    }
    renderCalendar(currentMonth, currentYear);
};

document.getElementById("nextMonth").onclick = () => {
    currentMonth++;
    if (currentMonth > 11) {
        currentMonth = 0;
        currentYear++;
    }
    renderCalendar(currentMonth, currentYear);
};

renderCalendar(currentMonth, currentYear);
