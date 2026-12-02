// Panel charts (Chart.js): labels and values come from data attributes as JSON
document.querySelectorAll("[data-chart]").forEach(function (canvas) {
    const styles = getComputedStyle(document.documentElement);
    const isMoney = canvas.dataset.money === "true";
    const color = styles.getPropertyValue(isMoney ? "--ch-accent" : "--ch-navy").trim();
    // Horizontal bars: one row per label (admin revenue by venue)
    const horizontal = canvas.dataset.horizontal === "true";
    const valueAxis = horizontal ? "x" : "y";

    function format(value) {
        return value.toLocaleString("en-US", { maximumFractionDigits: 2 });
    }

    const datasets = [
        {
            label: canvas.dataset.label,
            data: JSON.parse(canvas.dataset.values),
            backgroundColor: color,
            borderRadius: 4,
            maxBarThickness: 18
        }
    ];

    // Optional second set of bars next to the first one (revenue: bookings and packages)
    if (canvas.dataset.secondValues) {
        datasets.push({
            label: canvas.dataset.secondLabel,
            data: JSON.parse(canvas.dataset.secondValues),
            backgroundColor: styles.getPropertyValue("--ch-navy").trim(),
            borderRadius: 4,
            maxBarThickness: 14
        });
    }

    function moneyTick(value) {
        return isMoney ? "₺" + format(value) : value;
    }

    function verticalScales() {
        return {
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
                    callback: moneyTick
                }
            }
        };
    }

    // Long venue names are cut so the bars keep their room
    function horizontalScales() {
        return {
            x: {
                beginAtZero: true,
                border: {
                    display: false
                },
                ticks: {
                    precision: 0,
                    maxTicksLimit: 5,
                    callback: moneyTick
                }
            },
            y: {
                grid: {
                    display: false
                },
                ticks: {
                    autoSkip: false,
                    callback: function (value) {
                        const label = this.getLabelForValue(value);
                        return label.length > 16 ? label.slice(0, 15) + "…" : label;
                    }
                }
            }
        };
    }

    canvas.chart = new Chart(canvas, {
        type: "bar",
        data: {
            labels: JSON.parse(canvas.dataset.labels),
            datasets: datasets
        },
        options: {
            indexAxis: horizontal ? "y" : "x",
            maintainAspectRatio: false,
            plugins: {
                legend: {
                    display: false
                },
                tooltip: {
                    callbacks: {
                        label: function (context) {
                            const value = format(context.parsed[valueAxis]);
                            if (datasets.length > 1) {
                                return context.dataset.label + ": ₺" + value;
                            }
                            return isMoney ? "₺" + value : value + " " + canvas.dataset.label.toLowerCase();
                        }
                    }
                }
            },
            scales: horizontal ? horizontalScales() : verticalScales()
        }
    });
});

// Venue dashboard: show revenue before or after commission
const afterCommission = document.querySelector("[data-after-commission]");

if (afterCommission) {
    afterCommission.addEventListener("change", function () {
        const canvas = document.querySelector("[data-net-values]");
        const values = afterCommission.checked ? canvas.dataset.netValues : canvas.dataset.values;
        canvas.chart.data.datasets[0].data = JSON.parse(values);
        if (canvas.dataset.secondNetValues) {
            const secondValues = afterCommission.checked ? canvas.dataset.secondNetValues : canvas.dataset.secondValues;
            canvas.chart.data.datasets[1].data = JSON.parse(secondValues);
        }
        canvas.chart.update();

        document.querySelectorAll("[data-net-value]").forEach(function (tile) {
            tile.textContent = afterCommission.checked ? tile.dataset.netValue : tile.dataset.grossValue;
        });
    });
}
