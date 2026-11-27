using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>
/// Jetons d'accès personnels de l'agent courant (P16-T05) : chacun ne voit et ne révoque que les siens (autrui : 404). La valeur n'est renvoyée
/// qu'à la création. <see cref="AuthentifierAsync"/> sert l'authentification de l'API publique : aucun détail sur la cause d'un refus.
/// </summary>
public sealed class JetonOrchestrator(
    IJetonService service, IJetonRepository jetons, ICurrentUser utilisateur, IUnitOfWork unite, IHorloge horloge, IValidator<SaisieJetonDto> validateur)
{
    public async Task<IReadOnlyList<JetonDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await jetons.ListerDeAgentAsync(utilisateur.Id, ct)).Select(JetonMapper.VersDto)];

    public async Task<JetonCreeDto> CreerAsync(SaisieJetonDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var jeton = JetonMapper.VersEntite(dto, utilisateur.Id);
        var valeur = string.Empty;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            valeur = await service.CreerAsync(jeton, dto.JoursValidite, horloge.Maintenant, c);
            await unite.CommitAsync(c);
        }, ct);
        return new JetonCreeDto(JetonMapper.VersDto(jeton), valeur);
    }

    public Task RevoquerAsync(Guid jetonId, CancellationToken ct = default) =>
        unite.ExecuterDansTransactionAsync(async c =>
        {
            service.Revoquer(await jetons.ObtenirAsync(utilisateur.Id, jetonId, c) ?? throw new IntrouvableException("Jeton introuvable."), horloge.Maintenant);
            await unite.CommitAsync(c);
        }, ct);

    /// <summary>Jeton valide (ni révoqué ni expiré) correspondant à la valeur : matricule du propriétaire, id et portée ; null sinon.</summary>
    public async Task<(string Matricule, Guid JetonId, PorteeJeton Portee)?> AuthentifierAsync(string valeur, CancellationToken ct = default)
    {
        var jeton = await service.VerifierAsync(valeur, horloge.Maintenant, ct);
        return jeton is null ? null : (jeton.Agent.Matricule, jeton.Id, JetonMapper.VersDto(jeton.Portee));
    }
}
