using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Cadrage;

namespace Gprojet.Front.Services;

/// <summary>
/// Écrans brainstorming et tableau blanc : droits, périmètre, anonymat, limites et unicité sont ceux du serveur ; les erreurs d'API remontent à l'appelant.
/// Le temps réel est facultatif : sans lui, le tableau reste utilisable (les actions de l'utilisateur sont appliquées avec la réponse de l'API).
/// </summary>
public sealed class CadrageService(CadrageApiClient api, IFluxCadrage flux, ChargementService chargement, TimeProvider temps) : IDisposable
{
    public event Action<EvenementCadrageDto>? EvenementRecu
    {
        add => flux.Recu += value;
        remove => flux.Recu -= value;
    }

    public event Action<EtatFlux>? EtatFluxChange
    {
        add => flux.EtatChange += value;
        remove => flux.EtatChange -= value;
    }

    public TableauBlancEtat NouveauTableau() => new(temps);

    public Task RejoindreAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) => flux.RejoindreAsync(projetId, sessionId, ct);

    public Task QuitterAsync(Guid sessionId, CancellationToken ct = default) => flux.QuitterAsync(sessionId, ct);

    public async Task<IReadOnlyList<SessionAtelierDto>> ListerSessionsAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerSessionsAsync(projetId, ct);
    }

    public async Task<SessionAtelierDto> ObtenirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirSessionAsync(projetId, sessionId, ct) ?? throw new ApiException(404);
    }

    public async Task<IReadOnlyList<PostItDto>> ListerPostItsAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerPostItsAsync(projetId, sessionId, ct);
    }

    public async Task<SessionAtelierDto> CreerSessionAsync(Guid projetId, string titre, TypeDAtelier type, bool anonyme, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerSessionAsync(projetId, new SaisieSessionAtelierDto(titre.Trim(), type, anonyme), ct) ?? throw new ApiException(404);
    }

    public async Task<SessionAtelierDto> OuvrirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.OuvrirSessionAsync(projetId, sessionId, ct) ?? throw new ApiException(404);
    }

    public async Task<SessionAtelierDto> CloreSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CloreSessionAsync(projetId, sessionId, ct) ?? throw new ApiException(404);
    }

    public async Task<SessionAtelierDto> DemarrerMinuteurAsync(Guid projetId, Guid sessionId, short dureeMin, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DemarrerMinuteurAsync(projetId, sessionId, new DemarrerMinuteurDto(dureeMin), ct) ?? throw new ApiException(404);
    }

    public async Task<SessionAtelierDto> ArreterMinuteurAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.ArreterMinuteurAsync(projetId, sessionId, ct);
        return await ObtenirSessionAsync(projetId, sessionId, ct);
    }

    public async Task<PostItDto> AjouterPostItAsync(Guid projetId, Guid sessionId, string libelle, string? groupe, decimal x, decimal y, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.AjouterPostItAsync(projetId, sessionId, new SaisiePostItDto(libelle.Trim(), groupe, x, y), ct) ?? throw new ApiException(404);
    }

    public async Task<PostItDto> ModifierPostItAsync(Guid projetId, Guid sessionId, PostItDto postIt, string libelle, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ModifierPostItAsync(projetId, sessionId, postIt.Id, new SaisiePostItDto(libelle.Trim(), postIt.Groupe, postIt.PositionX, postIt.PositionY), ct) ?? throw new ApiException(404);
    }

    public async Task<PostItDto> DeplacerPostItAsync(Guid projetId, Guid sessionId, Guid postItId, decimal x, decimal y, string? groupe, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DeplacerPostItAsync(projetId, sessionId, postItId, new DeplacerPostItDto(x, y, groupe), ct) ?? throw new ApiException(404);
    }

    public async Task SupprimerPostItAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerPostItAsync(projetId, sessionId, postItId, ct);
    }

    public async Task<PostItDto> BasculerVoteAsync(Guid projetId, Guid sessionId, PostItDto postIt, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        if (postIt.AVote)
        {
            await api.RetirerVoteAsync(projetId, sessionId, postIt.Id, ct);
            return postIt with { AVote = false, NbVotes = Math.Max(0, postIt.NbVotes - 1) };
        }

        return await api.VoterAsync(projetId, sessionId, postIt.Id, ct) ?? throw new ApiException(404);
    }

    public async Task<ExigenceDto> ConvertirPostItAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ConvertirPostItAsync(projetId, sessionId, postItId, new ConvertirEnExigenceDto(), ct) ?? throw new ApiException(404);
    }

    public async Task<IReadOnlyList<IdeeDto>> ListerIdeesAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerIdeesAsync(projetId, ct);
    }

    public async Task<IdeeDto> CreerIdeeAsync(Guid projetId, string titre, string? problematique, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerIdeeAsync(projetId, new SaisieIdeeDto(titre.Trim(), Problematique: string.IsNullOrWhiteSpace(problematique) ? null : problematique.Trim()), ct) ?? throw new ApiException(404);
    }

    public async Task<IdeeDto> NoterIdeeAsync(Guid projetId, Guid ideeId, SaisieScoringIdeeDto scoring, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.NoterIdeeAsync(projetId, ideeId, scoring, ct) ?? throw new ApiException(404);
    }

    public async Task<IReadOnlyList<ClassementIdeeDto>> ClasserIdeesAsync(Guid projetId, string methode, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ClasserIdeesAsync(projetId, methode, ct);
    }

    public async Task<byte[]> TelechargerNoteAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.TelechargerNoteAsync(projetId, ct);
    }

    public async Task<ExigenceDto> ConvertirIdeeAsync(Guid projetId, Guid ideeId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ConvertirIdeeAsync(projetId, ideeId, new ConvertirEnExigenceDto(), ct) ?? throw new ApiException(404);
    }

    public void Dispose() => flux.Dispose();
}
