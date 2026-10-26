using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Projets.Evenements;

/// <summary>L'émetteur a retiré une affectation encore en attente : le projet revient à l'entité source.</summary>
public sealed record AffectationAnnulee(Guid ProjetId, Guid AffectationId, Guid EntiteSourceId, Guid EntiteCibleId, Guid ActeurId) : IEvenementDomaine;
