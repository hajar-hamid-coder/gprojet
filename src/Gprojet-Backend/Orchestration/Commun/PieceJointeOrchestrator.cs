using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Flux d'un fichier à télécharger (à fermer par l'appelant) avec ses métadonnées d'en-tête.</summary>
public sealed record FichierATelecharger(Stream Flux, string NomFichier, string TypeMime);

/// <summary>Cas d'usage des pièces jointes. Élément ou pièce hors périmètre = 404 ; suppression réservée à l'auteur (403).</summary>
public sealed class PieceJointeOrchestrator(
    IPieceJointeService service,
    IPerimetreCourant perimetre,
    IUnitOfWork unite,
    IValidator<TeleversementPieceJointeDto> validateur)
{
    public async Task<IReadOnlyList<PieceJointeDto>> ListerAsync(TypeDeCibleCommentaire type, Guid cibleId, CancellationToken ct = default)
    {
        var liste = await service.ListerAsync(PieceJointeMapper.VersEntite(type), cibleId, await perimetre.ObtenirAsync(ct), ct);
        return [.. liste.Select(VersDto)];
    }

    public async Task<PieceJointeDto> TeleverserAsync(TeleversementPieceJointeDto dto, Stream contenu, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        PieceJointe? piece = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            piece = await service.AjouterAsync(PieceJointeMapper.VersEntite(dto.TypeCible), dto.CibleId, dto.NomFichier, contenu, visibles, c);
            await unite.CommitAsync(c);
        }, ct);
        return VersDto(piece!);
    }

    public async Task<FichierATelecharger> TelechargerAsync(Guid id, CancellationToken ct = default)
    {
        var contenu = await service.OuvrirAsync(id, await perimetre.ObtenirAsync(ct), ct);
        return new FichierATelecharger(contenu.Flux, contenu.PieceJointe.NomFichier, contenu.PieceJointe.TypeMime);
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

    private static PieceJointeDto VersDto(PieceJointe p) => PieceJointeMapper.VersDto(p, $"{p.TeleversePar.Prenom} {p.TeleversePar.Nom}");
}
