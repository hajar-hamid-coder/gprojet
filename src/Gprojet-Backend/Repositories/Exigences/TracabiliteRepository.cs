using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class TracabiliteRepository(GpDbContext db) : ITracabiliteRepository
{
    private const int LibelleMax = 200;

    public async Task<DonneesTracabilite> ChargerAsync(Guid projetId, int plafond, CancellationToken ct = default)
    {
        var exigences = await db.Set<Exigence>().AsNoTracking()
            .Where(e => e.ProjetId == projetId && e.EstCourante)
            .OrderBy(e => e.Numero).Take(plafond + 1)
            .Select(e => new ExigenceTracee(e.Id, e.Numero, e.Titre, e.TypeExigence, e.Statut))
            .ToListAsync(ct);

        var ecrans = await db.Set<Ecran>().AsNoTracking()
            .Where(e => e.ProjetId == projetId)
            .OrderBy(e => e.Numero).Take(plafond + 1)
            .Select(e => new
            {
                e.Id,
                e.Numero,
                e.Nom,
                // Entité d'un autre projet (incohérence) : ignorée, jamais exposée.
                Entite = e.Entite != null && e.Entite.Module.Modele.ProjetId == projetId ? new { e.Entite.Id, e.Entite.NomTechnique, e.Entite.Nom } : null,
            })
            .ToListAsync(ct);

        // Une cible d'un autre projet ou supprimée (filtre global) ne satisfait aucune branche : le lien n'est jamais lu.
        var liens = await db.Set<LienTracabilite>().AsNoTracking()
            .Where(l => l.Exigence.ProjetId == projetId && l.Exigence.EstCourante)
            .Where(l => (l.EcranId != null && l.Ecran!.ProjetId == projetId)
                     || (l.TicketId != null && l.Ticket!.ProjetId == projetId)
                     || (l.EntiteId != null && l.Entite!.Module.Modele.ProjetId == projetId)
                     || (l.RegleGestionId != null && l.RegleGestion!.ProjetId == projetId))
            .Select(l => new
            {
                l.ExigenceId,
                l.EcranId,
                EcranNumero = (int?)l.Ecran!.Numero,
                EcranNom = l.Ecran!.Nom,
                l.TicketId,
                TicketNumero = l.Ticket!.Numero,
                TicketTitre = l.Ticket!.Titre,
                l.EntiteId,
                EntiteNomTechnique = l.Entite!.NomTechnique,
                EntiteNom = l.Entite!.Nom,
                l.RegleGestionId,
                RegleNumero = (int?)l.RegleGestion!.Numero,
                RegleTitre = l.RegleGestion!.Titre,
            })
            .ToListAsync(ct);

        var resultat = liens.Select(l =>
            l.EcranId is { } ecran ? new LienTrace(l.ExigenceId, TypeLienTracabilite.Ecran, ecran, $"ECR-{l.EcranNumero:D3}", l.EcranNom)
            : l.TicketId is { } ticket ? new LienTrace(l.ExigenceId, TypeLienTracabilite.Ticket, ticket, l.TicketNumero, l.TicketTitre)
            : l.EntiteId is { } entite ? new LienTrace(l.ExigenceId, TypeLienTracabilite.Entite, entite, l.EntiteNomTechnique, l.EntiteNom)
            : new LienTrace(l.ExigenceId, TypeLienTracabilite.RegleGestion, l.RegleGestionId, $"RG-{l.RegleNumero:D3}", l.RegleTitre))
            .ToList();

        var tickets = resultat.Where(l => l.Type == TypeLienTracabilite.Ticket).Select(l => l.CibleId!.Value).Distinct().ToArray();
        if (tickets.Length > 0)
        {
            var commentaires = await db.Set<Commentaire>().AsNoTracking()
                .Where(c => c.TypeCible == TypeCibleCommentaire.Ticket && tickets.Contains(c.CibleId) && c.Contenu.Contains(MarqueGitlab.Prefixe))
                .OrderBy(c => c.CreeLe).ThenBy(c => c.Id)
                .Select(c => new { c.CibleId, c.Contenu })
                .ToListAsync(ct);
            var mergeRequests = commentaires
                .SelectMany(c => MarqueGitlab.MergeRequests(c.Contenu).Select(r => (c.CibleId, Reference: r, Libelle: Libelle(c.Contenu))))
                .ToLookup(m => m.CibleId);
            resultat.AddRange(resultat.Where(l => l.Type == TypeLienTracabilite.Ticket).ToList()
                .SelectMany(l => mergeRequests[l.CibleId!.Value].Select(m => (l.ExigenceId, m.Reference, m.Libelle)))
                .DistinctBy(m => (m.ExigenceId, m.Reference))
                .Select(m => new LienTrace(m.ExigenceId, TypeLienTracabilite.MergeRequest, null, m.Reference, m.Libelle)));
        }

        return new DonneesTracabilite(
            exigences,
            [.. ecrans.Select(e => new EcranTrace(e.Id, e.Numero, e.Nom, e.Entite?.Id, e.Entite?.NomTechnique, e.Entite?.Nom))],
            resultat);
    }

    /// <summary>Première ligne du commentaire (libellé posé par le webhook), bornée.</summary>
    private static string Libelle(string contenu)
    {
        var ligne = contenu.Split('\n', 2)[0].Trim();
        return ligne.Length <= LibelleMax ? ligne : ligne[..LibelleMax];
    }
}
