using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>
/// Tableau de bord du Directeur : charges en jours-homme, répartitions (seules les valeurs présentes figurent), comparatif des divisions et
/// listes d'alerte (projets non affectés = affectations en attente de réponse).
/// </summary>
public sealed record TableauDeBordDirecteurDto(
    DateOnly Date,
    int NbProjets,
    IReadOnlyDictionary<StatutDeProjet, int> ParStatut,
    IReadOnlyDictionary<MeteoProjet, int> ParMeteo,
    IReadOnlyList<ComparatifDivisionDto> Divisions,
    IReadOnlyList<ProjetNonAffecteDto> NonAffectes,
    IReadOnlyList<ProjetEnRetardDto> Retards,
    IReadOnlyList<ValidationAttendueDto> Validations,
    IReadOnlyList<JalonProcheDto> Jalons,
    IReadOnlyList<RisqueCritiqueDto> Risques,
    IReadOnlyList<ElementFilArianeDto>? Fil = null);
