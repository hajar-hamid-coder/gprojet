using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Projets.Evenements;

/// <summary>L'émetteur a retiré le projet à l'ancienne cible pour l'affecter à une autre sous-entité, avec un motif.</summary>
public sealed record ProjetReaffecte(
    Guid ProjetId,
    Guid AncienneAffectationId,
    Guid NouvelleAffectationId,
    Guid EntiteSourceId,
    Guid AncienneCibleId,
    Guid NouvelleCibleId,
    Guid ActeurId,
    string Motif) : IEvenementDomaine;
