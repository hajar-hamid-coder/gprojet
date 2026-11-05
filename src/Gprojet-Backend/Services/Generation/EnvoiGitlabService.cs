using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Generation;

public sealed class EnvoiGitlabService(IGenerationService generation, IClientGitlab gitlab, IDepotGitlabRepository depots, ISuiviProjetService suivi) : IEnvoiGitlabService
{
    private const string Cible = "main";

    public async Task<string> EnvoyerAsync(ContexteEcriture c, ModeleDomaine complet, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        ArgumentNullException.ThrowIfNull(complet);
        await suivi.ExigerGenerationAsync(c, ct);
        var depot = (await depots.ListerAsync(c.Projet.Id, ct)).FirstOrDefault(d => d.TypeDepot == TypeDepotGitlab.Backend)
            ?? throw new RegleMetierException("Aucun dépôt GitLab Backend n'est lié au projet.");

        var resultat = await generation.GenererAsync(complet, ct);
        if (!resultat.EstReussi)
        {
            throw new RegleMetierException("La génération a échoué : corriger le modèle avant l'envoi vers GitLab.");
        }

        foreach (var f in resultat.Fichiers)
        {
            if (ControleCheminSortie.Refus(f.Chemin) is { } motif)
            {
                throw new RegleMetierException($"Chemin « {f.Chemin} » refusé : {motif}");
            }
        }

        var existants = (await gitlab.ListerArbreAsync(depot.DepotGitlabId, Cible, ct)).Where(e => e.Type == "blob").Select(e => e.Path).ToHashSet(StringComparer.Ordinal);
        var actions = resultat.Fichiers
            .Where(f => !(f.GenereUneSeuleFois && existants.Contains(f.Chemin)))
            .Select(f => new GitlabActionFichier(existants.Contains(f.Chemin) ? "update" : "create", f.Chemin, f.Contenu))
            .ToList();
        if (actions.Count == 0)
        {
            throw new RegleMetierException("Aucun fichier à envoyer.");
        }

        var branche = $"generation/v{complet.Version}-{Guid.NewGuid().ToString("N")[..8]}";
        var titre = $"Génération du modèle {complet.NamespaceRacine} v{complet.Version}";
        await gitlab.CreerBrancheAsync(depot.DepotGitlabId, branche, Cible, ct);
        await gitlab.CommiterAsync(depot.DepotGitlabId, branche, titre, actions, ct);
        var mr = await gitlab.CreerMergeRequestAsync(depot.DepotGitlabId, branche, Cible, titre, $"{actions.Count} fichier(s) générés.", ct);
        return mr.WebUrl;
    }
}
