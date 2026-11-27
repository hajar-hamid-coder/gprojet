using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Une chaîne de règles a atteint la limite de profondeur et a été arrêtée : alerte au chef de projet.</summary>
public sealed record BoucleAutomatisation(Guid ProjetId, Guid RegleId, Guid TicketId, Guid? ChefProjetId) : IEvenementDomaine;
