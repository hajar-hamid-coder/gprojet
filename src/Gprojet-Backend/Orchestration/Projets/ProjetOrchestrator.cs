using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Audit;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Orchestration.Projets;

/// <summary>Cas d'usage des projets. Toute lecture passe par le périmètre courant (hors périmètre = 404) ; une transaction par écriture.</summary>
public sealed class ProjetOrchestrator(
    IProjetRepository projets,
    IProjetService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<CreerProjetDto> validateurCreer,
    IHistoriqueRepository historique,
    IDroitsService droits,
    ISuiviProjetService suivi,
    IEquipeProjetService equipe,
    IDepotsGitlabService depotsGitlab,
    IDepotGitlabRepository depots)
{
    /// <summary>Le projet existe-t-il dans le périmètre courant ? Évalué par la politique PeutVoirProjet avant toute autre (H-079).</summary>
    public async Task<bool> EstVisibleAsync(Guid id, CancellationToken ct = default) =>
        await projets.EstVisibleAsync(id, await perimetre.ObtenirAsync(ct), ct);

    public async Task<PageDto<ProjetResumeDto>> RechercherAsync(ProjetRechercheDto recherche, CancellationToken ct = default)
    {
        var resultat = await projets.RechercherAsync(
            await perimetre.ObtenirAsync(ct),
            recherche.Statut is { } s ? ProjetMapper.VersEntite(s) : null,
            recherche.TypeProjetId,
            recherche.Priorite is { } p ? ProjetMapper.VersEntite(p) : null,
            recherche.Meteo is { } m ? ProjetMapper.VersEntite(m) : null,
            recherche.EntiteId,
            new PageRequete { Page = recherche.Page, Taille = recherche.Taille },
            ct);
        return new PageDto<ProjetResumeDto>([.. resultat.Elements.Select(ProjetMapper.VersResume)], resultat.Total, resultat.Page, resultat.Taille);
    }

    /// <summary>Entités au nom desquelles l'utilisateur courant peut créer un projet, au jour de l'horloge (vide sans droit).</summary>
    public async Task<IReadOnlyList<EntiteCreationDto>> ListerEntitesCreationAsync(CancellationToken ct = default) =>
        [.. (await droits.EntitesAutoriseesAsync(utilisateur.Id, DroitDelegable.CreerProjet, horloge.Aujourdhui, ct)).Select(ProjetMapper.VersCreation)];

    /// <summary>File d'affectation de l'utilisateur courant : droit d'affecter sur l'entité cible (à accepter) ou détentrice (à affecter), dans son périmètre.</summary>
    public async Task<FileAffectationDto> ListerFileAffectationAsync(CancellationToken ct = default)
    {
        var entites = (await droits.EntitesAutoriseesAsync(utilisateur.Id, DroitDelegable.Affecter, horloge.Aujourdhui, ct)).Select(e => e.Id).ToArray();
        if (entites.Length == 0)
        {
            return new FileAffectationDto([], []);
        }

        var visibles = await perimetre.ObtenirAsync(ct);
        var aAccepter = await projets.ListerAAccepterAsync(visibles, entites, ct);
        var aAffecter = await projets.ListerAAffecterAsync(visibles, entites, ct);
        return new FileAffectationDto(
            [.. aAccepter.Select(p => new ProjetAAffecterDto(ProjetMapper.VersResume(p), ProjetMapper.VersDto(p.AffectationProjets.Single())))],
            [.. aAffecter.Select(p => new ProjetAAffecterDto(ProjetMapper.VersResume(p), null))]);
    }

    /// <summary>Le projet et, pour l'utilisateur courant, les indicateurs d'écriture (suivi, équipe) calculés par les règles des services.</summary>
    public async Task<ProjetDto> ObtenirAsync(Guid id, CancellationToken ct = default)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        var dto = ProjetMapper.VersDto(await projets.ObtenirAsync(id, visibles, ct) ?? throw new IntrouvableException("Projet introuvable."));
        var complet = await projets.ObtenirPourSuiviAsync(id, visibles, ct) ?? throw new IntrouvableException("Projet introuvable.");
        return dto with
        {
            PeutEcrireSuivi = await suivi.PeutEcrireAsync(complet, utilisateur.Id, horloge.Aujourdhui, ct),
            PeutGererEquipe = await equipe.PeutGererAsync(complet, utilisateur.Id, horloge.Aujourdhui, ct),
        };
    }

    /// <summary>Journal d'audit du projet, du plus récent au plus ancien (200 lignes au plus). Hors périmètre = 404.</summary>
    public async Task<IReadOnlyList<HistoriqueProjetDto>> ListerHistoriqueAsync(Guid id, CancellationToken ct = default)
    {
        if (!await EstVisibleAsync(id, ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        return [.. (await historique.ListerProjetAsync(id, 200, ct)).Select(h => ProjetMapper.VersDto(h.Ligne) with { AgentLibelle = h.AgentLibelle })];
    }

    public async Task<ProjetDto> CreerAsync(CreerProjetDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        var saisie = new Projet
        {
            Intitule = dto.Intitule,
            Description = dto.Description,
            Objectifs = dto.Objectifs,
            Perimetre = dto.Perimetre,
            TypeProjetId = dto.TypeProjetId,
            Priorite = ProjetMapper.VersEntite(dto.Priorite),
            Classification = ProjetMapper.VersEntite(dto.Classification),
            DateDebutPrevue = dto.DateDebutPrevue,
            DateFinPrevue = dto.DateFinPrevue,
        };

        Projet? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.CreerAsync(saisie, utilisateur.Id, dto.EntiteId, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
        }, ct);
        if (dto.CreerDepotsGitlab)
        {
            await depotsGitlab.ProvisionnerAsync(cree!, async (depot, c) =>
            {
                depots.Ajouter(depot);
                await unite.CommitAsync(c);
            }, ct);
        }

        return ProjetMapper.VersDto(cree!);
    }
}
