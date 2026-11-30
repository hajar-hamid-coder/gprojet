// PWA : enregistrement du service worker et invitation d'installation (jamais bloquant, aucune erreur remontée à l'écran).
window.gpPwa = (() => {
    let invitation = null;
    let rappel = null;

    const notifier = () => { if (rappel) { rappel.invokeMethodAsync('SurEtat', invitation !== null, navigator.onLine).catch(() => { }); } };

    window.addEventListener('beforeinstallprompt', e => { e.preventDefault(); invitation = e; notifier(); });
    window.addEventListener('appinstalled', () => { invitation = null; notifier(); });
    window.addEventListener('online', notifier);
    window.addEventListener('offline', notifier);

    if ('serviceWorker' in navigator) {
        window.addEventListener('load', () => { navigator.serviceWorker.register('service-worker.js').catch(() => { }); });
    }

    return {
        demarrer: ref => { rappel = ref; notifier(); },
        arreter: () => { rappel = null; },
        installer: async () => {
            const i = invitation;
            invitation = null;
            try { await i.prompt(); await i.userChoice; } catch { /* invitation déjà consommée ou refusée */ }
            notifier();
        }
    };
})();
