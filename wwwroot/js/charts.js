// Panel charts (Chart.js): labels and values come from data attributes as JSON
document.querySelectorAll("[data-chart]").forEach(function (canvas) {
    const styles = getComputedStyle(document.documentElement);
    const isMoney = canvas.dataset.money === "true";
    const color = styles.getPropertyValue(isMoney ? "--ch-accent" : "--ch-navy").trim();

    function format(value) {
        return value.toLocaleString("en-US", { maximumFractionDigits: 2 });
    }

    new Chart(canvas, {
        type: "bar",
        data: {
            labels: JSON.parse(canvas.dataset.labels),
            datasets: [
                {
                    label: canvas.dataset.label,
                    data: JSON.parse(canvas.dataset.values),
                    backgroundColor: color,
                    borderRadius: 4,
                    maxBarThickness: 18
                }
            ]
        },
        options: {
            maintainAspectRatio: false,
            plugins: {
                legend: {
                    display: false
                },
                tooltip: {
                    callbacks: {
                        label: function (context) {
                            const value = format(context.parsed.y);
                            return isMoney ? "₺" + value : value + " " + canvas.dataset.label.toLowerCase();
                        }
                    }
                }
            },
            scales: {
                x: {
                    grid: {
                        display: false
                    },
                    ticks: {
                        maxRotation: 0,
                        autoSkipPadding: 12
                    }
                },
                y: {
                    beginAtZero: true,
                    border: {
                        display: false
                    },
                    ticks: {
                        precision: 0,
                        callback: function (value) {
                            return isMoney ? "₺" + format(value) : value;
                        }
                    }
                }
            }
        }
    });
});
