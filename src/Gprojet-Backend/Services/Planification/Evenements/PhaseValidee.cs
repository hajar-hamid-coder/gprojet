using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Le dernier niveau du circuit a approuvé : la phase est VALIDEE.</summary>
public sealed record PhaseValidee(Guid ProjetId, Guid PhaseId, short Tour, Guid ActeurId) : IEvenementDomaine;
