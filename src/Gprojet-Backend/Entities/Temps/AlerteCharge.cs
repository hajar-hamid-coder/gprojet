using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Temps;

/// <summary>Table temps.alerte_charge (H-120) : alerte de charge consommée déjà émise pour un projet, une phase ou une tâche.</summary>
public class AlerteCharge : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public TypeElementCharge TypeElement { get; set; }

    /// <summary>Id du projet, de la phase ou de la tâche selon <see cref="TypeElement"/> (polymorphe, sans clé étrangère).</summary>
    public Guid ElementId { get; set; }

    public Projet Projet { get; set; } = null!;
}
