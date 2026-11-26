using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Wiki;

/// <summary>Table wiki.version_page_wiki : état figé d'une page (titre, contenu) à un numéro de version, jamais modifié.</summary>
public class VersionPageWiki : EntiteAuditable
{
    public Guid PageId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string Contenu { get; set; } = null!;

    public string? Commentaire { get; set; }

    public Guid? AuteurId { get; set; }

    public PageWiki Page { get; set; } = null!;

    public Agent? Auteur { get; set; }
}
