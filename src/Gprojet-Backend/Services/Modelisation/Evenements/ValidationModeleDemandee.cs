using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Modelisation.Evenements;

/// <summary>Un modèle est soumis à validation ; destinataires : <paramref name="ValideurIds"/> (chef de projet et architectes du projet).</summary>
public sealed record ValidationModeleDemandee(Guid ProjetId, Guid ModeleId, IReadOnlyList<Guid> ValideurIds, Guid ActeurId) : IEvenementDomaine;
