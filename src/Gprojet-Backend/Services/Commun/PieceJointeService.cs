using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Repositories.Organisation;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Services.Commun;

public sealed class PieceJointeService(
    IPieceJointeRepository pieces,
    ICommentaireRepository cibles,
    IAgentRepository agents,
    IStockageFichiers stockage,
    IAnalyseurFichier analyseur,
    IOptions<PiecesJointesOptions> options) : IPieceJointeService
{
    private static readonly FileExtensionContentTypeProvider Types = new();

    public async Task<IReadOnlyList<PieceJointe>> ListerAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default)
    {
        await VerifierCibleAsync(type, cibleId, perimetre, ct);
        return await pieces.ListerAsync(ValeurEnumSql.VersSql(type), cibleId, ct);
    }

    public async Task<PieceJointe> AjouterAsync(TypeCibleCommentaire type, Guid cibleId, string nomFichier, Stream contenu, Perimetre perimetre, CancellationToken ct = default)
    {
        await VerifierCibleAsync(type, cibleId, perimetre, ct);

        // Le nom d'origine n'est qu'une métadonnée d'affichage : on garde le dernier segment, jamais un chemin.
        var nom = nomFichier[(nomFichier.LastIndexOfAny(['/', '\\']) + 1)..].Trim();
        var extension = Path.GetExtension(nom).ToLowerInvariant();
        if (nom.Length == 0 || nom.Length > 255 || nom.Any(char.IsControl) || !options.Value.Extensions.Contains(extension))
        {
            throw new RequeteInvalideException($"Type de fichier non autorisé ({(extension.Length == 0 ? "sans extension" : extension)}).");
        }

        var stocke = await stockage.EcrireAsync(contenu, options.Value.TailleMaxOctets, ct);
        try
        {
            await using var relu = stockage.Ouvrir(stocke.Chemin);
            if (!await analyseur.EstSainAsync(relu, nom, ct))
            {
                throw new RequeteInvalideException("Le fichier a été refusé par l'analyse de sécurité.");
            }
        }
        catch
        {
            stockage.Supprimer(stocke.Chemin);
            throw;
        }

        var piece = new PieceJointe
        {
            TypeCible = ValeurEnumSql.VersSql(type),
            CibleId = cibleId,
            NomFichier = nom,
            TypeMime = Types.TryGetContentType(nom, out var mime) ? mime : "application/octet-stream", // jamais le type déclaré par le client
            TailleOctets = stocke.TailleOctets,
            CheminStockage = stocke.Chemin,
            EmpreinteSha256 = stocke.EmpreinteSha256,
            TeleverseParId = perimetre.AgentId,
            TeleversePar = await agents.ObtenirAsync(perimetre.AgentId, ct) ?? throw new AccesRefuseException("Agent inconnu."),
        };
        pieces.Ajouter(piece);
        return piece;
    }

    public async Task<ContenuPieceJointe> OuvrirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default)
    {
        var piece = await ObtenirVisibleAsync(id, perimetre, ct);
        return new ContenuPieceJointe(piece, stockage.Ouvrir(piece.CheminStockage));
    }

    public async Task SupprimerAsync(Guid id, Perimetre perimetre, CancellationToken ct = default)
    {
        var piece = await ObtenirVisibleAsync(id, perimetre, ct);
        if (piece.TeleverseParId != perimetre.AgentId)
        {
            throw new AccesRefuseException("Seul l'auteur du téléversement peut supprimer cette pièce jointe.");
        }

        pieces.Supprimer(piece); // le fichier reste sur disque (suppression logique)
    }

    private async Task<PieceJointe> ObtenirVisibleAsync(Guid id, Perimetre perimetre, CancellationToken ct)
    {
        var piece = await pieces.ObtenirAsync(id, ct) ?? throw Introuvable();
        await VerifierCibleAsync(ValeurEnumSql.DepuisSql<TypeCibleCommentaire>(piece.TypeCible), piece.CibleId, perimetre, ct);
        return piece;
    }

    private async Task VerifierCibleAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct) =>
        _ = await cibles.ProjetIdDeLaCibleAsync(type, cibleId, perimetre, ct) ?? throw Introuvable();

    private static IntrouvableException Introuvable() => new("Pièce jointe ou élément introuvable.");
}
