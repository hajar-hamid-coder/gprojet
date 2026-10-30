using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>
/// Cas d'usage des commentaires. Élément hors périmètre = 404 ; modification et suppression réservées à l'auteur (403).
/// Les événements de mention sont publiés après la validation de la transaction.
/// </summary>
public sealed class CommentaireOrchestrator(
    ICommentaireService service,
    IPerimetreCourant perimetre,
    IUnitOfWork unite,
    IPublicateurEvenements evenements,
    IValidator<SaisieCommentaireDto> validateurSaisie,
    IValidator<ModifierCommentaireDto> validateurModifier)
{
    public async Task<IReadOnlyList<CommentaireDto>> ListerAsync(TypeDeCibleCommentaire type, Guid cibleId, CancellationToken ct = default)
    {
        var fil = await service.ListerAsync(CommentaireMapper.VersEntite(type), cibleId, await perimetre.ObtenirAsync(ct), ct);
        return [.. fil.Select(l => VersDto(l.Commentaire, l.Profondeur))];
    }

    public async Task<CommentaireDto> AjouterAsync(SaisieCommentaireDto dto, CancellationToken ct = default)
    {
        await validateurSaisie.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        return await EcrireAsync(() => service.AjouterAsync(CommentaireMapper.VersEntite(dto.TypeCible), dto.CibleId, dto.ParentId, dto.Contenu.Trim(), visibles, ct), ct);
    }

    public async Task<CommentaireDto> ModifierAsync(Guid id, ModifierCommentaireDto dto, CancellationToken ct = default)
    {
        await validateurModifier.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        return await EcrireAsync(() => service.ModifierAsync(id, dto.Contenu.Trim(), visibles, ct), ct);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await service.SupprimerAsync(id, visibles, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    private async Task<CommentaireDto> EcrireAsync(Func<Task<ResultatCommentaire>> operation, CancellationToken ct)
    {
        ResultatCommentaire? resultat = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            resultat = await operation();
            await unite.CommitAsync(c);
        }, ct);

        foreach (var evenement in resultat!.Evenements)
        {
            await evenements.PublierAsync(evenement, ct);
        }

        return VersDto(resultat.Commentaire, 0);
    }

    private static CommentaireDto VersDto(Commentaire c, int profondeur) =>
        CommentaireMapper.VersDto(c, profondeur, $"{c.Auteur.Prenom} {c.Auteur.Nom}");
}
