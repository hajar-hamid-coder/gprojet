namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Le matricule et l'entité ne changent pas ici (l'entité change par mutation).</summary>
public sealed record ModifierAgentDto(string Nom, string Prenom, string Email, string? Telephone, Guid? FonctionId, decimal CapaciteHebdoH, uint Version);
