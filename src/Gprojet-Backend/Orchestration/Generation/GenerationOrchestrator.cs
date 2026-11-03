using Gprojet.Backend.Common;
using Gprojet.Backend.Orchestration.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Orchestration.Generation;

/// <summary>
/// Cas d'usage de la génération de code d'un modèle : lecture seule (projet dans le périmètre, sinon 404), donc possible quel que soit le statut
/// du modèle (VALIDE ou FIGE compris). L'interface et l'écriture des fichiers suivent (P11-T05, P11-T06).
/// </summary>
public sealed class GenerationOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IGenerationService service)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<ResultatGeneration> GenererAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        return await service.GenererAsync(complet, ct);
    }
}
