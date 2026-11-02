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
        rendre: (el, texte) => (file = file.then(() => faire(el, texte))),
        vider: el => el.replaceChildren()
    };
})();
