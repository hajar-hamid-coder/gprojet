using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Api;

/// <summary>Organigramme et agents (API /api/organisation).</summary>
public sealed class OrganisationApiClient(HttpClient http) : ApiClientBase(http)
{
    private const string Entites = "api/organisation/entites";

    public async Task<IReadOnlyList<EntiteOrganisationnelleDto>> ListerEntitesAsync(CancellationToken ct = default) =>
        await GetAsync<List<EntiteOrganisationnelleDto>>(Entites, ct) ?? [];

    public Task<EntiteOrganisationnelleDto?> CreerEntiteAsync(CreerEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteOrganisationnelleDto>(Entites, dto, ct);

    public Task<EntiteOrganisationnelleDto?> DeplacerEntiteAsync(Guid id, DeplacerEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteOrganisationnelleDto>($"{Entites}/{id}/deplacer", dto, ct);

    public Task<EntiteOrganisationnelleDto?> NommerResponsableAsync(Guid id, NommerResponsableDto dto, CancellationToken ct = default) =>
        PutAsync<EntiteOrganisationnelleDto>($"{Entites}/{id}/responsable", dto, ct);

    public Task<EntiteOrganisationnelleDto?> DesactiverEntiteAsync(Guid id, VersionEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteOrganisationnelleDto>($"{Entites}/{id}/desactiver", dto, ct);

    private const string Agents = "api/organisation/agents";

    /// <summary>Agents de l'entite et de ses sous-entites, pagines.</summary>
    public Task<PageDto<AgentDto>> RechercherAgentsAsync(Guid entiteId, int page, int taille, CancellationToken ct = default) =>
        RechercherAgentsAsync(new AgentRechercheDto { EntiteId = entiteId, Page = page, Taille = taille }, ct);

    public async Task<PageDto<AgentDto>> RechercherAgentsAsync(AgentRechercheDto r, CancellationToken ct = default)
    {
        var criteres = new List<string>();
        void Ajouter(string cle, object? valeur)
        {
            if (valeur is not null and not "")
            {
                criteres.Add($"{cle}={Uri.EscapeDataString(Convert.ToString(valeur, System.Globalization.CultureInfo.InvariantCulture)!)}");
            }
        }

        Ajouter("nom", r.Nom);
        Ajouter("matricule", r.Matricule);
        Ajouter("entiteId", r.EntiteId);
        Ajouter("competenceId", r.CompetenceId);
        Ajouter("niveauMin", r.NiveauMin);
        Ajouter("page", r.Page);
        Ajouter("taille", r.Taille);
        return await GetAsync<PageDto<AgentDto>>($"{Agents}?{string.Join('&', criteres)}", ct)
            ?? new PageDto<AgentDto>([], 0, r.Page, r.Taille);
    }

    public async Task<IReadOnlyList<CompetenceDto>> ListerCompetencesAsync(CancellationToken ct = default) =>
        await GetAsync<List<CompetenceDto>>("api/organisation/competences", ct) ?? [];

    public Task<AgentDto?> ObtenirAgentAsync(Guid id, CancellationToken ct = default) =>
        GetAsync<AgentDto>($"{Agents}/{id}", ct);

    public async Task<IReadOnlyList<RattachementDto>> ListerRattachementsAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<RattachementDto>>($"{Agents}/{id}/rattachements", ct) ?? [];

    public Task<AgentDto?> MuterAgentAsync(Guid id, MuterAgentDto dto, CancellationToken ct = default) =>
        PostAsync<AgentDto>($"{Agents}/{id}/muter", dto, ct);

    public Task<AgentDto?> DefinirCompetenceAsync(Guid id, Guid competenceId, DefinirCompetenceDto dto, CancellationToken ct = default) =>
        PutAsync<AgentDto>($"{Agents}/{id}/competences/{competenceId}", dto, ct);

    public Task RetirerCompetenceAsync(Guid id, Guid competenceId, CancellationToken ct = default) =>
        DeleteAsync($"{Agents}/{id}/competences/{competenceId}", ct);

    public async Task<IReadOnlyList<AbsenceDto>> ListerAbsencesAsync(Guid agentId, int annee, CancellationToken ct = default) =>
        await GetAsync<List<AbsenceDto>>($"api/organisation/absences?agentId={agentId}&annee={annee}", ct) ?? [];

    private const string Delegations = "api/organisation/delegations";
    private const string Absences = "api/organisation/absences";
    private const string JoursFeries = "api/organisation/jours-feries";

    public async Task<IReadOnlyList<DelegationDto>> ListerDelegationsAsync(CancellationToken ct = default) =>
        await GetAsync<List<DelegationDto>>(Delegations, ct) ?? [];

    public Task<DelegationDto?> CreerDelegationAsync(CreerDelegationDto dto, CancellationToken ct = default) =>
        PostAsync<DelegationDto>(Delegations, dto, ct);

    public Task RevoquerDelegationAsync(Guid id, CancellationToken ct = default) => DeleteAsync($"{Delegations}/{id}", ct);

    public Task<AbsenceDto?> DeclarerAbsenceAsync(DeclarerAbsenceDto dto, CancellationToken ct = default) =>
        PostAsync<AbsenceDto>(Absences, dto, ct);

    public Task SupprimerAbsenceAsync(Guid id, CancellationToken ct = default) => DeleteAsync($"{Absences}/{id}", ct);

    public async Task<IReadOnlyList<JourFerieDto>> ListerJoursFeriesAsync(int annee, CancellationToken ct = default) =>
        await GetAsync<List<JourFerieDto>>($"{JoursFeries}?annee={annee}", ct) ?? [];

    public Task<JourFerieDto?> DefinirJourFerieAsync(DefinirJourFerieDto dto, CancellationToken ct = default) =>
        PostAsync<JourFerieDto>(JoursFeries, dto, ct);

    public Task SupprimerJourFerieAsync(Guid id, CancellationToken ct = default) => DeleteAsync($"{JoursFeries}/{id}", ct);
}
