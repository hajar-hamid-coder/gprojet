using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Wiki;
using Gprojet.Backend.Repositories.Wiki;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Wiki;

public sealed class WikiService(IWikiRepository wiki, ISuiviProjetService suivi) : IWikiService
{
    public async Task CreerAsync(Projet projet, PageWiki saisie, string? commentaire, string? modeleCode, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (saisie.ParentId is { } parentId && await wiki.ObtenirPageAsync(projet.Id, parentId, ct) is null)
        {
            throw new IntrouvableException("Page parente introuvable.");
        }

        var contenu = saisie.Contenu;
        if (string.IsNullOrWhiteSpace(contenu) && modeleCode is not null)
        {
            contenu = (CatalogueModelesWiki.Trouver(modeleCode) ?? throw new IntrouvableException("Modèle de page introuvable.")).Contenu;
        }

        saisie.ProjetId = projet.Id;
        saisie.Contenu = contenu ?? "";
        saisie.NumeroVersion = 1;
        wiki.Ajouter(saisie);
        wiki.Ajouter(Figer(saisie, commentaire, acteurId));
    }

    public async Task ModifierAsync(Projet projet, PageWiki existante, PageWiki saisie, string? commentaire, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (saisie.ParentId != existante.ParentId)
        {
            await ExigerParentValideAsync(projet.Id, existante.Id, saisie.ParentId, ct);
        }

        existante.ParentId = saisie.ParentId;
        existante.Ordre = saisie.Ordre;
        var contenu = saisie.Contenu ?? "";
        if (saisie.Titre != existante.Titre || contenu != existante.Contenu)
        {
            existante.Titre = saisie.Titre;
            existante.Contenu = contenu;
            existante.NumeroVersion++;
            wiki.Ajouter(Figer(existante, commentaire, acteurId));
        }
    }

    public async Task RestaurerAsync(Projet projet, PageWiki page, int numero, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ancienne = await wiki.ObtenirVersionAsync(page.Id, numero, ct) ?? throw new IntrouvableException("Version introuvable.");
        page.Titre = ancienne.Titre;
        page.Contenu = ancienne.Contenu;
        page.NumeroVersion++;
        wiki.Ajouter(Figer(page, $"Restauration de la version {numero}", acteurId));
    }

    public async Task SupprimerAsync(Projet projet, PageWiki page, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (await wiki.ADesEnfantsAsync(page.Id, ct))
        {
            throw new ConflitException("Supprimer ou déplacer d'abord les sous-pages.");
        }

        wiki.Supprimer(page);
    }

    public async Task<IReadOnlyList<LienWiki>> ResoudreLiensAsync(string contenu, Perimetre perimetre, CancellationToken ct = default)
    {
        var numeros = LiensWiki.NumerosTickets(contenu);
        var titres = await wiki.TitresTicketsVisiblesAsync(numeros, perimetre, ct);
        return [.. numeros.Select(n => new LienWiki("ticket", n, titres.GetValueOrDefault(n)))];
    }

    private async Task ExigerParentValideAsync(Guid projetId, Guid pageId, Guid? parentId, CancellationToken ct)
    {
        if (parentId is null)
        {
            return;
        }

        var parents = (await wiki.ListerPagesAsync(projetId, ct)).ToDictionary(p => p.Id, p => p.ParentId);
        if (!parents.ContainsKey(parentId.Value))
        {
            throw new IntrouvableException("Page parente introuvable.");
        }

        for (Guid? courant = parentId; courant is { } id; courant = parents.GetValueOrDefault(id))
        {
            if (id == pageId)
            {
                throw new RegleMetierException("Une page ne peut pas être placée sous elle-même ou sous une de ses sous-pages.");
            }
        }
    }

    private static VersionPageWiki Figer(PageWiki page, string? commentaire, Guid acteurId) => new()
    {
        PageId = page.Id,
        Numero = page.NumeroVersion,
        Titre = page.Titre,
        Contenu = page.Contenu,
        Commentaire = commentaire,
        AuteurId = acteurId,
    };
}
