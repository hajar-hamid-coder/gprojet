namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Nouvelle position (1..n) du ticket dans sa tâche ; trop grande = en dernier.</summary>
public sealed record DeplacerTicketDto(int Rang);
