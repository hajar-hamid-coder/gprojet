namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Démarrage depuis un ticket ; la tâche et le projet sont déduits. Sans catégorie, la catégorie de projet par défaut s'applique.</summary>
public sealed record DemarrerChronometreDto(Guid TicketId, Guid? CategorieId);
