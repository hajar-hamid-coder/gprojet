// Stockage local du navigateur (favoris, pages récentes) : jamais bloquant, jamais d'erreur remontée à l'écran.
window.gpStockage = {
    lire: cle => { try { return localStorage.getItem(cle); } catch { return null; } },
    ecrire: (cle, valeur) => { try { localStorage.setItem(cle, valeur); } catch { /* stockage bloqué : la liste reste en mémoire pour la session */ } }
};
