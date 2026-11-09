using System.Collections.Concurrent;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Deploiement;

/// <summary>
/// Dernière sonde de chaque environnement, en mémoire (singleton) : aucune table, l'état est perdu au redémarrage et refait par la sonde périodique
/// (shortcut : à persister, ou à partager entre instances, si le backend passe en plusieurs réplicas). Une entrée n'est valable que pour l'URL sondée.
/// </summary>
public sealed class EtatSanteEnvironnements
{
    private readonly ConcurrentDictionary<Guid, (string Url, ResultatSonde Resultat)> _etats = new();

    public void Enregistrer(Guid environnementId, string url, ResultatSonde resultat) => _etats[environnementId] = (url, resultat);

    /// <summary>Dernière sonde de l'environnement, ou null si aucune (ou si l'URL a changé depuis).</summary>
    public ResultatSonde? Lire(Guid environnementId, string? url) =>
        _etats.TryGetValue(environnementId, out var e) && e.Url == url ? e.Resultat : null;
}
