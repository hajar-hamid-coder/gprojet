// Graphiques Chart.js (auto-hébergé) aux couleurs de la charte : les couleurs sont des noms de variables CSS (ex. "--success") lues ici.
window.gpGraphiques = {
    tracer: (canvas, config) => {
        window.gpGraphiques.detruire(canvas);
        if (!canvas || !window.Chart) return;
        const css = getComputedStyle(document.documentElement);
        const couleur = v => css.getPropertyValue(v).trim() || v;
        const sansMouvement = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        canvas._graphique = new window.Chart(canvas, {
            type: config.type,
            data: {
                labels: config.libelles,
                datasets: config.series.map(s => ({ label: s.libelle, data: s.valeurs, backgroundColor: s.couleurs.map(couleur), borderWidth: 0 })),
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: sansMouvement ? 0 : 600 },
                plugins: { legend: { position: 'bottom', labels: { color: couleur('--text-secondary'), boxWidth: 12 } } },
                scales: config.type === 'bar'
                    ? { x: { ticks: { color: couleur('--text-secondary') }, grid: { display: false } }, y: { beginAtZero: true, ticks: { color: couleur('--text-secondary') } } }
                    : {},
            },
        });
    },
    detruire: canvas => {
        if (canvas && canvas._graphique) { canvas._graphique.destroy(); canvas._graphique = null; }
    },
};
