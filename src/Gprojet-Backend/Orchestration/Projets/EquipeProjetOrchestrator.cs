using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Orchestration.Projets;

/// <summary>
/// Cas d'usage de l'équipe projet (H-077). Projet hors périmètre de lecture = 404 ; droit de gérer et règles métier contrôlés
/// par <see cref="IEquipeProjetService"/> (403 / 422 / 409). Une transaction par opération, sous verrou de la ligne du projet.
/// </summary>
public sealed class EquipeProjetOrchestrator(
    IProjetRepository projets,
    IEquipeProjetService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<AjouterMembreDto> validateurAjouter,
    IValidator<ModifierMembreDto> validateurModifier,
    IValidator<DesignerChefProjetDto> validateurChef)
{
    public async Task<IReadOnlyList<MembreProjetDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        return [.. (await projets.ListerMembresAsync(projetId, ct)).Select(m => ProjetMapper.VersDto(m) with { AgentLibelle = $"{m.Agent.Prenom} {m.Agent.Nom}" })];
    }

    public async Task<MembreProjetDto> AjouterAsync(Guid projetId, AjouterMembreDto dto, CancellationToken ct = default)
    {
        await validateurAjouter.ValidateAndThrowAsync(dto, ct);
        var saisie = new MembreProjet
        {
            RoleProjet = ProjetMapper.VersEntite(dto.RoleProjet),
            QuotaPct = dto.QuotaPct,
            DateDebut = dto.DateDebut,
            DateFin = dto.DateFin,
        };
        return await ExecuterAsync(projetId, (projet, c) =>
            service.AjouterAsync(projet, dto.AgentId, saisie, utilisateur.Id, horloge.Aujourdhui, c), ct);
    }

    public async Task<MembreProjetDto> ModifierAsync(Guid projetId, Guid membreId, ModifierMembreDto dto, CancellationToken ct = default)
    {
        await validateurModifier.ValidateAndThrowAsync(dto, ct);
        RoleProjet? role = dto.RoleProjet is { } r ? ProjetMapper.VersEntite(r) : null;
        return await ExecuterAsync(projetId, (projet, c) =>
            service.ModifierAsync(projet, membreId, role, dto.QuotaPct, dto.DateDebut, dto.DateFin, utilisateur.Id, horloge.Aujourdhui, c), ct);
    }

    public async Task<MembreProjetDto> DesignerChefAsync(Guid projetId, DesignerChefProjetDto dto, CancellationToken ct = default)
    {
        await validateurChef.ValidateAndThrowAsync(dto, ct);
        return await ExecuterAsync(projetId, (projet, c) =>
            service.DesignerChefAsync(projet, dto.AgentId, utilisateur.Id, horloge.Aujourdhui, c), ct);
    }

    public Task RetirerAsync(Guid projetId, Guid membreId, CancellationToken ct = default) =>
        ExecuterAsync(projetId, async (projet, c) => new ResultatEquipe(
            await service.RetirerAsync(projet, membreId, utilisateur.Id, horloge.Aujourdhui, c), null), ct);

    private async Task<MembreProjetDto> ExecuterAsync(Guid projetId, Func<Projet, CancellationToken, Task<ResultatEquipe>> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        ResultatEquipe? resultat = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourEquipeAsync(projetId, visibles, c) ?? throw Introuvable();
            resultat = await operation(projet, c);
            await unite.CommitAsync(c);
        }, ct);

        return ProjetMapper.VersDto(resultat!.Membre) with { Avertissement = resultat.Avertissement };
    }

    private static IntrouvableException Introuvable() => new("Projet introuvable.");
}
