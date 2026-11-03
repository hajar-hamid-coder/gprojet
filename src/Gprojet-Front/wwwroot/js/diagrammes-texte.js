// Aperçu des diagrammes documentaires : Mermaid 11.12.0 (MIT, auto-hébergé), mode de sécurité STRICT.
// Aucune règle métier ici : le texte vient de .NET, le module le valide (parse) puis le rend ; en cas d'erreur de syntaxe le dernier rendu valide reste affiché.
window.gpMermaid = (() => {
    let compteur = 0;
    let initialise = false;
    let file = Promise.resolve(); // rendus en série : un rendu tardif n'écrase jamais un plus récent

    const moteur = async () => {
        await window.gpPlanification.charger('lib/mermaid-11.12.0/mermaid.min.js');
        if (!initialise) {
            // 'strict' : le HTML du texte saisi est encodé, les gestionnaires click sont désactivés.
            window.mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', theme: 'neutral' });
            initialise = true;
        }

        return window.mermaid;
    };

    const faire = async (el, texte) => {
        const id = `gp-mermaid-${++compteur}`;
        try {
            const m = await moteur();
            await m.parse(texte);
            const { svg } = await m.render(id, texte);
            el.innerHTML = svg;
            return { ok: true, erreur: null };
        } catch (e) {
            document.getElementById(`d${id}`)?.remove(); // reste de rendu laissé par Mermaid dans <body>
            return { ok: false, erreur: String(e?.message ?? e?.str ?? e) };
        }
    };

    return {
        // Exports du rendu affiché (base64 sans préfixe) : SVG sérialisé tel que rendu ; PNG par canevas, null si le navigateur refuse (canevas « teinté »).
        svg: () => {
            const svg = document.querySelector('.md-apercu svg');
            if (!svg) return null;
            const copie = svg.cloneNode(true);
            copie.setAttribute('xmlns', 'http://www.w3.org/2000/svg');
            return btoa(unescape(encodeURIComponent(new XMLSerializer().serializeToString(copie))));
        },
        png: () => new Promise(resolve => {
            const svg = document.querySelector('.md-apercu svg');
            if (!svg) return resolve(null);
            const { width, height } = svg.getBoundingClientRect();
            const copie = svg.cloneNode(true);
            copie.setAttribute('xmlns', 'http://www.w3.org/2000/svg');
            copie.setAttribute('width', width);
            copie.setAttribute('height', height);
            const image = new Image();
            image.onload = () => {
                try {
                    const toile = document.createElement('canvas');
                    toile.width = Math.ceil(width * 2);
                    toile.height = Math.ceil(height * 2);
                    const ctx = toile.getContext('2d');
                    ctx.fillStyle = 'white';
                    ctx.fillRect(0, 0, toile.width, toile.height);
                    ctx.drawImage(image, 0, 0, toile.width, toile.height);
                    resolve(toile.toDataURL('image/png').split(',')[1]);
                } catch (e) {
                    resolve(null);
                }
            };
            image.onerror = () => resolve(null);
            image.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(new XMLSerializer().serializeToString(copie));
        }),
        rendre: (el, texte) => (file = file.then(() => faire(el, texte))),
        vider: el => el.replaceChildren()
    };
})();
