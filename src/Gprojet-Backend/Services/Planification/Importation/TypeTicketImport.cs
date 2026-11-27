using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>Type de ticket actif et statuts de son workflow.</summary>
public sealed record TypeTicketImport(Guid Id, IReadOnlyList<StatutWorkflow> Statuts);
