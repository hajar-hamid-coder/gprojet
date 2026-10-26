using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Entité au nom de laquelle l'utilisateur courant peut créer un projet.</summary>
public sealed record EntiteCreationDto(Guid Id, string Code, string Libelle, NiveauOrganigramme Niveau);
