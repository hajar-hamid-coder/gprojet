using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Projet en cours du périmètre sans aucun membre actif à la date de référence.</summary>
public sealed record EquipeAConstituer(Guid ProjetId, string ProjetCode, string ProjetIntitule, Priorite Priorite, DateOnly? DateFinPrevue);
