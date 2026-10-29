namespace Gprojet.Front.Models.Planification;

/// <summary>Nouvelles dates prévues demandées pour une tâche (barre déplacée ou étirée dans le Gantt, ou saisie dans le tableau).</summary>
public sealed record DeplacementTache(Guid TacheId, DateOnly Debut, DateOnly Fin);
