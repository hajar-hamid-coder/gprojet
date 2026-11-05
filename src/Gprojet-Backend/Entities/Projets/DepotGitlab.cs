namespace Gprojet.Backend.Entities.Projets;

/// <summary>Table projet.depot_gitlab : dépôt GitLab lié à un projet (un par type), avec le groupe GitLab du projet.</summary>
public class DepotGitlab : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public TypeDepotGitlab TypeDepot { get; set; }

    public long GroupeGitlabId { get; set; }

    public long DepotGitlabId { get; set; }

    public string Chemin { get; set; } = null!;

    public string UrlWeb { get; set; } = null!;

    public Projet Projet { get; set; } = null!;
}
