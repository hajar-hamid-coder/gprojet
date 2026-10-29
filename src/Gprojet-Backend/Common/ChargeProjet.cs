namespace Gprojet.Backend.Common;

/// <summary>
/// Données brutes de la synthèse de charge d'un projet. <paramref name="DateDebut"/> : début réel, sinon prévu.
/// <paramref name="ConsommeH"/> : toutes les heures validées du projet, y compris celles qui ne sont rattachées à aucune tâche.
/// </summary>
public sealed record ChargeProjet(
    Guid Id,
    string Libelle,
    DateOnly? DateDebut,
    decimal ConsommeH,
    IReadOnlyList<ChargeElement> Phases,
    IReadOnlyList<ChargeElement> Taches);
