window.financeCharts = {};

// Dark theme palette matching CSS variables
const FT_COLORS = [
    '#22d97a', // accent-green
    '#60a5fa', // accent-blue
    '#fbbf24', // accent-amber
    '#f87171', // accent-red
    '#a78bfa', // accent-purple
    '#fb923c', // orange
    '#34d399', // teal
    '#38bdf8', // sky
    '#e879f9', // fuchsia
    '#94a3b8', // slate
];

const DARK_GRID   = 'rgba(255,255,255,0.06)';
const DARK_TEXT   = '#8080a0';
const DARK_BG     = 'transparent';

window.renderDonutChart = function (canvasId, labels, data, _ignoredColors) {
    const el = document.getElementById(canvasId);
    if (!el) return;
    if (window.financeCharts[canvasId]) window.financeCharts[canvasId].destroy();

    const colors = FT_COLORS.slice(0, data.length);

    window.financeCharts[canvasId] = new Chart(el.getContext('2d'), {
        type: 'doughnut',
        data: {
            labels,
            datasets: [{
                data,
                backgroundColor: colors.map(c => c + 'cc'),
                borderColor: colors,
                borderWidth: 1.5,
                hoverBorderWidth: 2,
                hoverOffset: 4,
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            cutout: '68%',
            plugins: {
                legend: {
                    position: 'right',
                    labels: {
                        font: { size: 11, family: 'Outfit, sans-serif' },
                        color: DARK_TEXT,
                        padding: 12,
                        usePointStyle: true,
                        pointStyleWidth: 8,
                    }
                },
                tooltip: {
                    backgroundColor: '#16161f',
                    borderColor: 'rgba(255,255,255,0.1)',
                    borderWidth: 1,
                    titleColor: '#eeeef5',
                    bodyColor: '#8080a0',
                    padding: 10,
                    callbacks: {
                        label: ctx => ` ${ctx.label}: $${ctx.parsed.toLocaleString('en-US', { minimumFractionDigits: 2 })}`
                    }
                }
            }
        }
    });
};

window.renderBarChart = function (canvasId, labels, datasets) {
    const el = document.getElementById(canvasId);
    if (!el) return;
    if (window.financeCharts[canvasId]) window.financeCharts[canvasId].destroy();

    const themedDatasets = datasets.map((ds, i) => ({
        ...ds,
        backgroundColor: [
            'rgba(34,217,122,0.25)',
            'rgba(96,165,250,0.25)',
            'rgba(251,191,36,0.25)',
        ][i] ?? 'rgba(255,255,255,0.1)',
        borderColor: FT_COLORS[i] ?? '#8080a0',
        borderWidth: 1.5,
        borderRadius: 5,
        borderSkipped: false,
    }));

    window.financeCharts[canvasId] = new Chart(el.getContext('2d'), {
        type: 'bar',
        data: { labels, datasets: themedDatasets },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            scales: {
                x: {
                    ticks: { color: DARK_TEXT, font: { size: 11, family: 'Outfit, sans-serif' } },
                    grid: { color: DARK_GRID },
                    border: { color: DARK_GRID },
                },
                y: {
                    beginAtZero: true,
                    ticks: {
                        color: DARK_TEXT,
                        font: { size: 11, family: 'Outfit, sans-serif' },
                        callback: v => '$' + v.toLocaleString()
                    },
                    grid: { color: DARK_GRID },
                    border: { color: DARK_GRID },
                }
            },
            plugins: {
                legend: {
                    position: 'top',
                    labels: {
                        color: DARK_TEXT,
                        font: { size: 11, family: 'Outfit, sans-serif' },
                        usePointStyle: true,
                        pointStyleWidth: 8,
                        padding: 16,
                    }
                },
                tooltip: {
                    backgroundColor: '#16161f',
                    borderColor: 'rgba(255,255,255,0.1)',
                    borderWidth: 1,
                    titleColor: '#eeeef5',
                    bodyColor: '#8080a0',
                    padding: 10,
                    callbacks: {
                        label: ctx => ` ${ctx.dataset.label}: $${ctx.parsed.y.toLocaleString('en-US', { minimumFractionDigits: 2 })}`
                    }
                }
            }
        }
    });
};

window.downloadTextFile = function (filename, content) {
    const blob = new Blob([content], { type: 'text/markdown;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
};

window.copyToClipboard = function (text) {
    return navigator.clipboard.writeText(text);
};

window.backupData = function (filename) {
    const keys = ['ft_incomes', 'ft_bills', 'ft_expenses', 'ft_budgets', 'ft_recurring_incomes', 'ft_expense_categories'];
    const backup = {};
    keys.forEach(key => { const v = localStorage.getItem(key); if (v) backup[key] = v; });
    const blob = new Blob([JSON.stringify(backup, null, 2)], { type: 'application/json;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = filename;
    document.body.appendChild(a); a.click();
    document.body.removeChild(a); URL.revokeObjectURL(url);
};

window.restoreData = function (json) {
    try {
        const backup = JSON.parse(json);
        const keys = ['ft_incomes', 'ft_bills', 'ft_expenses', 'ft_budgets', 'ft_recurring_incomes', 'ft_expense_categories'];
        keys.forEach(key => { if (backup[key]) localStorage.setItem(key, backup[key]); });
        return true;
    } catch { return false; }
};
