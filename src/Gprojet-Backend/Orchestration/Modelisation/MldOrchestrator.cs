using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Cas d'usage du MLD d'un modèle : lecture et (re)génération depuis le MCD (règles R1 à R10).</summary>
public sealed class MldOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IMldService service)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    /// <summary>MLD persisté du modèle (vide s'il n'a jamais été généré) et contraintes recalculées.</summary>
    public async Task<MldDto> LireAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return await ComposerAsync(projetId, modeleId, [], ct);
    }

    /// <summary>
    /// (Re)génère le MLD dans une transaction. Rend le MLD et ses conflits de surcharge, ou (null, défauts) si le contrôle de cohérence
    /// relève une ERREUR (rien n'est écrit).
    /// </summary>
    public async Task<(MldDto? Mld, IReadOnlyList<DefautCoherenceDto> Defauts)> GenererAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        var resultat = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
            await service.GenererAsync(c, Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, t), "Modèle"), t), ct);
        return resultat.DefautsBloquants.Count > 0
            ? (null, [.. resultat.DefautsBloquants.Select(ModelisationMapper.VersDto)])
            : (await ComposerAsync(projetId, modeleId, resultat.Conflits, ct), []);
    }

    private async Task<MldDto> ComposerAsync(Guid projetId, Guid modeleId, IReadOnlyList<ConflitSurcharge> conflits, CancellationToken ct)
    {
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        return ModelisationMapper.VersDto(await Modeles.ChargerMldAsync(modeleId, suivi: false, ct), await Modeles.ChargerClesEtrangeresAsync(modeleId, suivi: false, ct),
            TransformationMcdMld.Calculer(complet), conflits);
    }
}
