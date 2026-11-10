using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Cadrage;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Cadrage;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Cadrage;
using Gprojet.Backend.Services.Exigences;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Orchestration.Cadrage;

/// <summary>
/// Cas d'usage des ateliers (sessions, post-its, votes, conversion en exigence). Projet hors périmètre, session ou post-it absent : 404.
/// En mode anonyme, aucun DTO ni événement ne porte l'auteur d'un post-it ni l'identité d'un votant : seul le service le sait.
/// Les événements sont diffusés après validation de la transaction.
/// </summary>
public sealed class AtelierOrchestrator(
    IProjetRepository projets,
    IAtelierRepository ateliers,
    IExigenceRepository exigences,
    IAtelierService service,
    IExigenceService conversion,
    ISuiviProjetService suivi,
    IPerimetreCourant perimetre,
    IHorloge horloge,
    IUnitOfWork unite,
    ICadrageDiffuseur diffuseur,
    IValidator<SaisieSessionAtelierDto> validateurSession,
    IValidator<DemarrerMinuteurDto> validateurMinuteur,
    IValidator<SaisiePostItDto> validateurPostIt,
    IValidator<DeplacerPostItDto> validateurDeplacement,
    IValidator<ConvertirEnExigenceDto> validateurConversion)
{
    private sealed record Contexte(Projet Projet, SessionAtelier Session, Perimetre Perimetre, DateOnly Jour, DateTimeOffset Maintenant);

    // ---------- Lecture ----------

    public async Task<IReadOnlyList<SessionAtelierDto>> ListerSessionsAsync(Guid projetId, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        var projet = await projets.ObtenirPourSuiviAsync(projetId, p, ct) ?? throw Introuvable();
        var peutEcrireProjet = await suivi.PeutEcrireAsync(projet, p.AgentId, horloge.Aujourdhui, ct);
        return [.. (await ateliers.ListerSessionsAsync(projetId, ct)).Select(s => VueSession(s, p, peutEcrireProjet))];
    }

    public async Task<SessionAtelierDto> ObtenirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        var c = await ChargerAsync(projetId, sessionId, ct);
        return await VueSessionAsync(c, ct);
    }

    public async Task<IReadOnlyList<PostItDto>> ListerPostItsAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        var c = await ChargerAsync(projetId, sessionId, ct);
        var postIts = await ateliers.ListerPostItsAsync(sessionId, ct);
        var votes = await ateliers.CompterVotesParPostItAsync(sessionId, ct);
        var mesVotes = await ateliers.PostItsVotesParAsync(sessionId, c.Perimetre.AgentId, ct);
        var numeros = await exigences.NumerosParPostItAsync(sessionId, ct);
        return [.. postIts.Select(x => VuePostIt(x, c.Session, c.Perimetre.AgentId, votes.GetValueOrDefault(x.Id), mesVotes.Contains(x.Id), numeros.TryGetValue(x.Id, out var n) ? n : null))];
    }

    /// <summary>Contrôle d'accès à une session pour le hub temps réel : projet visible dans le périmètre de l'appelant et session existante (404 sinon).</summary>
    public async Task VerifierAccesAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        _ = await ChargerAsync(projetId, sessionId, ct);

    // ---------- Sessions ----------

    public async Task<SessionAtelierDto> CreerSessionAsync(Guid projetId, SaisieSessionAtelierDto dto, CancellationToken ct = default)
    {
        await validateurSession.ValidateAndThrowAsync(dto, ct);
        var p = await perimetre.ObtenirAsync(ct);
        var session = new SessionAtelier { Titre = dto.Titre.Trim(), TypeAtelier = CadrageMapper.VersEntite(dto.TypeAtelier), EstAnonyme = dto.EstAnonyme };
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.ObtenirPourSuiviAsync(projetId, p, c) ?? throw Introuvable();
            await service.CreerSessionAsync(projet, session, p.AgentId, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
        }, ct);
        return VueSession(session, p, peutEcrireProjet: true);
    }

    public Task<SessionAtelierDto> OuvrirAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        AnimerAsync(projetId, sessionId, TypesEvenementCadrage.SessionOuverte,
            (c, k) => service.OuvrirAsync(c.Projet, c.Session, c.Perimetre, c.Maintenant, c.Jour, k), ct);

    public Task<SessionAtelierDto> CloreAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        AnimerAsync(projetId, sessionId, TypesEvenementCadrage.SessionClose,
            (c, k) => service.CloreAsync(c.Projet, c.Session, c.Perimetre, c.Maintenant, c.Jour, k), ct);

    public async Task<SessionAtelierDto> DemarrerMinuteurAsync(Guid projetId, Guid sessionId, DemarrerMinuteurDto dto, CancellationToken ct = default)
    {
        await validateurMinuteur.ValidateAndThrowAsync(dto, ct);
        return await AnimerAsync(projetId, sessionId, TypesEvenementCadrage.MinuteurDemarre,
            (c, k) => service.DemarrerMinuteurAsync(c.Projet, c.Session, c.Perimetre, dto.DureeMin, c.Maintenant, c.Jour, k), ct);
    }

    public Task<SessionAtelierDto> ArreterMinuteurAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        AnimerAsync(projetId, sessionId, TypesEvenementCadrage.MinuteurTermine,
            (c, k) => service.ArreterMinuteurAsync(c.Projet, c.Session, c.Perimetre, c.Jour, k), ct);

    private async Task<SessionAtelierDto> AnimerAsync(Guid projetId, Guid sessionId, string evenement, Func<Contexte, CancellationToken, Task> action, CancellationToken ct)
    {
        var (reponse, evt) = await EcrireAsync(projetId, sessionId, action, async (c, k) =>
        {
            var dto = await VueSessionAsync(c, k);
            return (dto, new EvenementCadrageDto(evenement, c.Session.Id, Session: dto with { PeutEcrire = false, PeutAnimer = false }));
        }, ct);
        await diffuseur.DiffuserAsync(sessionId, evt, ct);
        return reponse;
    }

    // ---------- Post-its ----------

    public async Task<PostItDto> AjouterPostItAsync(Guid projetId, Guid sessionId, SaisiePostItDto dto, CancellationToken ct = default)
    {
        await validateurPostIt.ValidateAndThrowAsync(dto, ct);
        var postIt = new PostIt { Libelle = dto.Libelle, Groupe = Nettoye(dto.Groupe), PositionX = dto.PositionX, PositionY = dto.PositionY };
        return await EcrirePostItAsync(projetId, sessionId, TypesEvenementCadrage.PostItAjoute,
            (c, k) =>
            {
                ExigerGroupeDuModele(c.Session, postIt.Groupe);
                return service.AjouterPostItAsync(c.Projet, c.Session, postIt, c.Perimetre.AgentId, c.Jour, k);
            }, () => postIt.Id, ct);
    }

    public async Task<PostItDto> ModifierPostItAsync(Guid projetId, Guid sessionId, Guid postItId, SaisiePostItDto dto, CancellationToken ct = default)
    {
        await validateurPostIt.ValidateAndThrowAsync(dto, ct);
        return await EcrirePostItAsync(projetId, sessionId, TypesEvenementCadrage.PostItModifie,
            async (c, k) =>
            {
                ExigerGroupeDuModele(c.Session, dto.Groupe);
                await service.ModifierPostItAsync(c.Projet, c.Session, await PostItAsync(sessionId, postItId, k), dto.Libelle, dto.Groupe, c.Perimetre, c.Jour, k);
            }, () => postItId, ct);
    }

    public async Task<PostItDto> DeplacerPostItAsync(Guid projetId, Guid sessionId, Guid postItId, DeplacerPostItDto dto, CancellationToken ct = default)
    {
        await validateurDeplacement.ValidateAndThrowAsync(dto, ct);
        return await EcrirePostItAsync(projetId, sessionId, TypesEvenementCadrage.PostItDeplace,
            async (c, k) =>
            {
                ExigerGroupeDuModele(c.Session, dto.Groupe);
                await service.DeplacerPostItAsync(c.Projet, c.Session, await PostItAsync(sessionId, postItId, k), dto.PositionX, dto.PositionY, dto.Groupe, c.Perimetre.AgentId, c.Jour, k);
            }, () => postItId, ct);
    }

    public async Task SupprimerPostItAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default)
    {
        var (_, evt) = await EcrireAsync(projetId, sessionId,
            async (c, k) => await service.SupprimerPostItAsync(c.Projet, c.Session, await PostItAsync(sessionId, postItId, k), c.Perimetre, c.Jour, k),
            (c, _) => Task.FromResult((0, new EvenementCadrageDto(TypesEvenementCadrage.PostItSupprime, c.Session.Id, PostItId: postItId))), ct);
        await diffuseur.DiffuserAsync(sessionId, evt, ct);
    }

    public Task<PostItDto> VoterAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default) =>
        VoteAsync(projetId, sessionId, postItId, async (c, p, k) => await service.VoterAsync(c.Projet, c.Session, p, c.Perimetre.AgentId, c.Jour, k), ct);

    public Task<PostItDto> RetirerVoteAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default) =>
        VoteAsync(projetId, sessionId, postItId, async (c, p, k) => await service.RetirerVoteAsync(c.Projet, c.Session, p, c.Perimetre.AgentId, c.Jour, k), ct);

    private async Task<PostItDto> VoteAsync(Guid projetId, Guid sessionId, Guid postItId, Func<Contexte, PostIt, CancellationToken, Task> action, CancellationToken ct)
    {
        var (reponse, evt) = await EcrireAsync(projetId, sessionId,
            async (c, k) => await action(c, await PostItAsync(sessionId, postItId, k), k),
            async (c, k) =>
            {
                var vue = await VueCompleteAsync(c, postItId, k);
                // L'événement ne porte que le total : jamais l'identité d'un votant.
                return (vue, new EvenementCadrageDto(TypesEvenementCadrage.VoteChange, c.Session.Id, PostItId: postItId, NbVotes: vue.NbVotes));
            }, ct);
        await diffuseur.DiffuserAsync(sessionId, evt, ct);
        return reponse;
    }

    public async Task<ExigenceDto> ConvertirPostItEnExigenceAsync(Guid projetId, Guid sessionId, Guid postItId, ConvertirEnExigenceDto dto, CancellationToken ct = default)
    {
        await validateurConversion.ValidateAndThrowAsync(dto, ct);
        Entities.Exigences.Exigence? exigence = null;
        var (reponse, evt) = await EcrireAsync(projetId, sessionId,
            async (c, k) => exigence = await conversion.ConvertirPostItAsync(c.Projet, c.Session, await PostItAsync(sessionId, postItId, k),
                ExigenceMapper.VersEntite(dto.TypeExigence), ExigenceMapper.VersEntite(dto.Priorite), c.Perimetre, c.Jour, k),
            async (c, k) => (ExigenceMapper.VersDto(exigence!),
                new EvenementCadrageDto(TypesEvenementCadrage.PostItModifie, c.Session.Id, PostIt: Diffusable(await VueCompleteAsync(c, postItId, k)))), ct);
        await diffuseur.DiffuserAsync(sessionId, evt, ct);
        return reponse;
    }

    private async Task<PostItDto> EcrirePostItAsync(Guid projetId, Guid sessionId, string evenement, Func<Contexte, CancellationToken, Task> action, Func<Guid> id, CancellationToken ct)
    {
        var (reponse, evt) = await EcrireAsync(projetId, sessionId, action, async (c, k) =>
        {
            var vue = await VueCompleteAsync(c, id(), k);
            return (vue, new EvenementCadrageDto(evenement, c.Session.Id, PostIt: Diffusable(vue)));
        }, ct);
        await diffuseur.DiffuserAsync(sessionId, evt, ct);
        return reponse;
    }

    // ---------- Aides ----------

    /// <summary>Session à modèle (SWOT, 5 pourquoi…) : le groupe est l'une des colonnes du modèle, ou aucun (422). Session libre : groupes libres.</summary>
    private static void ExigerGroupeDuModele(SessionAtelier session, string? groupe)
    {
        if (!string.IsNullOrWhiteSpace(groupe)
            && CatalogueModelesAtelier.Pour(Enum.Parse<TypeDAtelier>(session.TypeAtelier.ToString())) is { } modele
            && !modele.Colonnes.Any(c => c.Code == groupe.Trim()))
        {
            throw new RegleMetierException("Ce groupe n'est pas une colonne du modèle d'atelier de la session.");
        }
    }

    /// <summary>Mutation, enregistrement, puis rendu (lecture dans la même transaction) : la diffusion se fait après la transaction, par l'appelant.</summary>
    private async Task<(TResultat Reponse, EvenementCadrageDto Evenement)> EcrireAsync<TResultat>(
        Guid projetId, Guid sessionId, Func<Contexte, CancellationToken, Task> mutation,
        Func<Contexte, CancellationToken, Task<(TResultat, EvenementCadrageDto)>> rendu, CancellationToken ct)
    {
        var p = await perimetre.ObtenirAsync(ct);
        (TResultat, EvenementCadrageDto) resultat = default;
        await unite.ExecuterDansTransactionAsync(async k =>
        {
            var projet = await projets.ObtenirPourSuiviAsync(projetId, p, k) ?? throw Introuvable();
            var session = await ateliers.ObtenirSessionAsync(projetId, sessionId, k) ?? throw SessionIntrouvable();
            var c = new Contexte(projet, session, p, horloge.Aujourdhui, horloge.Maintenant);
            await mutation(c, k);
            await unite.CommitAsync(k);
            resultat = await rendu(c, k);
        }, ct);
        return resultat;
    }

    private async Task<Contexte> ChargerAsync(Guid projetId, Guid sessionId, CancellationToken ct)
    {
        var p = await perimetre.ObtenirAsync(ct);
        var projet = await projets.ObtenirPourSuiviAsync(projetId, p, ct) ?? throw Introuvable();
        var session = await ateliers.ObtenirSessionAsync(projetId, sessionId, ct) ?? throw SessionIntrouvable();
        return new Contexte(projet, session, p, horloge.Aujourdhui, horloge.Maintenant);
    }

    private async Task<PostIt> PostItAsync(Guid sessionId, Guid postItId, CancellationToken ct) =>
        await ateliers.ObtenirPostItAsync(sessionId, postItId, ct) ?? throw new IntrouvableException("Post-it introuvable.");

    private async Task<PostItDto> VueCompleteAsync(Contexte c, Guid postItId, CancellationToken ct)
    {
        var postIt = await PostItAsync(c.Session.Id, postItId, ct);
        var aVote = await ateliers.ObtenirVoteAsync(c.Perimetre.AgentId, postItId, ct) is not null;
        return VuePostIt(postIt, c.Session, c.Perimetre.AgentId, await ateliers.CompterVotesDuPostItAsync(postItId, ct), aVote, await exigences.NumeroDuPostItAsync(postItId, ct));
    }

    /// <summary>Version diffusée à tous : rien de propre à l'appelant.</summary>
    private static PostItDto Diffusable(PostItDto vue) => vue with { EstMien = false, AVote = false };

    private static PostItDto VuePostIt(PostIt p, SessionAtelier session, Guid acteurId, int nbVotes, bool aVote, int? numeroExigence) =>
        CadrageMapper.VersDto(p) with
        {
            // Mode anonyme : l'auteur n'est jamais renvoyé (EstMien ne révèle que l'identité de l'appelant à lui-même).
            Auteur = session.EstAnonyme ? null : LibelleAgent(p.Auteur),
            EstMien = p.AuteurId == acteurId,
            NbVotes = nbVotes,
            AVote = aVote,
            ExigenceCode = numeroExigence is { } n ? $"EXG-{n:D3}" : null,
        };

    private async Task<SessionAtelierDto> VueSessionAsync(Contexte c, CancellationToken ct) =>
        VueSession(c.Session, c.Perimetre, await suivi.PeutEcrireAsync(c.Projet, c.Perimetre.AgentId, c.Jour, ct));

    private SessionAtelierDto VueSession(SessionAtelier s, Perimetre p, bool peutEcrireProjet)
    {
        var peutEcrire = peutEcrireProjet && s.Statut != StatutSessionAtelier.Terminee;
        return CadrageMapper.VersDto(s) with
        {
            MaintenantServeur = horloge.Maintenant,
            MinuteurFinLe = s.Statut == StatutSessionAtelier.EnCours && s.DureeMinuteurMin is { } d && s.DebutLe is { } debut ? debut.AddMinutes(d) : null,
            PeutEcrire = peutEcrire,
            PeutAnimer = peutEcrireProjet && service.PeutAnimer(s, p),
        };
    }

    private static string? LibelleAgent(Agent? a) => a is null ? null : $"{a.Prenom} {a.Nom}";

    private static string? Nettoye(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static IntrouvableException Introuvable() => new("Projet introuvable.");

    private static IntrouvableException SessionIntrouvable() => new("Session introuvable.");
}
