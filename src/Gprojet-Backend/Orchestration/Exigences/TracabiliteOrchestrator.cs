using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>
/// Matrice de traçabilité d'un projet (lecture seule, observateur compris) : exigence, cas d'utilisation, écran, entité, ticket, test, merge request ;
/// trous et export CSV. Projet hors périmètre : 404. Cas d'utilisation et tests : non modélisés, colonnes « non disponibles ». Plafond : au-delà de
/// <see cref="Plafond"/> exigences courantes ou écrans, 400 (une matrice tronquée signalerait de faux trous).
/// </summary>
public sealed class TracabiliteOrchestrator(IProjetRepository projets, IPerimetreCourant perimetre, ITracabiliteRepository tracabilite)
{
    public const int Plafond = 5000;

    private static readonly (ColonneTracabilite Colonne, TypeLienTracabilite? Lien)[] Colonnes =
    [
        (ColonneTracabilite.CasUtilisation, null),
        (ColonneTracabilite.Ecran, TypeLienTracabilite.Ecran),
        (ColonneTracabilite.Entite, TypeLienTracabilite.Entite),
        (ColonneTracabilite.Ticket, TypeLienTracabilite.Ticket),
        (ColonneTracabilite.Test, null),
        (ColonneTracabilite.MergeRequest, TypeLienTracabilite.MergeRequest),
        (ColonneTracabilite.RegleGestion, TypeLienTracabilite.RegleGestion),
    ];

    public async Task<MatriceTracabiliteDto> MatriceAsync(Guid projetId, CancellationToken ct = default)
    {
        await ProjetAsync(projetId, ct);
        var (donnees, trous) = await ChargerAsync(projetId, ct);
        return Matrice(projetId, donnees, trous);
    }

    public async Task<TrousTracabiliteDto> TrousAsync(Guid projetId, CancellationToken ct = default)
    {
        await ProjetAsync(projetId, ct);
        var (_, trous) = await ChargerAsync(projetId, ct);
        var totaux = Enum.GetValues<TypeTrouTracabilite>()
            .Select(t => new TotalTrousDto(TracabiliteMapper.VersDto(t), trous.Count(x => x.Type == t),
                t != TypeTrouTracabilite.ExigenceSansTest || DetecteurTrousTracabilite.TestsModelises))
            .ToList();
        return new TrousTracabiliteDto([.. trous.Select(TracabiliteMapper.VersDto)], totaux, trous.Count);
    }

    /// <exception cref="RequeteInvalideException">Format autre que <c>csv</c>.</exception>
    public async Task<FichierExport> ExporterAsync(Guid projetId, string? format, CancellationToken ct = default)
    {
        var code = await ProjetAsync(projetId, ct);
        if (!string.Equals(format ?? "csv", "csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new RequeteInvalideException("Format d'export inconnu : seul « csv » est disponible.");
        }

        var (donnees, trous) = await ChargerAsync(projetId, ct);
        return new FichierExport(ExportCsvTracabilite.Generer(Matrice(projetId, donnees, trous)), ExportCsvTracabilite.TypeMime, ExportCsvTracabilite.NomFichier(code));
    }

    private async Task<string> ProjetAsync(Guid projetId, CancellationToken ct) =>
        (await projets.ObtenirAsync(projetId, await perimetre.ObtenirAsync(ct), ct))?.Code ?? throw new IntrouvableException("Projet introuvable.");

    private async Task<(DonneesTracabilite Donnees, IReadOnlyList<TrouTracabilite> Trous)> ChargerAsync(Guid projetId, CancellationToken ct)
    {
        var donnees = await tracabilite.ChargerAsync(projetId, Plafond, ct);
        if (donnees.Exigences.Count > Plafond || donnees.Ecrans.Count > Plafond)
        {
            throw new RequeteInvalideException($"Matrice trop volumineuse : au plus {Plafond} exigences courantes et {Plafond} écrans.");
        }

        return (donnees, DetecteurTrousTracabilite.Detecter(donnees));
    }

    private static MatriceTracabiliteDto Matrice(Guid projetId, DonneesTracabilite donnees, IReadOnlyList<TrouTracabilite> trous)
    {
        var liens = donnees.Liens.ToLookup(l => l.ExigenceId);
        var avecTrou = trous.Select(t => t.ObjetId).ToHashSet();
        List<ElementTraceDto> De(Guid id, TypeLienTracabilite type) =>
            [.. liens[id].Where(l => l.Type == type).OrderBy(l => l.Code, StringComparer.Ordinal).Select(TracabiliteMapper.VersDto)];

        var lignes = donnees.Exigences.Select(e => new LigneTracabiliteDto(
            e.Id, e.Numero, e.Titre, TracabiliteMapper.VersDto(e.Type), TracabiliteMapper.VersDto(e.Statut),
            !DetecteurTrousTracabilite.EstPriseEnCompte(e) ? StatutDeCouverture.NonConcernee
                : avecTrou.Contains(e.Id) ? StatutDeCouverture.Incomplete : StatutDeCouverture.Couverte,
            De(e.Id, TypeLienTracabilite.Ecran), De(e.Id, TypeLienTracabilite.Entite), De(e.Id, TypeLienTracabilite.Ticket),
            De(e.Id, TypeLienTracabilite.MergeRequest), De(e.Id, TypeLienTracabilite.RegleGestion))).ToList();

        var colonnes = Colonnes.Select(c =>
        {
            if (c.Lien is not { } type)
            {
                return new CouvertureColonneDto(c.Colonne, false, 0, 0);
            }

            // Écran, entité, ticket : exigences où la colonne est exigée ; merge request et règle de gestion (informatives) : toutes les exigences prises en compte.
            var concernees = donnees.Exigences.Where(e => type is TypeLienTracabilite.MergeRequest or TypeLienTracabilite.RegleGestion
                ? DetecteurTrousTracabilite.EstPriseEnCompte(e) : DetecteurTrousTracabilite.EstExige(e, type)).ToList();
            return new CouvertureColonneDto(c.Colonne, true, concernees.Count, concernees.Count(e => liens[e.Id].Any(l => l.Type == type)));
        }).ToList();

        return new MatriceTracabiliteDto(projetId, lignes, colonnes, trous.Count);
    }
}
