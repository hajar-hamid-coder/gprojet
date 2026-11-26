namespace Gprojet.Backend.Contracts.Qualite;

public sealed record ExecutionTestDto(
    Guid Id,
    Guid CampagneId,
    Guid CasTestId,
    StatutDExecutionTest Statut,
    SourceDExecutionTest Source,
    Guid? ExecuteurId,
    DateTimeOffset? ExecuteLe,
    int? DureeMs,
    short? EtapeEnEchec,
    string? Commentaire,
    Guid? TicketId);
