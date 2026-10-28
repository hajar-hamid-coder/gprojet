namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Dépendance entre deux tâches du même projet. <see cref="DelaiJ"/> en jours (négatif = avance), exploité par l'ordonnancement.
/// <see cref="Version"/> exigée en modification.
/// </summary>
public sealed record SaisieDependanceDto(
    Guid PredecesseurId,
    Guid SuccesseurId,
    TypeDeLien TypeLien = TypeDeLien.FinDebut,
    decimal DelaiJ = 0,
    uint Version = 0);
