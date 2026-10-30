using System.Text.RegularExpressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Commun.Evenements;

namespace Gprojet.Backend.Services.Commun;

public sealed partial class CommentaireService(
    ICommentaireRepository commentaires,
    IProjetRepository projets,
    IAgentRepository agents) : ICommentaireService
{
    public async Task<IReadOnlyList<LigneFil>> ListerAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default)
    {
        await ProjetIdAsync(type, cibleId, perimetre, ct);
        return OrdonnerFil(await commentaires.ListerAsync(type, cibleId, ct));
    }

    public async Task<ResultatCommentaire> AjouterAsync(TypeCibleCommentaire type, Guid cibleId, Guid? parentId, string contenu, Perimetre perimetre, CancellationToken ct = default)
    {
        var projetId = await ProjetIdAsync(type, cibleId, perimetre, ct);
        if (parentId is { } p)
        {
            var parent = await commentaires.ObtenirAsync(p, ct);
            if (parent is null || parent.TypeCible != type || parent.CibleId != cibleId)
            {
                throw new RegleMetierException("Le commentaire parent n'appartient pas à cet élément.");
            }
        }

        var auteur = await agents.ObtenirAsync(perimetre.AgentId, ct) ?? throw new AccesRefuseException("Agent inconnu.");
        var commentaire = new Commentaire { TypeCible = type, CibleId = cibleId, ParentId = parentId, AuteurId = auteur.Id, Auteur = auteur, Contenu = contenu };
        commentaires.Ajouter(commentaire);
        return new ResultatCommentaire(commentaire, await MentionsAsync(commentaire, projetId, new HashSet<string>(), ct));
    }

    public async Task<ResultatCommentaire> ModifierAsync(Guid id, string contenu, Perimetre perimetre, CancellationToken ct = default)
    {
        var (commentaire, projetId) = await ObtenirDeSonAuteurAsync(id, perimetre, ct);
        var anciennes = Matricules(commentaire.Contenu);
        commentaire.Contenu = contenu;
        commentaire.EstModifie = true;
        // Seules les nouvelles mentions notifient : une retouche ne relance pas les anciennes.
        return new ResultatCommentaire(commentaire, await MentionsAsync(commentaire, projetId, anciennes, ct));
    }

    public async Task SupprimerAsync(Guid id, Perimetre perimetre, CancellationToken ct = default)
    {
        var (commentaire, _) = await ObtenirDeSonAuteurAsync(id, perimetre, ct);
        // Les réponses disparaissent avec leur parent (la cascade SQL ne joue pas sur une suppression logique).
        var fil = OrdonnerFil(await commentaires.ListerAsync(commentaire.TypeCible, commentaire.CibleId, ct));
        var debut = fil.FindIndex(l => l.Commentaire.Id == id);
        var profondeur = fil[debut].Profondeur;
        foreach (var ligne in fil.Skip(debut).TakeWhile((l, i) => i == 0 || l.Profondeur > profondeur))
        {
            commentaires.Supprimer(ligne.Commentaire);
        }
    }

    private async Task<(Commentaire Commentaire, Guid ProjetId)> ObtenirDeSonAuteurAsync(Guid id, Perimetre perimetre, CancellationToken ct)
    {
        var commentaire = await commentaires.ObtenirAsync(id, ct) ?? throw Introuvable();
        var projetId = await ProjetIdAsync(commentaire.TypeCible, commentaire.CibleId, perimetre, ct);
        return commentaire.AuteurId == perimetre.AgentId
            ? (commentaire, projetId)
            : throw new AccesRefuseException("Seul l'auteur peut modifier ou supprimer son commentaire.");
    }

    private async Task<Guid> ProjetIdAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct) =>
        await commentaires.ProjetIdDeLaCibleAsync(type, cibleId, perimetre, ct) ?? throw Introuvable();

    /// <summary>Mention limitée aux agents actifs de l'équipe du projet (hors auteur) ; un matricule inconnu ou étranger reste du texte.</summary>
    private async Task<IReadOnlyList<IEvenementDomaine>> MentionsAsync(Commentaire c, Guid projetId, HashSet<string> ignorees, CancellationToken ct)
    {
        var demandes = Matricules(c.Contenu);
        demandes.ExceptWith(ignorees);
        if (demandes.Count == 0)
        {
            return [];
        }

        var membres = await projets.ListerMembresAsync(projetId, ct);
        return [.. membres
            .Where(m => m.Agent.Actif && m.AgentId != c.AuteurId && demandes.Contains(m.Agent.Matricule))
            .Select(m => m.AgentId).Distinct()
            .Select(agentId => new AgentMentionne(c.Id, c.TypeCible, c.CibleId, projetId, agentId, c.AuteurId))];
    }

    private static HashSet<string> Matricules(string contenu) =>
        new(Mention().Matches(contenu).Select(m => m.Groups[1].Value), StringComparer.OrdinalIgnoreCase);

    /// <summary>Parcours en profondeur ; une réponse dont le parent est supprimé ou absent est traitée comme une racine.</summary>
    private static List<LigneFil> OrdonnerFil(IReadOnlyList<Commentaire> tous)
    {
        var ids = tous.Select(c => c.Id).ToHashSet();
        var enfants = tous.Where(c => c.ParentId is { } p && ids.Contains(p)).ToLookup(c => c.ParentId!.Value);
        var resultat = new List<LigneFil>(tous.Count);

        void Visiter(Commentaire c, int profondeur)
        {
            resultat.Add(new LigneFil(c, profondeur));
            foreach (var e in enfants[c.Id])
            {
                Visiter(e, profondeur + 1);
            }
        }

        foreach (var racine in tous.Where(c => c.ParentId is not { } p || !ids.Contains(p)))
        {
            Visiter(racine, 0);
        }

        return resultat;
    }

    private static IntrouvableException Introuvable() => new("Élément ou commentaire introuvable.");

    [GeneratedRegex(@"(?<![\w@])@(\w(?:[\w.-]*\w)?)")]
    private static partial Regex Mention();
}
