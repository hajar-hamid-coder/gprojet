// Gantt (Frappe Gantt 1.2.2, MIT) et réseau PERT (Cytoscape.js 3.34.4, MIT), auto-hébergés dans lib/ et chargés à la première utilisation.
window.gpPlanification = (() => {
    const scripts = {};
    const charger = src => scripts[src] ??= new Promise((ok, ko) => {
        const s = document.createElement('script');
        s.src = src;
        s.onload = ok;
        s.onerror = ko;
        document.head.append(s);
    });
    const jour = d => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
    const couleur = nom => getComputedStyle(document.documentElement).getPropertyValue(nom).trim();
    const liberer = el => {
        el._cy?.destroy();
        el._cy = null;
        el.replaceChildren();
    };

    return {
        // barres : BarreGantt[] ; options : { vue: 'Day'|'Week'|'Month', langue } ; dotnet.SurDeplacementAsync(id, debut, fin) en fin de glisser.
        gantt: async (el, barres, options, dotnet) => {
            await charger('lib/frappe-gantt-1.2.2/frappe-gantt.umd.js');
            liberer(el);
            new window.Gantt(el, barres, {
                view_mode: options.vue,
                language: options.langue,
                popup: false,
                readonly_progress: true,
                move_dependencies: false, // le serveur recalcule les successeurs
                today_button: false,
                infinite_padding: false,
                scroll_to: 'start',
                on_date_change: (t, debut, fin) => dotnet.invokeMethodAsync('SurDeplacementAsync', t.id, jour(debut), jour(fin))
            });
            el.querySelectorAll('animate').forEach(a => a.remove()); // animations SMIL de 0,4 s : hors des durées de la charte
            const critiques = new Set(barres.filter(b => b.custom_class?.includes('critique')).map(b => b.id));
            el.querySelectorAll('path[data-from]').forEach(p => p.classList.toggle('critique', critiques.has(p.dataset.from) && critiques.has(p.dataset.to)));
        },
        // noeuds : NoeudPert[] ; liens : LienPert[]. Couleurs lues dans les variables de la charte.
        pert: async (el, noeuds, liens) => {
            await charger('lib/cytoscape-3.34.4/cytoscape.min.js');
            liberer(el);
            const [accent, danger, purple, texte, bord, fond] = ['--accent', '--danger', '--purple', '--text-primary', '--border-strong', '--bg'].map(couleur);
            el._cy = window.cytoscape({
                container: el,
                elements: [
                    ...noeuds.map(n => ({ data: { id: n.id, label: n.libelle }, classes: [n.critique ? 'critique' : '', n.jalon ? 'jalon' : ''].join(' ').trim() })),
                    ...liens.map(l => ({ data: { id: l.id, source: l.source, target: l.cible, label: l.libelle }, classes: l.critique ? 'critique' : '' }))
                ],
                style: [
                    { selector: 'node', style: { shape: 'round-rectangle', width: 190, height: 64, 'background-color': fond, 'border-width': 1, 'border-color': bord, label: 'data(label)', color: texte, 'font-size': 11, 'text-wrap': 'wrap', 'text-max-width': 176, 'text-valign': 'center', 'text-halign': 'center' } },
                    { selector: 'node.jalon', style: { shape: 'diamond', width: 96, height: 96, 'border-color': purple, 'border-width': 2, 'text-max-width': 80 } },
                    { selector: 'node.critique', style: { 'border-color': danger, 'border-width': 3 } },
                    { selector: 'edge', style: { width: 1.5, 'line-color': accent, 'target-arrow-color': accent, 'target-arrow-shape': 'triangle', 'curve-style': 'bezier', label: 'data(label)', 'font-size': 10, color: texte, 'text-background-color': fond, 'text-background-opacity': 1 } },
                    { selector: 'edge.critique', style: { width: 3, 'line-color': danger, 'target-arrow-color': danger } }
                ],
                // Couches de gauche à droite : niveaux en largeur depuis les tâches sans prédécesseur.
                layout: { name: 'breadthfirst', directed: true, spacingFactor: 1.1, transform: (n, p) => ({ x: p.y * 1.8, y: p.x }) },
                userZoomingEnabled: false,
                boxSelectionEnabled: false,
                autoungrabify: true
            });
        },
        liberer,
        charger // chargeur paresseux partagé (éditeur de diagrammes)
    };
})();
