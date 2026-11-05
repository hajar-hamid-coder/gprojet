using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class AgentRepository(GpDbContext db) : RepositoryBase<Agent>(db), IAgentRepository
{
    public Task<Agent?> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<Agent>().Include(a => a.Entite).Include(a => a.Fonction).Include(a => a.AgentCompetences).ThenInclude(c => c.Competence)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<PageResultat<Agent>> RechercherAsync(Perimetre perimetre, RechercheAgents criteres, PageRequete page, CancellationToken ct = default)
    {
        var requete = Db.Set<Agent>().AsNoTracking().DansPerimetre(perimetre);
        if (!string.IsNullOrWhiteSpace(criteres.Nom))
        {
            var motif = Motif(criteres.Nom);
            requete = requete.Where(a => EF.Functions.ILike(a.Nom + " " + a.Prenom, motif) || EF.Functions.ILike(a.Prenom + " " + a.Nom, motif));
        }

        if (!string.IsNullOrWhiteSpace(criteres.Matricule))
        {
            var motif = Motif(criteres.Matricule);
            requete = requete.Where(a => EF.Functions.ILike(a.Matricule, motif));
        }

        if (criteres.EntiteId is { } entiteId)
        {
            var racine = await Db.Set<EntiteOrganisationnelle>().Where(e => e.Id == entiteId).Select(e => e.Chemin).FirstOrDefaultAsync(ct);
            if (racine is null)
            {
                return new PageResultat<Agent>([], 0, page.Page, page.Taille);
            }

            requete = requete.Where(a => ((LTree)a.Entite.Chemin).IsDescendantOf(new LTree(racine)));
        }

        if (criteres.CompetenceId is { } competenceId)
        {
            var niveauMin = criteres.NiveauMin ?? 1;
            requete = requete.Where(a => a.AgentCompetences.Any(c => c.CompetenceId == competenceId && c.Niveau >= niveauMin));
        }

        var total = await requete.CountAsync(ct);
        var elements = await requete.Include(a => a.Entite).Include(a => a.Fonction).Include(a => a.AgentCompetences).ThenInclude(c => c.Competence)
            .OrderBy(a => a.Nom).ThenBy(a => a.Prenom).ThenBy(a => a.Id)
            .Skip(page.Decalage).Take(page.Taille).ToListAsync(ct);
        return new PageResultat<Agent>(elements, total, page.Page, page.Taille);
    }

    public Task<Agent?> ObtenirActifParMatriculeAsync(string matricule, CancellationToken ct = default) =>
        Db.Set<Agent>().AsNoTracking().FirstOrDefaultAsync(a => a.Matricule == matricule && a.Actif, ct);

    public Task<Agent?> ObtenirActifParEmailAsync(string email, CancellationToken ct = default)
    {
        var exact = Echapper(email.Trim());
        return Db.Set<Agent>().AsNoTracking().FirstOrDefaultAsync(a => EF.Functions.ILike(a.Email, exact) && a.Actif, ct);
    }

    public Task<bool> MatriculeExisteAsync(string matricule, CancellationToken ct = default) =>
        Db.Set<Agent>().AnyAsync(a => a.Matricule == matricule, ct);

    public Task<bool> EmailExisteAsync(string email, Guid? sauf, CancellationToken ct = default)
    {
        var exact = Echapper(email.Trim()); // ILIKE sans joker = égalité insensible à la casse, comme l'index lower(email)
        return Db.Set<Agent>().AnyAsync(a => EF.Functions.ILike(a.Email, exact) && a.Id != sauf, ct);
    }

    public Task<Fonction?> ObtenirFonctionAsync(Guid fonctionId, CancellationToken ct = default) =>
        Db.Set<Fonction>().FirstOrDefaultAsync(f => f.Id == fonctionId, ct);

    public Task<Rattachement?> ObtenirRattachementOuvertAsync(Guid agentId, CancellationToken ct = default) =>
        Db.Set<Rattachement>().FirstOrDefaultAsync(r => r.AgentId == agentId && r.DateFin == null, ct);

    public async Task<IReadOnlyList<Rattachement>> ListerRattachementsAsync(Guid agentId, CancellationToken ct = default) =>
        await Db.Set<Rattachement>().AsNoTracking().Include(r => r.Entite).Where(r => r.AgentId == agentId)
            .OrderByDescending(r => r.DateDebut).ThenByDescending(r => r.Id).ToListAsync(ct);

    public void Ajouter(Rattachement rattachement) => Db.Set<Rattachement>().Add(rattachement);

    public void Ajouter(AgentCompetence competence) => Db.Set<AgentCompetence>().Add(competence);

    public void Supprimer(AgentCompetence competence) => Db.Set<AgentCompetence>().Remove(competence);

    public void AppliquerVersionAttendue(Agent agent, uint version) =>
        Db.Entry(agent).Property(e => e.VersionLigne).OriginalValue = version;

    private static string Motif(string saisie) => "%" + Echapper(saisie.Trim()) + "%";

    // \ % _ échappés pour ILIKE : la saisie utilisateur n'est jamais un motif.
    private static string Echapper(string saisie) =>
        saisie.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
