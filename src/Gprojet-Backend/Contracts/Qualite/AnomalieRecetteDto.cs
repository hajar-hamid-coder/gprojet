namespace Gprojet.Backend.Contracts.Qualite;

public sealed record AnomalieRecetteDto(ExecutionTestDto Execution, Guid TicketId, string NumeroTicket);
