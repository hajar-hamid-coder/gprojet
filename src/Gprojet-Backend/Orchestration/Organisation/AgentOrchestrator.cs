using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>
/// Cas d'usage des agents. Lecture : agents dont l'entité est dans le périmètre, plus sa propre fiche (hors périmètre = 404).
/// Écriture : l'agent et l'entité cible doivent être dans le périmètre (sinon 403) ; la politique « Administration » est exigée
/// par le contrôleur. Une transaction par méthode d'écriture.
/// </summary>
public sealed class AgentOrchestrator(
    IAgentRepository agents,
    IEntiteOrganisationnelleRepository entites,
    ICompetenceRepository competences,
    IAgentService service,
    IPerimetreCourant perimetres,
    IUnitOfWork unite,
    IValidator<CreerAgentDto> validateurCreer,
    IValidator<ModifierAgentDto> validateurModifier,
    IValidator<MuterAgentDto> validateurMuter,
    IValidator<DefinirCompetenceDto> validateurCompetence,
    IValidator<AgentRechercheDto> validateurRecherche)
{
    public async Task<PageDto<AgentDto>> RechercherAsync(AgentRechercheDto recherche, CancellationToken ct = default)
    {
        await validateurRecherche.ValidateAndThrowAsync(recherche, ct);
        var criteres = new RechercheAgents(recherche.Nom, recherche.Matricule, recherche.EntiteId, recherche.CompetenceId, recherche.NiveauMin);
        var page = new PageRequete { Page = recherche.Page, Taille = recherche.Taille };
        var resultat = await agents.RechercherAsync(await perimetres.ObtenirAsync(ct), criteres, page, ct);
        return new PageDto<AgentDto>([.. resultat.Elements.Select(AgentMapper.VersDto)], resultat.Total, resultat.Page, resultat.Taille);
    }

    public async Task<AgentDto> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        AgentMapper.VersDto(await ChargerVisibleAsync(id, ct));

    public async Task<IReadOnlyList<RattachementDto>> ListerRattachementsAsync(Guid id, CancellationToken ct = default)
    {
        await ChargerVisibleAsync(id, ct);
        return [.. (await agents.ListerRattachementsAsync(id, ct)).Select(AgentMapper.VersDto)];
    }

    public async Task<AgentDto> CreerAsync(CreerAgentDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        var entite = await ChargerEntiteModifiableAsync(dto.EntiteId, await perimetres.ObtenirAsync(ct), ct);

        Agent? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.CreerAsync(dto.Matricule, dto.Nom, dto.Prenom, dto.Email, dto.Telephone, entite, dto.FonctionId, dto.CapaciteHebdoH, c);
            await unite.CommitAsync(c);
        }, ct);
        return AgentMapper.VersDto(cree!);
    }

    public async Task<AgentDto> ModifierAsync(Guid id, ModifierAgentDto dto, CancellationToken ct = default)
    {
        await validateurModifier.ValidateAndThrowAsync(dto, ct);
        var agent = await ChargerModifiableAsync(id, ct);
        agents.AppliquerVersionAttendue(agent, dto.Version);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await service.ModifierAsync(agent, dto.Nom, dto.Prenom, dto.Email, dto.Telephone, dto.FonctionId, dto.CapaciteHebdoH, c);
            await unite.CommitAsync(c);
        }, ct);
        return AgentMapper.VersDto(agent);
    }

    public async Task<AgentDto> MuterAsync(Guid id, MuterAgentDto dto, CancellationToken ct = default)
    {
        await validateurMuter.ValidateAndThrowAsync(dto, ct);
        var agent = await ChargerModifiableAsync(id, ct);
        var cible = await ChargerEntiteModifiableAsync(dto.NouvelleEntiteId, await perimetres.ObtenirAsync(ct), ct);
        agents.AppliquerVersionAttendue(agent, dto.Version);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await service.MuterAsync(agent, cible, dto.Motif, c);
            await unite.CommitAsync(c);
        }, ct);
        return AgentMapper.VersDto(agent);
    }

    public async Task<AgentDto> DefinirCompetenceAsync(Guid id, Guid competenceId, DefinirCompetenceDto dto, CancellationToken ct = default)
    {
        await validateurCompetence.ValidateAndThrowAsync(dto, ct);
        var agent = await ChargerModifiableAsync(id, ct);
        var competence = await competences.GetByIdAsync(competenceId, ct) ?? throw new IntrouvableException("Compétence introuvable.");

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            service.DefinirCompetence(agent, competence, dto.Niveau);
            await unite.CommitAsync(c);
        }, ct);
        return AgentMapper.VersDto(agent);
    }

    public async Task<AgentDto> RetirerCompetenceAsync(Guid id, Guid competenceId, CancellationToken ct = default)
    {
        var agent = await ChargerModifiableAsync(id, ct);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            service.RetirerCompetence(agent, competenceId);
            await unite.CommitAsync(c);
        }, ct);
        return AgentMapper.VersDto(agent);
    }

    private async Task<Agent> ChargerVisibleAsync(Guid id, CancellationToken ct)
    {
        var agent = await agents.ObtenirAsync(id, ct);
        var perimetre = await perimetres.ObtenirAsync(ct);
        return agent is not null && (agent.Id == perimetre.AgentId || perimetre.Contient(agent.Entite.Chemin)) ? agent : throw Introuvable();
    }

    private async Task<Agent> ChargerModifiableAsync(Guid id, CancellationToken ct)
    {
        var agent = await agents.ObtenirAsync(id, ct) ?? throw Introuvable();
        return (await perimetres.ObtenirAsync(ct)).Contient(agent.Entite.Chemin) ? agent : throw new AccesRefuseException("L'agent est hors de votre périmètre.");
    }

    private async Task<EntiteOrganisationnelle> ChargerEntiteModifiableAsync(Guid id, Perimetre perimetre, CancellationToken ct)
    {
        var entite = await entites.GetByIdAsync(id, ct) ?? throw new RequeteInvalideException("Entité inconnue.");
        return perimetre.Contient(entite.Chemin) ? entite : throw new AccesRefuseException("L'entité est hors de votre périmètre.");
    }

    private static IntrouvableException Introuvable() => new("Agent introuvable.");
}
