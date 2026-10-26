using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Projets.Evenements;

/// <summary>L'entité cible a pris le projet en charge : elle en est désormais l'entité porteuse.</summary>
public sealed record AffectationAcceptee(Guid ProjetId, Guid AffectationId, Guid EntiteSourceId, Guid EntiteCibleId, Guid ActeurId) : IEvenementDomaine;
