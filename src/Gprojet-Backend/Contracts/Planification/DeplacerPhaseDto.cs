namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Nouvelle position (1..n) de la phase ; une valeur trop grande place la phase en dernier.</summary>
public sealed record DeplacerPhaseDto(short Ordre);
