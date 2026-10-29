namespace Gprojet.Backend.Common;

/// <summary>Tâche non terminée d'un responsable : reste à faire en heures (&gt; 0) et dates prévues (l'une ou l'autre peut manquer).</summary>
public sealed record TachePlanCharge(Guid ResponsableId, DateOnly? Debut, DateOnly? Fin, decimal ResteH);
