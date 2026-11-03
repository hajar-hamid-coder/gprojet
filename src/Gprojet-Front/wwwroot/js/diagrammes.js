// Canevas de l'éditeur de diagrammes MCD / classes : Cytoscape.js 3.34.4 (MIT, auto-hébergé, déjà utilisé pour le PERT).
// Aucune règle métier ici : nœuds, traits et libellés sont calculés côté .NET ; le module dessine et remonte les gestes.
window.gpDiagrammes = (() => {
    const couleur = nom => getComputedStyle(document.documentElement).getPropertyValue(nom).trim();
    const largeur = n => Math.max(140, Math.max(...n.data('label').split('\n').map(l => l.length)) * 7 + 28);
    const hauteur = n => Math.max(48, n.data('label').split('\n').length * 15 + 22);

    const liberer = el => {
        el._cy?.destroy();
        el._cy = null;
        el.replaceChildren();
    };

    const annulerSource = el => {
        el._cy?.$('node.source').removeClass('source');
        el._source = null;
    };

    return {
        // noeuds : NoeudDiagramme[] ; liens : LienDiagramme[] ; options : { lectureSeule, modeLien } ;
        // dotnet.SurDeplacementAsync(id, x, y) en fin de glisser ; dotnet.SurLienDemandeAsync(source, cible) en mode lien.
        dessiner: async (el, noeuds, liens, options, dotnet) => {
            await window.gpPlanification.charger('lib/cytoscape-3.34.4/cytoscape.min.js');
            const vue = el._cy ? { zoom: el._cy.zoom(), pan: el._cy.pan() } : null;
            liberer(el);
            const [accent, texte, secondaire, bord, fond] = ['--accent', '--text-primary', '--text-secondary', '--border-strong', '--bg'].map(couleur);
            const cy = window.cytoscape({
                container: el,
                elements: [
                    ...noeuds.map(n => ({ data: { id: n.id, label: n.libelle }, position: { x: Number(n.x), y: Number(n.y) }, classes: n.forme })),
                    ...liens.map(l => ({
                        data: { id: l.id, source: l.source, target: l.cible, label: l.libelle ?? '', ls: l.libelleSource ?? '', lc: l.libelleCible ?? '' },
                        classes: l.heritage ? 'heritage' : ''
                    }))
                ],
                style: [
                    { selector: 'node', style: { label: 'data(label)', color: texte, 'font-size': 11, 'text-wrap': 'wrap', 'text-valign': 'center', 'text-halign': 'center', 'background-color': fond, 'border-width': 1, 'border-color': bord } },
                    { selector: 'node.entite', style: { shape: 'round-rectangle', width: largeur, height: hauteur, 'text-justification': 'left', 'border-color': accent, 'border-width': 1.5 } },
                    { selector: 'node.association', style: { shape: 'ellipse', width: largeur, height: 44 } },
                    { selector: 'node.source', style: { 'border-width': 3, 'border-style': 'dashed' } },
                    { selector: 'node:selected', style: { 'border-width': 3 } },
                    { selector: 'edge', style: { width: 1.5, 'line-color': secondaire, 'curve-style': 'bezier', label: 'data(label)', 'source-label': 'data(ls)', 'target-label': 'data(lc)', 'source-text-offset': 28, 'target-text-offset': 28, 'font-size': 10, color: texte, 'text-background-color': fond, 'text-background-opacity': 1 } },
                    { selector: 'edge.heritage', style: { 'target-arrow-shape': 'triangle', 'target-arrow-fill': 'hollow', 'target-arrow-color': secondaire, 'arrow-scale': 1.6 } }
                ],
                layout: { name: 'preset', fit: !vue, padding: 40 },
                boxSelectionEnabled: false,
                autoungrabify: options.lectureSeule
            });
            if (vue) {
                cy.zoom(vue.zoom);
                cy.pan(vue.pan);
            }

            el._cy = cy;
            el._modeLien = options.modeLien && !options.lectureSeule;
            el._source = null;
            cy.on('dragfree', 'node', e => {
                const p = e.target.position();
                dotnet.invokeMethodAsync('SurDeplacementAsync', e.target.id(), Math.round(p.x * 100) / 100, Math.round(p.y * 100) / 100);
            });
            cy.on('tap', 'node.entite', e => {
                if (!el._modeLien) return;
                const id = e.target.id();
                if (!el._source) {
                    el._source = id;
                    e.target.addClass('source');
                    return;
                }

                const source = el._source;
                annulerSource(el);
                if (source !== id) dotnet.invokeMethodAsync('SurLienDemandeAsync', source, id);
            });
        },
        // Export PNG du canevas affiché (cadrage complet, fond de la charte, 2x) : base64 sans préfixe, ou null s'il n'y a pas de canevas.
        png: () => {
            const cy = document.querySelector('.gp-diagramme')?._cy;
            return cy ? cy.png({ output: 'base64', full: true, scale: 2, bg: couleur('--bg') || 'white' }) : null;
        },
        modeLien: (el, actif) => {
            el._modeLien = actif;
            annulerSource(el);
        },
        liberer
    };
})();
