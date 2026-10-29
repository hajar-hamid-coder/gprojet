namespace Gprojet.Front.Models.Temps;

/// <summary>Tâche ou ticket imputable ; <see cref="Cle"/> est la valeur du sélecteur.</summary>
public sealed record CibleSaisie(string Cle, string Libelle, Guid TacheId, Guid? TicketId);
