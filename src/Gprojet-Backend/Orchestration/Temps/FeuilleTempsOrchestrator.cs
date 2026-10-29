using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Mapping.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>
/// Feuilles de temps et saisies de l'agent courant (H-114) : chacun n'accède qu'à sa propre feuille (saisie d'un autre = 404).
/// La lecture ne crée rien (brouillon vide virtuel) ; la feuille naît à la première saisie de la semaine. Les écritures
/// passent par le verrou de la feuille, qui rend sûr le plafond de 24 h par jour sous concurrence.
/// </summary>
public sealed class FeuilleTempsOrchestrator(
    IFeuilleTempsRepository feuilles,
    ISaisieTempsService service,
    IValidationTempsService validation,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisirTempsDto> validateur)
{
    public async Task<FeuilleTempsDto> ObtenirAsync(DateOnly jour, CancellationToken ct = default)
    {
        var semaine = SemaineTemps.LundiDe(jour);
        var feuille = await feuilles.ObtenirAvecSaisiesAsync(utilisateur.Id, semaine, ct);
        return feuille is null ? FeuilleTempsMapper.Vide(semaine) : FeuilleTempsMapper.VersDto(feuille);
    }

    /// <summary>Soumet la feuille de la semaine contenant <paramref name="jour"/> (sous le verrou de la feuille, comme les saisies).</summary>
    public async Task<FeuilleTempsDto> SoumettreAsync(DateOnly jour, CancellationToken ct = default)
    {
        var semaine = SemaineTemps.LundiDe(jour);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await validation.SoumettreAsync(await feuilles.VerrouillerAsync(utilisateur.Id, semaine, c), horloge.Maintenant, c);
            await unite.CommitAsync(c);
        }, ct);
        return await ObtenirAsync(semaine, ct);
    }

    public async Task<SaisieTempsDto> CreerAsync(SaisirTempsDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        var saisie = Saisir(dto);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var semaine = SemaineTemps.LundiDe(dto.DateSaisie);
            var feuille = await feuilles.VerrouillerAsync(utilisateur.Id, semaine, c) ?? service.CreerFeuille(utilisateur.Id, semaine);
            await service.AjouterAsync(feuille, saisie, visibles, c);
            await unite.CommitAsync(c);
        }, ct);
        return FeuilleTempsMapper.VersDto(saisie);
    }

    public async Task<SaisieTempsDto> ModifierAsync(Guid id, SaisirTempsDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        SaisieTemps? existante = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            existante = await ObtenirAsync(id, c);
            feuilles.AppliquerVersionAttendue(existante, dto.Version);
            await service.ModifierAsync(existante, Saisir(dto), visibles, c);
            await unite.CommitAsync(c);
        }, ct);
        return FeuilleTempsMapper.VersDto(existante!);
    }

    public Task SupprimerAsync(Guid id, CancellationToken ct = default) =>
        unite.ExecuterDansTransactionAsync(async c =>
        {
            service.Supprimer(await ObtenirAsync(id, c));
            await unite.CommitAsync(c);
        }, ct);

    private async Task<SaisieTemps> ObtenirAsync(Guid id, CancellationToken ct) =>
        await feuilles.ObtenirVerrouilleeAsync(id, utilisateur.Id, ct) ?? throw new IntrouvableException("Saisie de temps introuvable.");

    private static SaisieTemps Saisir(SaisirTempsDto dto) => new()
    {
        DateSaisie = dto.DateSaisie,
        DureeH = dto.DureeH,
        CategorieId = dto.CategorieId,
        TacheId = dto.TacheId,
        TicketId = dto.TicketId,
        Commentaire = dto.Commentaire,
    };
}
