using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Api;

/// <summary>Brainstorming d'un projet (API /api/projets/{projetId}/cadrage) : idées, sessions d'atelier, post-its, votes, conversion en exigence.</summary>
public sealed class CadrageApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId) => $"api/projets/{projetId}/cadrage";

    private static string Session(Guid projetId, Guid sessionId) => $"{Racine(projetId)}/sessions/{sessionId}";

    public async Task<IReadOnlyList<SessionAtelierDto>> ListerSessionsAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<SessionAtelierDto>>($"{Racine(projetId)}/sessions", ct) ?? [];

    public Task<SessionAtelierDto?> ObtenirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        GetAsync<SessionAtelierDto>(Session(projetId, sessionId), ct);

    public Task<SessionAtelierDto?> CreerSessionAsync(Guid projetId, SaisieSessionAtelierDto dto, CancellationToken ct = default) =>
        PostAsync<SessionAtelierDto>($"{Racine(projetId)}/sessions", dto, ct);

    public Task<SessionAtelierDto?> OuvrirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        PostAsync<SessionAtelierDto>($"{Session(projetId, sessionId)}/ouverture", null, ct);

    public Task<SessionAtelierDto?> CloreSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        PostAsync<SessionAtelierDto>($"{Session(projetId, sessionId)}/cloture", null, ct);

    public Task<SessionAtelierDto?> DemarrerMinuteurAsync(Guid projetId, Guid sessionId, DemarrerMinuteurDto dto, CancellationToken ct = default) =>
        PostAsync<SessionAtelierDto>($"{Session(projetId, sessionId)}/minuteur", dto, ct);

    public Task ArreterMinuteurAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        DeleteAsync($"{Session(projetId, sessionId)}/minuteur", ct);

    public async Task<IReadOnlyList<PostItDto>> ListerPostItsAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        await GetAsync<List<PostItDto>>($"{Session(projetId, sessionId)}/post-its", ct) ?? [];

    public Task<PostItDto?> AjouterPostItAsync(Guid projetId, Guid sessionId, SaisiePostItDto dto, CancellationToken ct = default) =>
        PostAsync<PostItDto>($"{Session(projetId, sessionId)}/post-its", dto, ct);

    public Task<PostItDto?> ModifierPostItAsync(Guid projetId, Guid sessionId, Guid postItId, SaisiePostItDto dto, CancellationToken ct = default) =>
        PutAsync<PostItDto>($"{Session(projetId, sessionId)}/post-its/{postItId}", dto, ct);

    public Task<PostItDto?> DeplacerPostItAsync(Guid projetId, Guid sessionId, Guid postItId, DeplacerPostItDto dto, CancellationToken ct = default) =>
        PutAsync<PostItDto>($"{Session(projetId, sessionId)}/post-its/{postItId}/position", dto, ct);

    public Task SupprimerPostItAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default) =>
        DeleteAsync($"{Session(projetId, sessionId)}/post-its/{postItId}", ct);

    public Task<PostItDto?> VoterAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default) =>
        PostAsync<PostItDto>($"{Session(projetId, sessionId)}/post-its/{postItId}/votes", null, ct);

    public Task RetirerVoteAsync(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct = default) =>
        DeleteAsync($"{Session(projetId, sessionId)}/post-its/{postItId}/votes", ct);

    public Task<ExigenceDto?> ConvertirPostItAsync(Guid projetId, Guid sessionId, Guid postItId, ConvertirEnExigenceDto dto, CancellationToken ct = default) =>
        PostAsync<ExigenceDto>($"{Session(projetId, sessionId)}/post-its/{postItId}/convertir-exigence", dto, ct);

    public async Task<IReadOnlyList<IdeeDto>> ListerIdeesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<IdeeDto>>($"{Racine(projetId)}/idees", ct) ?? [];

    public Task<IdeeDto?> CreerIdeeAsync(Guid projetId, SaisieIdeeDto dto, CancellationToken ct = default) =>
        PostAsync<IdeeDto>($"{Racine(projetId)}/idees", dto, ct);

    public Task<IdeeDto?> NoterIdeeAsync(Guid projetId, Guid ideeId, SaisieScoringIdeeDto dto, CancellationToken ct = default) =>
        PutAsync<IdeeDto>($"{Racine(projetId)}/idees/{ideeId}/scoring", dto, ct);

    public async Task<IReadOnlyList<ClassementIdeeDto>> ClasserIdeesAsync(Guid projetId, string methode, CancellationToken ct = default) =>
        await GetAsync<List<ClassementIdeeDto>>($"{Racine(projetId)}/idees/classement?methode={Uri.EscapeDataString(methode)}", ct) ?? [];

    public Task<byte[]> TelechargerNoteAsync(Guid projetId, CancellationToken ct = default) =>
        TelechargerAsync($"{Racine(projetId)}/note", ct);

    public Task<ExigenceDto?> ConvertirIdeeAsync(Guid projetId, Guid ideeId, ConvertirEnExigenceDto dto, CancellationToken ct = default) =>
        PostAsync<ExigenceDto>($"{Racine(projetId)}/idees/{ideeId}/convertir-exigence", dto, ct);
}
