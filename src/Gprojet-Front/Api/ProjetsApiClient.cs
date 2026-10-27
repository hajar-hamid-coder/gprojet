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

    public Task<MembreProjetDto?> AjouterMembreAsync(Guid id, AjouterMembreDto dto, CancellationToken ct = default) =>
        PostAsync<MembreProjetDto>($"{Racine}/{id}/membres", dto, ct);

    public Task<MembreProjetDto?> ModifierMembreAsync(Guid id, Guid membreId, ModifierMembreDto dto, CancellationToken ct = default) =>
        PutAsync<MembreProjetDto>($"{Racine}/{id}/membres/{membreId}", dto, ct);

    public Task RetirerMembreAsync(Guid id, Guid membreId, CancellationToken ct = default) => DeleteAsync($"{Racine}/{id}/membres/{membreId}", ct);

    public Task<MembreProjetDto?> DesignerChefAsync(Guid id, DesignerChefProjetDto dto, CancellationToken ct = default) =>
        PutAsync<MembreProjetDto>($"{Racine}/{id}/chef-projet", dto, ct);

    public Task<JalonDto?> CreerJalonAsync(Guid id, SaisieJalonDto dto, CancellationToken ct = default) => PostAsync<JalonDto>($"{Racine}/{id}/jalons", dto, ct);

    public Task<JalonDto?> ModifierJalonAsync(Guid id, Guid jalonId, SaisieJalonDto dto, CancellationToken ct = default) =>
        PutAsync<JalonDto>($"{Racine}/{id}/jalons/{jalonId}", dto, ct);

    public Task SupprimerJalonAsync(Guid id, Guid jalonId, CancellationToken ct = default) => DeleteAsync($"{Racine}/{id}/jalons/{jalonId}", ct);

    public Task<ElementRaidDto?> CreerRaidAsync(Guid id, SaisieRaidDto dto, CancellationToken ct = default) => PostAsync<ElementRaidDto>($"{Racine}/{id}/raid", dto, ct);

    public Task<ElementRaidDto?> ModifierRaidAsync(Guid id, Guid elementId, SaisieRaidDto dto, CancellationToken ct = default) =>
        PutAsync<ElementRaidDto>($"{Racine}/{id}/raid/{elementId}", dto, ct);

    public Task SupprimerRaidAsync(Guid id, Guid elementId, CancellationToken ct = default) => DeleteAsync($"{Racine}/{id}/raid/{elementId}", ct);

    public async Task<IReadOnlyList<HistoriqueProjetDto>> ListerHistoriqueAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<HistoriqueProjetDto>>($"{Racine}/{id}/historique", ct) ?? [];
}
