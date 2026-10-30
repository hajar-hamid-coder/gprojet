using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Projet en cours sans membre actif : l'équipe reste à constituer.</summary>
public sealed record EquipeAConstituerDto(Guid ProjetId, string ProjetCode, string ProjetIntitule, PrioriteProjet Priorite, DateOnly? DateFinPrevue);
