using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Services.Temps.Evenements;

/// <summary>
/// La charge consommée d'un projet, d'une phase ou d'une tâche atteint le seuil <c>alerte.seuil_charge_consommee_pct</c> (H-120).
/// Émis une seule fois par franchissement (voir <c>temps.alerte_charge</c>). Destinataires : le chef de projet et le chef de l'entité
/// détentrice du projet (null si absents), jamais un agent extérieur au projet.
/// </summary>
public sealed record AlerteChargeConsommee(
    Guid ProjetId,
    string ProjetCode,
    TypeElementCharge TypeElement,
    Guid ElementId,
    string Libelle,
    decimal EstimeJ,
    decimal ConsommeJ,
    decimal PctConsomme,
    decimal SeuilPct,
    Guid? ChefProjetId,
    Guid? ResponsableEntiteId) : IEvenementDomaine;
