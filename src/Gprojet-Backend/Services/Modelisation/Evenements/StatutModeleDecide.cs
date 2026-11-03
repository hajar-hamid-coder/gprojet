using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation.Evenements;

/// <summary>Un modèle soumis a été validé, figé, ou renvoyé en brouillon (avec <paramref name="Motif"/>) ; destinataire : le chef de projet.</summary>
public sealed record StatutModeleDecide(Guid ProjetId, Guid ModeleId, StatutModeleDomaine Cible, string? Motif, Guid ActeurId) : IEvenementDomaine;
