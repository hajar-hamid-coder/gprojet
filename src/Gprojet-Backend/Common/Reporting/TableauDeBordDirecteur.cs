namespace Gprojet.Backend.Common.Reporting;

/// <summary>
/// Indicateurs du Directeur sur son périmètre à <paramref name="Date"/> ; <paramref name="Divisions"/> = comparatif de sa direction (charges en
/// heures, converties en jours-homme par <paramref name="HeuresParJour"/>). Projets non affectés = affectations encore en attente de réponse.
/// </summary>
public sealed record TableauDeBordDirecteur(
    DateOnly Date,
    decimal HeuresParJour,
    SynthesePortefeuille Synthese,
    IReadOnlyList<ComparatifEntite> Divisions,
    IReadOnlyList<AffectationEnAttente> NonAffectes,
    IReadOnlyList<ProjetReporting> Retards,
    IReadOnlyList<ValidationEnAttente> Validations,
    IReadOnlyList<JalonAEcheance> Jalons,
    IReadOnlyList<RisqueCritique> Risques,
    IReadOnlyList<ElementFil>? Fil = null);
