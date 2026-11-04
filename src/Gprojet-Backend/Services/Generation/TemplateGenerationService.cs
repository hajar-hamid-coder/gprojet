using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Generation;

public sealed class TemplateGenerationService(IGenerationRepository depot, ISuiviProjetService suivi) : ITemplateGenerationService
{
    public async Task<IReadOnlyList<TemplateEffectif>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        var config = await depot.ObtenirConfigAsync(projetId, ct);
        var enBase = await depot.ListerTemplatesAsync(config?.Id, ct);
        var gagnants = ResolutionTemplates.Applicables(enBase, config?.Id).GroupBy(t => t.Nom).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        var embarques = TemplatesEmbarques.Tous.Select(t => t.Nom).ToHashSet(StringComparer.Ordinal);
        return [.. ResolutionTemplates.Resoudre(TemplatesEmbarques.Tous, enBase, config?.Id).Select(d =>
        {
            gagnants.TryGetValue(d.Nom, out var ligne);
            return new TemplateEffectif(d, embarques.Contains(d.Nom), ligne?.Version ?? 0, ligne?.VersionLigne ?? 0);
        })];
    }

    public async Task<TemplateEffectif?> ObtenirAsync(Guid projetId, string nom, CancellationToken ct = default) =>
        (await ListerAsync(projetId, ct)).FirstOrDefault(t => t.Definition.Nom == nom);

    public async Task<ResultatTemplate> EnregistrerAsync(
        ContexteEcriture c, string nom, string cheminSortie, string contenu, uint versionAttendue, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        await suivi.ExigerGenerationAsync(c, ct);
        var embarque = TemplatesEmbarques.Tous.FirstOrDefault(t => t.Nom == nom) ?? throw new IntrouvableException("Template introuvable.");
        var types = new CorrespondancesTypes(await depot.CorrespondancesAsync(CibleCorrespondance.Postgresql, ct),
            await depot.CorrespondancesAsync(CibleCorrespondance.Csharp, ct));
        var candidat = embarque with { CheminSortie = cheminSortie, Contenu = contenu, Origine = OrigineTemplate.Projet };
        var erreurs = ValidateurTemplate.Valider(candidat, types).DistinctBy(e => (e.Message, e.Ligne, e.Colonne)).ToList(); // la même faute à chaque entité de l'exemple
        if (erreurs.Count > 0)
        {
            return new ResultatTemplate(null, erreurs);
        }

        var config = await depot.ObtenirConfigSuivieAsync(c.Projet.Id, ct);
        TemplateGeneration? surcharge = null;
        if (config is null)
        {
            config = new ConfigGeneration { ProjetId = c.Projet.Id };
            depot.Ajouter(config);
        }
        else
        {
            surcharge = await depot.ObtenirSurchargeSuivieAsync(config.Id, nom, ct);
        }

        if (surcharge is null)
        {
            surcharge = new TemplateGeneration { ConfigId = config.Id, Couche = embarque.Couche, Portee = embarque.Portee, Nom = nom };
            depot.Ajouter(surcharge);
        }
        else
        {
            depot.AppliquerVersionAttendue(surcharge, versionAttendue);
            surcharge.Version++;
        }

        surcharge.CheminSortie = cheminSortie;
        surcharge.Contenu = contenu;
        return new ResultatTemplate(surcharge, []);
    }

    public async Task RestaurerAsync(ContexteEcriture c, string nom, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        await suivi.ExigerGenerationAsync(c, ct);
        var config = await depot.ObtenirConfigAsync(c.Projet.Id, ct);
        var surcharge = config is null ? null : await depot.ObtenirSurchargeSuivieAsync(config.Id, nom, ct);
        depot.Supprimer(surcharge ?? throw new IntrouvableException("Aucune surcharge de ce template dans le projet."));
    }
}
