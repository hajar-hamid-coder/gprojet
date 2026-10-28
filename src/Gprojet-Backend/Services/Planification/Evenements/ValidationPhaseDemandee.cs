using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Une phase attend la décision du niveau <paramref name="OrdreNiveau"/> (soumission, ou approbation du niveau précédent).</summary>
public sealed record ValidationPhaseDemandee(Guid ProjetId, Guid PhaseId, short Tour, short OrdreNiveau, Guid ValideurId, Guid ActeurId) : IEvenementDomaine;
