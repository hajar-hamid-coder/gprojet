namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Ligne de la matrice : une exigence courante et ses maillons regroupés par type (cas d'utilisation et tests : non disponibles, sans liste).</summary>
public sealed record LigneTracabiliteDto(
    Guid ExigenceId,
    int Numero,
    string Titre,
    TypeDeExigence TypeExigence,
    StatutDeExigence Statut,
    StatutDeCouverture Couverture,
    IReadOnlyList<ElementTraceDto> Ecrans,
    IReadOnlyList<ElementTraceDto> Entites,
    IReadOnlyList<ElementTraceDto> Tickets,
    IReadOnlyList<ElementTraceDto> MergeRequests,
    IReadOnlyList<ElementTraceDto> ReglesGestion)
{
    public string Code => $"EXG-{Numero:D3}";
}
