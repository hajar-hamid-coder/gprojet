namespace Gprojet.Backend.Common.Reporting;

/// <summary>Affectation active EN_ATTENTE d'un projet visible, adressée à une entité du périmètre ; attente en jours calendaires.</summary>
public sealed record AffectationEnAttente(
    Guid AffectationId,
    Guid ProjetId,
    string ProjetCode,
    string ProjetIntitule,
    Guid EntiteCibleId,
    string EntiteCible,
    DateTimeOffset DateAffectation,
    int JoursDAttente);
