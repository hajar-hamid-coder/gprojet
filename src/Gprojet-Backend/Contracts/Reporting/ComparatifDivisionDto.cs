namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Indicateurs d'une division sur les projets de son sous-arbre ; avancement = moyenne simple ; charges en jours-homme.</summary>
public sealed record ComparatifDivisionDto(
    Guid EntiteId,
    string Libelle,
    int NbProjets,
    int NbEnRetard,
    decimal AvancementMoyenPct,
    decimal EstimeJ,
    decimal ConsommeJ,
    decimal ResteJ,
    decimal EcartJ);
