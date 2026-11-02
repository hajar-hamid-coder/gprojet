using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Contracts.Planification;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Diagramme documentaire et tickets du projet (cibles possibles des liens).</summary>
public sealed record VueDiagrammeTexte(DiagrammeDto Diagramme, IReadOnlyList<TicketDto> Tickets);
