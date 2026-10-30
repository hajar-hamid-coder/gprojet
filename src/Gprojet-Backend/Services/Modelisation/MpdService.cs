using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class MpdService(IModeleRepository modeles) : IMpdService
{
    public async Task<ResultatGenerationMpd> GenererSqlAsync(ModeleDomaine complet, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(complet);
        var bloquants = ControleCoherence.Controler(complet).Where(d => d.Gravite == GraviteDefaut.Erreur).ToList();
        if (bloquants.Count > 0)
        {
            return new ResultatGenerationMpd(bloquants, null);
        }

        var tables = await modeles.ChargerMldAsync(complet.Id, suivi: false, ct);
        if (tables.Count == 0)
        {
            throw new RegleMetierException("Le MLD du modèle n'a pas été généré : générez-le avant le script SQL.");
        }

        var cles = await modeles.ChargerClesEtrangeresAsync(complet.Id, suivi: false, ct);
        return new ResultatGenerationMpd([], GenerateurMpdPostgres.Generer(Fusionner(tables, cles, TransformationMcdMld.Calculer(complet))));
    }

    /// <summary>
    /// MLD persisté vu comme MLD calculé, avec les contraintes recalculées de la table de même source (sinon de même nom) ; une colonne de contrainte
    /// est retrouvée par sa source (attribut, patte de la FK, sinon nom) et prend son nom persisté ; une contrainte dont une colonne n'existe plus est omise.
    /// </summary>
    internal static IEnumerable<TableCalculee> Fusionner(IReadOnlyList<TableBd> tables, IReadOnlyList<CleEtrangere> cles, IReadOnlyList<TableCalculee> calcule)
    {
        foreach (var t in tables)
        {
            var sesCles = cles.Where(k => k.TableId == t.Id).ToList();
            var calculee = calcule.FirstOrDefault(c => (c.EntiteSourceId ?? c.AssociationSourceId) is not null
                                                       && c.EntiteSourceId == t.EntiteSourceId && c.AssociationSourceId == t.AssociationSourceId)
                           ?? calcule.FirstOrDefault(c => c.Schema == t.SchemaBd && c.Nom == t.Nom);
            var noms = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var c in calculee?.Colonnes ?? [])
            {
                var persiste = c.AttributSourceId is { } a ? t.Colonnes.FirstOrDefault(x => x.AttributSourceId == a)?.Nom
                    : c.PatteSourceId is { } p ? sesCles.FirstOrDefault(k => k.PatteSourceId == p)?.Colonne.Nom
                    : t.Colonnes.FirstOrDefault(x => x.Nom == c.Nom)?.Nom;
                if (persiste is not null)
                {
                    noms[c.Nom] = persiste;
                }
            }

            yield return new TableCalculee(t.SchemaBd, t.Nom, t.EntiteSourceId, t.AssociationSourceId,
                [.. t.Colonnes.Select(c => new ColonneCalculee(c.Nom, c.TypePhysique, c.EstNullable, c.EstClePrimaire, c.ValeurDefaut, c.Ordre, c.AttributSourceId, null))],
                [.. sesCles.Select(k => new CleEtrangereCalculee(k.Nom, k.Colonne.Nom, k.TableReferencee.EntiteSourceId ?? Guid.Empty, k.TableReferencee.SchemaBd,
                    k.TableReferencee.Nom, k.ColonneReferencee.Nom, k.OnDelete, k.PatteSourceId))],
                [.. (calculee?.Contraintes ?? []).Where(c => c.Colonnes.All(noms.ContainsKey)).Select(c => GenerateurMpdPostgres.Renommer(c, x => noms[x]))]);
        }
    }
}
