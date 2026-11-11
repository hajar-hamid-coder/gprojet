using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Generation;

public sealed class GenerationService(IGenerationRepository depot) : IGenerationService
{
    public async Task<ResultatGeneration> GenererAsync(ModeleDomaine complet, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(complet);
        var bloquants = ControleCoherence.Controler(complet).Where(d => d.Gravite == GraviteDefaut.Erreur).ToList();
        if (bloquants.Count > 0)
        {
            return new ResultatGeneration([], [.. bloquants.Select(d => new ErreurGeneration("coherence", d.NomTechnique, $"{d.Code} : {d.Message}"))]);
        }

        var config = await depot.ObtenirConfigAsync(complet.ProjetId, ct);
        var templates = ResolutionTemplates.Resoudre(TemplatesEmbarques.Tous, await depot.ListerTemplatesAsync(config?.Id, ct), config?.Id);
        var types = new CorrespondancesTypes(await depot.CorrespondancesAsync(CibleCorrespondance.Postgresql, ct),
            await depot.CorrespondancesAsync(CibleCorrespondance.Csharp, ct));
        var ecrans = await depot.ListerEcransAsync(complet.ProjetId, ct);
        return MoteurGeneration.Generer(complet, types, config, templates, ecrans: ecrans);
    }
}
