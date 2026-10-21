namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="AgentId">Agent concerné ; absent = l'utilisateur courant. Un chef peut déclarer pour un agent de son périmètre.</param>
public sealed record DeclarerAbsenceDto(
    Guid? AgentId,
    DateOnly DateDebut,
    DateOnly DateFin,
    TypeAbsenceDto Type,
    bool DemiJournee,
    string? Commentaire);
