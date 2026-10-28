namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Dépendance « prédécesseur → successeur » entre deux tâches d'un projet.</summary>
public sealed record DependanceDto(
    Guid Id,
    Guid PredecesseurId,
    Guid SuccesseurId,
    TypeDeLien TypeLien,
    decimal DelaiJ,
    uint Version);
