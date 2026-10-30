using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>
/// Indicateurs d'une sous-entité (division, service) sur les projets de son sous-arbre ; la ligne de l'entité comparée elle-même porte ses
/// projets rattachés directement. Avancement : moyenne simple des projets ; charges en heures.
/// </summary>
public sealed record ComparatifEntite(
    Guid EntiteId,
    string Libelle,
    NiveauEntite Niveau,
    int NbProjets,
    int NbEnRetard,
    decimal AvancementMoyenPct,
    decimal EstimeH,
    decimal ConsommeH,
    decimal ResteH)
{
    public decimal EcartH => ConsommeH - EstimeH;
}
