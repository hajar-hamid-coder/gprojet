using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Mapping.Generation;
using Gprojet.Backend.Orchestration.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Orchestration.Generation;

/// <summary>
/// Cas d'usage de la génération de code d'un modèle, quel que soit son statut (VALIDE ou FIGE compris) ; projet hors périmètre ou modèle inconnu : 404.
/// Génération et prévisualisation sont des lectures. L'application écrit dans le dossier cible du modèle, dérivé côté serveur
/// (<see cref="IEspacesGeneration"/>, jamais un chemin fourni par le client), sous le verrou du projet (deux applications du même projet ne se
/// croisent pas) et avec le droit d'écriture du suivi (403 / 422), puis enregistre l'exécution.
/// </summary>
public sealed class GenerationOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IGenerationService service,
    IRegenerationService regeneration,
    IZipGenerationService zip,
    IEnvoiGitlabService envoiGitlab,
    IEspacesGeneration espaces,
    IValidator<ApplicationRegenerationDto> validateur)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<ResultatGeneration> GenererAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        return await service.GenererAsync(complet, ct);
    }

    public async Task<PrevisualisationRegenerationDto> PrevisualiserAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        return GenerationMapper.VersDto(await regeneration.PrevisualiserAsync(complet, espaces.Dossier(projetId, modeleId), ct));
    }

    public async Task<RapportRegenerationDto> AppliquerAsync(Guid projetId, Guid modeleId, ApplicationRegenerationDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var confirmes = dto.CheminsConfirmes.ToHashSet(StringComparer.Ordinal);
        var rapport = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, t), "Modèle");
            return await regeneration.AppliquerAsync(c, complet, espaces.Dossier(projetId, modeleId), confirmes, t);
        }, ct);
        return GenerationMapper.VersDto(rapport);
    }

    /// <summary>
    /// Génération complète en archive ZIP, pour une première génération : droit d'écriture du suivi (403 / 422), exécution enregistrée même en échec
    /// (modèle incohérent : <see cref="ArchiveGenerationDto.Echec"/>, sans archive).
    /// </summary>
    public Task<ArchiveGenerationDto> ProduireZipAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, t), "Modèle");
            var resultat = await zip.ProduireAsync(c, complet, t);
            return new ArchiveGenerationDto(resultat.Octets, $"{complet.NamespaceRacine}-v{complet.Version}.zip", resultat.NbFichiers,
                resultat.EstReussi ? null : GenerationMapper.VersDto(resultat.Erreurs));
        }, ct);

    /// <summary>Envoie la génération complète vers GitLab (branche, commit unique, merge request) : droit d'écriture du suivi, rend l'URL de la merge request.</summary>
    public Task<string> EnvoyerGitlabAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        EcrireRetourAsync(projetId, modeleId, async (c, t) =>
            await envoiGitlab.EnvoyerAsync(c, Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, t), "Modèle"), t), ct);
}
