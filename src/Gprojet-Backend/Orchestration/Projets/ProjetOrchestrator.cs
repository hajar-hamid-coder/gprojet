using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Orchestration.Projets;

/// <summary>Cas d'usage des projets. Toute lecture passe par le périmètre courant (hors périmètre = 404) ; une transaction par écriture.</summary>
public sealed class ProjetOrchestrator(
    IProjetRepository projets,
    IProjetService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<CreerProjetDto> validateurCreer)
{
    public async Task<ProjetDto> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        ProjetMapper.VersDto(await projets.ObtenirAsync(id, await perimetre.ObtenirAsync(ct), ct)
                             ?? throw new IntrouvableException("Projet introuvable."));

    public async Task<ProjetDto> CreerAsync(CreerProjetDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        var saisie = new Projet
        {
            Intitule = dto.Intitule,
            Description = dto.Description,
            Objectifs = dto.Objectifs,
            Perimetre = dto.Perimetre,
            TypeProjetId = dto.TypeProjetId,
            Priorite = ProjetMapper.VersEntite(dto.Priorite),
            Classification = ProjetMapper.VersEntite(dto.Classification),
            DateDebutPrevue = dto.DateDebutPrevue,
            DateFinPrevue = dto.DateFinPrevue,
        };

        Projet? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.CreerAsync(saisie, utilisateur.Id, dto.EntiteId, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
        }, ct);
        return ProjetMapper.VersDto(cree!);
    }
}
