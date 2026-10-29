using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Règles de saisie du temps (pas de commit : le cas d'usage le gère, sous le verrou de la feuille). Refus : 422 sauf tâche ou ticket
/// hors périmètre (404). Feuille modifiable = BROUILLON ou REJETEE.
/// </summary>
public interface ISaisieTempsService
{
    /// <summary>Feuille BROUILLON de la semaine (<paramref name="semaine"/> = lundi), ajoutée au contexte.</summary>
    FeuilleTemps CreerFeuille(Guid agentId, DateOnly semaine);

    Task AjouterAsync(FeuilleTemps feuille, SaisieTemps saisie, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Remplace les champs de <paramref name="existante"/> (sa feuille est chargée) par ceux de <paramref name="saisie"/> après contrôle.</summary>
    Task ModifierAsync(SaisieTemps existante, SaisieTemps saisie, Perimetre perimetre, CancellationToken ct = default);

    void Supprimer(SaisieTemps existante);
}
