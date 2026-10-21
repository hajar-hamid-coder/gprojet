namespace Gprojet.Backend.Contracts.Organisation;

public sealed record CreerAgentDto(
    string Matricule, string Nom, string Prenom, string Email, string? Telephone, Guid EntiteId, Guid? FonctionId, decimal CapaciteHebdoH = 40m);
