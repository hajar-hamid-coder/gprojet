namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Ligne du journal d'exécution : règle, ticket, rang dans la chaîne (<see cref="Profondeur"/>, 0 = déclenchée par un agent ou le contrôle quotidien), résultat et motif.</summary>
public sealed record ExecutionAutomatisationDto(Guid Id, Guid RegleId, Guid TicketId, DateTimeOffset DateExecution, int Profondeur, ResultatDeRegle Resultat, string? Detail);
