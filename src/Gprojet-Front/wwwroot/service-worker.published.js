// Service worker publié (PWA). SÉCURITÉ : seules les ressources STATIQUES de l'application (liste du manifeste de publication)
// sont mises en cache. Aucune réponse d'API, de BFF, de SignalR ni de jeton n'est jamais stockée : rien d'un utilisateur ne peut
// donc être servi à un autre ou après déconnexion. Hors ligne, les pages s'ouvrent (coquille de l'application) mais sans données.
self.importScripts('./service-worker-assets.js');

const PREFIXE_CACHE = 'gp-statique-';
const NOM_CACHE = PREFIXE_CACHE + self.assetsManifest.version;
const A_METTRE_EN_CACHE = [/\.dll$/, /\.pdb$/, /\.wasm$/, /\.html$/, /\.js$/, /\.json$/, /\.css$/, /\.woff2?$/, /\.png$/, /\.jpe?g$/, /\.gif$/, /\.ico$/, /\.svg$/, /\.blat$/, /\.dat$/, /\.webmanifest$/];
const A_EXCLURE = [/^service-worker\.js$/];
// Jamais servis ni stockés par le service worker : API, authentification (BFF), temps réel, points techniques.
const CHEMINS_DYNAMIQUES = /^\/(api|bff|hubs|health|openapi|scalar)(\/|$)/;

self.addEventListener('install', evenement => evenement.waitUntil(installer()));
self.addEventListener('activate', evenement => evenement.waitUntil(activer()));
self.addEventListener('fetch', evenement => {
    const reponse = repondre(evenement.request);
    if (reponse) {
        evenement.respondWith(reponse);
    }
});

async function installer() {
    const ressources = self.assetsManifest.assets
        .filter(a => A_METTRE_EN_CACHE.some(m => m.test(a.url)) && !A_EXCLURE.some(m => m.test(a.url)))
        .map(a => new Request(a.url, { integrity: a.hash, cache: 'no-cache' }));
    await caches.open(NOM_CACHE).then(cache => cache.addAll(ressources));
}

// Anciennes versions supprimées : le cache ne grossit pas et une ressource obsolète ne survit pas à une mise à jour.
async function activer() {
    const noms = await caches.keys();
    await Promise.all(noms.filter(n => n.startsWith(PREFIXE_CACHE) && n !== NOM_CACHE).map(n => caches.delete(n)));
}

// null = le navigateur traite la requête normalement (réseau). Seuls les GET du même domaine hors chemins dynamiques sont concernés.
function repondre(requete) {
    const url = new URL(requete.url);
    if (requete.method !== 'GET' || url.origin !== self.location.origin || CHEMINS_DYNAMIQUES.test(url.pathname)) {
        return null;
    }

    // Navigation : coquille de l'application (index.html), le routage Blazor affiche la page demandée.
    const demande = requete.mode === 'navigate' ? 'index.html' : requete;
    return caches.open(NOM_CACHE).then(cache => cache.match(demande)).then(en_cache => en_cache || fetch(requete));
}
