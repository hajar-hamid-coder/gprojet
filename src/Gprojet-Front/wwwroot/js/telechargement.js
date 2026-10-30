// Enregistre un fichier recu de l'API (octets en base64) via un lien temporaire.
window.gpTelecharger = (nom, type, base64) => {
    const octets = Uint8Array.from(atob(base64), c => c.charCodeAt(0));
    const url = URL.createObjectURL(new Blob([octets], { type }));
    const a = document.createElement('a');
    a.href = url;
    a.download = nom;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
};
