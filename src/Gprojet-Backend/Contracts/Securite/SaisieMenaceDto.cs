namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Création ou modification d'une menace ; le diagramme doit être un diagramme du projet, <c>ElementCible</c> nomme le composant ou le flux visé.</summary>
public sealed record SaisieMenaceDto(
    string Titre,
    string? Description,
    CategorieDeStride CategorieStride,
    string? ElementCible,
    Guid? DiagrammeId,
    short? Probabilite,
    short? Impact,
    string? ContreMesure,
    StatutDeMenace Statut);
