using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Projets.Evenements;

/// <summary>L'entité cible a renvoyé le projet à l'entité source, avec un motif.</summary>
public sealed record AffectationRenvoyee(Guid ProjetId, Guid AffectationId, Guid EntiteSourceId, Guid EntiteCibleId, Guid ActeurId, string Motif) : IEvenementDomaine;
