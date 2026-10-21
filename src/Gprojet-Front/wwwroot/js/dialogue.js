// Dialogue accessible : focus initial, focus piege (Tab / Maj+Tab), retour du focus a l'element declencheur.
window.gpDialogue = {
    ouvrir: el => {
        const focusables = () => [...el.querySelectorAll('a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])')];
        el._declencheur = document.activeElement;
        el._piege = e => {
            if (e.key !== 'Tab') return;
            const f = focusables();
            if (f.length === 0) { e.preventDefault(); return; }
            const premier = f[0], dernier = f[f.length - 1];
            if (e.shiftKey && document.activeElement === premier) { e.preventDefault(); dernier.focus(); }
            else if (!e.shiftKey && document.activeElement === dernier) { e.preventDefault(); premier.focus(); }
        };
        el.addEventListener('keydown', el._piege);
        (focusables().find(x => x.matches('input, select, textarea')) ?? focusables()[0] ?? el).focus();
    },
    fermer: el => {
        el.removeEventListener('keydown', el._piege);
        el._declencheur?.focus?.();
    }
};
