using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>
/// Projections dédiées (hors flux Repository → Mapping). Chaque requête passe par <c>DansPerimetre</c> : un titre ou un extrait hors périmètre ne sort jamais.
/// Les expressions de vecteur reprennent celles des index GIN (<c>ix_*_recherche</c>) ; la requête utilisateur est paramétrée (<c>websearch_to_tsquery</c>).
/// </summary>
internal sealed class RechercheRepository(GpDbContext db) : IRechercheRepository
{
    private const string Config = "french";
    private const int LongueurExtrait = 160;

    public async Task<IReadOnlyList<ResultatRecherche>> RechercherAsync(Perimetre perimetre, string requete, int limite, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        var resultats = new List<ResultatRecherche>();

        var projets = await db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre)
            .Where(p => EF.Functions.ToTsVector(Config, p.Code + " " + p.Intitule + " " + (p.Description ?? "")).Matches(EF.Functions.WebSearchToTsQuery(Config, requete)))
            .Select(p => new { p.Id, p.Code, p.Intitule, p.Description, Rang = EF.Functions.ToTsVector(Config, p.Code + " " + p.Intitule + " " + (p.Description ?? "")).Rank(EF.Functions.WebSearchToTsQuery(Config, requete)) })
            .OrderByDescending(x => x.Rang).ThenBy(x => x.Code).Take(limite).ToListAsync(ct);
        resultats.AddRange(projets.Select(x => new ResultatRecherche("PROJET", x.Id, x.Id, $"{x.Code} · {x.Intitule}", Extrait(x.Description), x.Rang)));

        var taches = await db.Set<Tache>().AsNoTracking().DansPerimetre(perimetre)
            .Where(t => EF.Functions.ToTsVector(Config, t.CodeWbs + " " + t.Titre + " " + (t.Description ?? "")).Matches(EF.Functions.WebSearchToTsQuery(Config, requete)))
            .Select(t => new { t.Id, t.ProjetId, t.CodeWbs, t.Titre, t.Description, Rang = EF.Functions.ToTsVector(Config, t.CodeWbs + " " + t.Titre + " " + (t.Description ?? "")).Rank(EF.Functions.WebSearchToTsQuery(Config, requete)) })
            .OrderByDescending(x => x.Rang).ThenBy(x => x.CodeWbs).Take(limite).ToListAsync(ct);
        resultats.AddRange(taches.Select(x => new ResultatRecherche("TACHE", x.Id, x.ProjetId, $"{x.CodeWbs} · {x.Titre}", Extrait(x.Description), x.Rang)));

        var tickets = await db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre)
            .Where(t => EF.Functions.ToTsVector(Config, t.Numero + " " + t.Titre + " " + (t.Description ?? "")).Matches(EF.Functions.WebSearchToTsQuery(Config, requete)))
            .Select(t => new { t.Id, t.ProjetId, t.Numero, t.Titre, t.Description, Rang = EF.Functions.ToTsVector(Config, t.Numero + " " + t.Titre + " " + (t.Description ?? "")).Rank(EF.Functions.WebSearchToTsQuery(Config, requete)) })
            .OrderByDescending(x => x.Rang).ThenBy(x => x.Numero).Take(limite).ToListAsync(ct);
        resultats.AddRange(tickets.Select(x => new ResultatRecherche("TICKET", x.Id, x.ProjetId, $"{x.Numero} · {x.Titre}", Extrait(x.Description), x.Rang)));

        var agents = await db.Set<Agent>().AsNoTracking().DansPerimetre(perimetre)
            .Where(a => EF.Functions.ToTsVector(Config, a.Matricule + " " + a.Nom + " " + a.Prenom).Matches(EF.Functions.WebSearchToTsQuery(Config, requete)))
            .Select(a => new { a.Id, a.Matricule, a.Nom, a.Prenom, Rang = EF.Functions.ToTsVector(Config, a.Matricule + " " + a.Nom + " " + a.Prenom).Rank(EF.Functions.WebSearchToTsQuery(Config, requete)) })
            .OrderByDescending(x => x.Rang).ThenBy(x => x.Nom).Take(limite).ToListAsync(ct);
        resultats.AddRange(agents.Select(x => new ResultatRecherche("AGENT", x.Id, null, $"{x.Prenom} {x.Nom}", x.Matricule, x.Rang)));

        return [.. resultats.OrderByDescending(r => r.Rang).ThenBy(r => r.Titre, StringComparer.Ordinal).Take(limite)];
    }

    private static string? Extrait(string? texte) =>
        string.IsNullOrWhiteSpace(texte) ? null : texte.Length <= LongueurExtrait ? texte : texte[..LongueurExtrait] + "…";
}
