using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Generation;

public sealed class ConfigGenerationService(IGenerationRepository depot, ISuiviProjetService suivi) : IConfigGenerationService
{
    public Task<ConfigGeneration?> LireAsync(Guid projetId, CancellationToken ct = default) => depot.ObtenirConfigAsync(projetId, ct);

    public async Task<ConfigGeneration> EnregistrerAsync(ContexteEcriture c, ConfigGeneration saisie, uint versionAttendue, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        ArgumentNullException.ThrowIfNull(saisie);
        await suivi.ExigerGenerationAsync(c, ct);
        var config = await depot.ObtenirConfigSuivieAsync(c.Projet.Id, ct);
        if (config is null)
        {
            config = new ConfigGeneration { ProjetId = c.Projet.Id };
            depot.Ajouter(config);
        }
        else
        {
            depot.AppliquerVersionAttendue(config, versionAttendue);
        }

        Copier(saisie, config);
        return config;
    }

    public async Task<ConfigGeneration?> ReinitialiserAsync(ContexteEcriture c, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        await suivi.ExigerGenerationAsync(c, ct);
        var config = await depot.ObtenirConfigSuivieAsync(c.Projet.Id, ct);
        if (config is not null)
        {
            Copier(new ConfigGeneration(), config);
        }

        return config;
    }

    private static void Copier(ConfigGeneration de, ConfigGeneration vers)
    {
        vers.StackBack = de.StackBack;
        vers.StackFront = de.StackFront;
        vers.Architecture = de.Architecture;
        vers.DepotGitlabId = de.DepotGitlabId;
        vers.BrancheCible = de.BrancheCible;
    }
}
