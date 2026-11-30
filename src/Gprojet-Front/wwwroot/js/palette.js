// Palette de commandes : Ctrl+K ouvre la palette, « ? » ouvre l'aide des raccourcis (hors champ de saisie et hors dialogue).
// Les deux passent par un clic sur le bouton de la barre haute : le layout .NET reste le seul propriétaire de l'état.
window.gpPalette = {
    // Les flèches ne doivent pas déplacer le curseur du champ : elles pilotent la liste.
    garder: el => el.addEventListener('keydown', e => {
        if ((e.key === 'ArrowDown' || e.key === 'ArrowUp') && e.target.matches?.('input')) e.preventDefault();
    }),
    defiler: id => document.getElementById(id)?.scrollIntoView({ block: 'nearest' })
};
document.addEventListener('keydown', e => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        if (!document.querySelector('.palette')) document.getElementById('recherche-globale')?.click();
    } else if (e.key === '?' && !e.ctrlKey && !e.metaKey && !e.altKey
        && !e.target.closest?.('input, textarea, select, [contenteditable="true"]') && !document.querySelector('[role="dialog"]')) {
        e.preventDefault();
        document.getElementById('bouton-raccourcis')?.click();
    }
});
