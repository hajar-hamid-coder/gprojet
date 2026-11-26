using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Wiki;

/// <summary>Table wiki.page_wiki : page Markdown d'un projet, rangée dans une arborescence ; porte l'état de sa version courante.</summary>
public class PageWiki : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public Guid? ParentId { get; set; }

    public string Titre { get; set; } = null!;

    public string Contenu { get; set; } = "";

    public int Ordre { get; set; }

    public int NumeroVersion { get; set; } = 1;

    public Projet Projet { get; set; } = null!;

    public PageWiki? Parent { get; set; }
}
