namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="Version">Jeton de concurrence (xmin) à renvoyer à chaque modification.</param>
public sealed record AgentDto(
    Guid Id,
    string Matricule,
    string Nom,
    string Prenom,
    string Email,
    string? Telephone,
    Guid EntiteId,
    string EntiteCode,
    Guid? FonctionId,
    string? FonctionLibelle,
    decimal CapaciteHebdoH,
    bool Actif,
    IReadOnlyList<AgentCompetenceDto> Competences,
    uint Version);
