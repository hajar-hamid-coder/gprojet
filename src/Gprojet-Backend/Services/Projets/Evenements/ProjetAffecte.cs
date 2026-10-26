using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Projets.Evenements;

/// <summary>Le projet attend la réponse de l'entité cible (destinataire de la notification : son chef).</summary>
public sealed record ProjetAffecte(Guid ProjetId, Guid AffectationId, Guid EntiteSourceId, Guid EntiteCibleId, Guid ActeurId) : IEvenementDomaine;
