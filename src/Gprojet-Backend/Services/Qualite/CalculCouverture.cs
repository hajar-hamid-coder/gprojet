using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Services.Qualite;

/// <summary>
/// Couverture des exigences par les tests, calcul pur. Périmètre : exigences courantes hors rejetées et obsolètes. Un cas couvre l'exigence de même numéro
/// (une nouvelle version d'exigence garde ses cas). Statut : aucun cas actif = NonCouverte ; un dernier résultat en échec ou bloqué = EnEchec ;
/// tous les cas ont un dernier résultat passé (ou non applicable, au moins un passé) = Passee ; sinon NonExecutee. Pourcentage = couvertes / total, à 0,1.
/// </summary>
public static class CalculCouverture
{
    public static ResultatCouverture Calculer(IEnumerable<Exigence> exigences, IEnumerable<CasTest> casActifs, IReadOnlyDictionary<Guid, StatutExecutionTest> derniers)
    {
        var parNumero = casActifs.Where(c => c.Exigence is not null).ToLookup(c => c.Exigence!.Numero);
        var lignes = exigences
            .Where(e => e.EstCourante && e.Statut is not (StatutExigence.Rejetee or StatutExigence.Obsolete))
            .OrderBy(e => e.Numero)
            .Select(e =>
            {
                var cas = parNumero[e.Numero].ToList();
                return new LigneCouvertureTest(e.Id, e.Numero, e.Titre, cas.Count, StatutDe(cas, derniers));
            })
            .ToList();
        var couvertes = lignes.Count(l => l.Statut != StatutCouvertureTest.NonCouverte);
        return new ResultatCouverture(
            lignes.Count, couvertes,
            lignes.Count(l => l.Statut == StatutCouvertureTest.Passee),
            lignes.Count(l => l.Statut == StatutCouvertureTest.EnEchec),
            lignes.Count == 0 ? 0m : Math.Round(100m * couvertes / lignes.Count, 1, MidpointRounding.AwayFromZero),
            lignes);
    }

    private static StatutCouvertureTest StatutDe(List<CasTest> cas, IReadOnlyDictionary<Guid, StatutExecutionTest> derniers)
    {
        if (cas.Count == 0)
        {
            return StatutCouvertureTest.NonCouverte;
        }

        var resultats = cas.Select(c => derniers.TryGetValue(c.Id, out var s) ? (StatutExecutionTest?)s : null).ToList();
        if (resultats.Any(r => r is StatutExecutionTest.Echec or StatutExecutionTest.Bloque))
        {
            return StatutCouvertureTest.EnEchec;
        }

        return resultats.All(r => r is StatutExecutionTest.Passe or StatutExecutionTest.NonApplicable) && resultats.Any(r => r is StatutExecutionTest.Passe)
            ? StatutCouvertureTest.Passee
            : StatutCouvertureTest.NonExecutee;
    }
}
