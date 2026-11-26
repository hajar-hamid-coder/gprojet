namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Menace STRIDE sur un élément d'un diagramme d'architecture, avec son risque (probabilité x impact, 1 à 25) ; <c>Score</c> et <c>Niveau</c> sont absents tant que probabilité ou impact manque.</summary>
public sealed record MenaceDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    string Titre,
    string? Description,
    CategorieDeStride CategorieStride,
    string? ElementCible,
    Guid? DiagrammeId,
    short? Probabilite,
    short? Impact,
    string? ContreMesure,
    StatutDeMenace Statut)
{
    public int? Score { get; init; }

    public NiveauDeRisque? Niveau { get; init; }
}
