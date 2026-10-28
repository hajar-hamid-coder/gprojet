using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>Niveau décidé et, si le circuit continue, niveau suivant ouvert dans le même tour.</summary>
public sealed record ResultatDecisionPhase(ValidationPhase Decidee, ValidationPhase? Suivante);
