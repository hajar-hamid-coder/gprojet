using System.Globalization;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Api;

/// <summary>Projets et leurs sous-ressources en lecture (API /api/projets).</summary>
public sealed class ProjetsApiClient(HttpClient http) : ApiClientBase(http)
{
    private const string Racine = "api/projets";

    public async Task<PageDto<ProjetResumeDto>> RechercherAsync(ProjetRechercheDto r, CancellationToken ct = default)
    {
        var criteres = new List<string>();
        void Ajouter(string cle, object? valeur)
        {
            if (valeur is not null)
            {
                criteres.Add($"{cle}={Uri.EscapeDataString(Convert.ToString(valeur, CultureInfo.InvariantCulture)!)}");
            }
        }

        Ajouter("statut", r.Statut);
        Ajouter("typeProjetId", r.TypeProjetId);
        Ajouter("priorite", r.Priorite);
        Ajouter("meteo", r.Meteo);
        Ajouter("entiteId", r.EntiteId);
        Ajouter("page", r.Page);
        Ajouter("taille", r.Taille);
        return await GetAsync<PageDto<ProjetResumeDto>>($"{Racine}?{string.Join('&', criteres)}", ct)
            ?? new PageDto<ProjetResumeDto>([], 0, r.Page, r.Taille);
    }

    public async Task<IReadOnlyList<EntiteCreationDto>> ListerEntitesCreationAsync(CancellationToken ct = default) =>
        await GetAsync<List<EntiteCreationDto>>($"{Racine}/entites-creation", ct) ?? [];

    public Task<ProjetDto?> ObtenirAsync(Guid id, CancellationToken ct = default) => GetAsync<ProjetDto>($"{Racine}/{id}", ct);

    public Task<ProjetDto?> CreerAsync(CreerProjetDto dto, CancellationToken ct = default) => PostAsync<ProjetDto>(Racine, dto, ct);

    public async Task<FileAffectationDto> ObtenirFileAffectationAsync(CancellationToken ct = default) =>
        await GetAsync<FileAffectationDto>($"{Racine}/a-affecter", ct) ?? new FileAffectationDto([], []);

    public async Task<IReadOnlyList<AffectationDto>> ListerAffectationsAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<AffectationDto>>($"{Racine}/{id}/affectations", ct) ?? [];

    public Task<AffectationDto?> AffecterAsync(Guid id, AffecterProjetDto dto, CancellationToken ct = default) =>
        PostAsync<AffectationDto>($"{Racine}/{id}/affectations", dto, ct);

    public Task<AffectationDto?> AccepterAsync(Guid id, Guid affectationId, CancellationToken ct = default) =>
        PostAsync<AffectationDto>($"{Racine}/{id}/affectations/{affectationId}/acceptation", null, ct);

    public Task<AffectationDto?> RenvoyerAsync(Guid id, Guid affectationId, RenvoyerAffectationDto dto, CancellationToken ct = default) =>
        PostAsync<AffectationDto>($"{Racine}/{id}/affectations/{affectationId}/renvoi", dto, ct);

    public Task<AffectationDto?> AnnulerAsync(Guid id, Guid affectationId, CancellationToken ct = default) =>
        PostAsync<AffectationDto>($"{Racine}/{id}/affectations/{affectationId}/annulation", null, ct);

    public Task<AffectationDto?> ReaffecterAsync(Guid id, Guid affectationId, ReaffecterProjetDto dto, CancellationToken ct = default) =>
        PostAsync<AffectationDto>($"{Racine}/{id}/affectations/{affectationId}/reaffectation", dto, ct);

    public async Task<IReadOnlyList<MembreProjetDto>> ListerMembresAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<MembreProjetDto>>($"{Racine}/{id}/membres", ct) ?? [];

    public async Task<IReadOnlyList<JalonDto>> ListerJalonsAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<JalonDto>>($"{Racine}/{id}/jalons", ct) ?? [];

    public async Task<IReadOnlyList<ElementRaidDto>> ListerRaidAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<ElementRaidDto>>($"{Racine}/{id}/raid", ct) ?? [];

    public async Task<IReadOnlyList<HistoriqueProjetDto>> ListerHistoriqueAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<HistoriqueProjetDto>>($"{Racine}/{id}/historique", ct) ?? [];
}
