using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Deploiement;

/// <summary>Table deploiement.environnement : environnement d'un projet (un par type). Aucun secret n'y est stocké.</summary>
public class Environnement : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public TypeEnvironnement TypeEnvironnement { get; set; }

    public string Nom { get; set; } = null!;

    public string? Url { get; set; }

    public string? Serveurs { get; set; }

    public Guid? ResponsableId { get; set; }

    public Projet Projet { get; set; } = null!;

    public Agent? Responsable { get; set; }
}
