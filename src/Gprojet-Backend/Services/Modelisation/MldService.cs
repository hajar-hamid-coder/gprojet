using System.Globalization;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class MldService(IModeleRepository modeles, ISuiviProjetService suivi) : IMldService
{
    public const string ElementTable = "TABLE";
    public const string ElementColonne = "COLONNE";

    public async Task<ResultatGenerationMld> GenererAsync(ContexteEcriture c, ModeleDomaine complet, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(complet);
        await suivi.ExigerEcritureAsync(c, ct);
        var bloquants = ControleCoherence.Controler(complet).Where(d => d.Gravite == GraviteDefaut.Erreur).ToList();
        if (bloquants.Count > 0)
        {
            return new ResultatGenerationMld(bloquants, []);
        }

        var calcule = TransformationMcdMld.Calculer(complet, await modeles.TypesPhysiquesAsync(ct));
        var synchro = new Synchronisation(modeles, complet.Id,
            await modeles.ChargerMldAsync(complet.Id, suivi: true, ct), await modeles.ChargerClesEtrangeresAsync(complet.Id, suivi: true, ct));
        return new ResultatGenerationMld([], synchro.Appliquer(calcule));
    }

    /// <summary>Appariement du MLD calculé avec le MLD persisté (suivi) et écriture des écarts.</summary>
    private sealed class Synchronisation(IModeleRepository modeles, Guid modeleId, IReadOnlyList<TableBd> tables, IReadOnlyList<CleEtrangere> cles)
    {
        private readonly List<ConflitSurcharge> _conflits = [];
        private readonly Dictionary<Guid, (TableBd Table, Dictionary<string, Colonne> Colonnes)> _parEntite = [];

        public List<ConflitSurcharge> Appliquer(IReadOnlyList<TableCalculee> calcule)
        {
            var restantes = tables.ToList();
            var paires = new List<(TableCalculee Calculee, TableBd Table, Dictionary<string, Colonne> Colonnes)>();
            foreach (var t in Apparier(calcule, restantes, x => (x.EntiteSourceId, x.AssociationSourceId), t => (t.EntiteSourceId, t.AssociationSourceId),
                         x => (x.Schema, x.Nom), t => (t.SchemaBd, t.Nom)))
            {
                var table = t.Persiste ?? Ajouter(new TableBd { ModeleId = modeleId });
                table.EntiteSourceId = t.Calcule.EntiteSourceId;
                table.AssociationSourceId = t.Calcule.AssociationSourceId;
                table.EstTableAssociation = t.Calcule.EstTableAssociation;
                Champ(table.EstSurchargee, ElementTable, table.Id, table.Nom, "nom", table.Nom, t.Calcule.Nom, v => table.Nom = v);
                Champ(table.EstSurchargee, ElementTable, table.Id, table.Nom, "schema_bd", table.SchemaBd, t.Calcule.Schema, v => table.SchemaBd = v);
                var colonnes = SynchroniserColonnes(t.Calcule, table);
                paires.Add((t.Calcule, table, colonnes));
                if (t.Calcule.EntiteSourceId is { } e)
                {
                    _parEntite[e] = (table, colonnes);
                }
            }

            // Tables sans source : supprimées, sauf si une surcharge manuelle y vit (table ou colonne) : conservées et signalées.
            var conservees = new HashSet<Guid>();
            foreach (var table in restantes)
            {
                if (table.EstSurchargee || table.Colonnes.Any(x => x.EstSurchargee))
                {
                    conservees.Add(table.Id);
                    Conflit(ElementTable, table.Id, table.Nom, "source", $"{table.SchemaBd}.{table.Nom}", null);
                    continue;
                }

                foreach (var colonne in table.Colonnes)
                {
                    modeles.Supprimer(colonne);
                }

                modeles.Supprimer(table);
            }

            var gardees = new HashSet<Guid>();
            foreach (var (calculee, table, colonnes) in paires)
            {
                foreach (var k in calculee.ClesEtrangeres)
                {
                    var cible = _parEntite[k.EntiteReferenceeId];
                    var cle = cles.FirstOrDefault(x => x.TableId == table.Id && x.PatteSourceId == k.PatteSourceId && !gardees.Contains(x.Id))
                              ?? Ajouter(new CleEtrangere { TableId = table.Id, PatteSourceId = k.PatteSourceId });
                    gardees.Add(cle.Id);
                    Affecter(cle.Nom, k.Nom, v => cle.Nom = v);
                    Affecter(cle.ColonneId, colonnes[k.Colonne].Id, v => cle.ColonneId = v);
                    Affecter(cle.TableReferenceeId, cible.Table.Id, v => cle.TableReferenceeId = v);
                    Affecter(cle.ColonneReferenceeId, cible.Colonnes[k.ColonneReference].Id, v => cle.ColonneReferenceeId = v);
                    Affecter(cle.OnDelete, k.OnDelete, v => cle.OnDelete = v);
                }
            }

            foreach (var cle in cles.Where(x => !gardees.Contains(x.Id) && !conservees.Contains(x.TableId)))
            {
                modeles.Supprimer(cle);
            }

            return _conflits;
        }

        /// <summary>Colonnes appariées par source (attribut, patte de la FK, sinon nom) puis par nom ; rend nom calculé → colonne persistée.</summary>
        private Dictionary<string, Colonne> SynchroniserColonnes(TableCalculee calculee, TableBd table)
        {
            var restantes = table.Colonnes.ToList();
            var resultat = new Dictionary<string, Colonne>(StringComparer.Ordinal);
            foreach (var c in Apparier(calculee.Colonnes, restantes, Cle, Cle, x => x.Nom, x => x.Nom))
            {
                var col = c.Persiste ?? Ajouter(new Colonne { TableId = table.Id, Table = table });
                var k = c.Calcule;
                var s = col.EstSurchargee;
                col.AttributSourceId = k.AttributSourceId;
                Champ(s, ElementColonne, col.Id, col.Nom, "nom", col.Nom, k.Nom, v => col.Nom = v);
                Champ(s, ElementColonne, col.Id, col.Nom, "type_physique", col.TypePhysique, k.TypePhysique, v => col.TypePhysique = v);
                Champ(s, ElementColonne, col.Id, col.Nom, "est_nullable", col.EstNullable, k.EstNullable, v => col.EstNullable = v);
                Champ(s, ElementColonne, col.Id, col.Nom, "est_cle_primaire", col.EstClePrimaire, k.EstClePrimaire, v => col.EstClePrimaire = v);
                Champ(s, ElementColonne, col.Id, col.Nom, "valeur_defaut", col.ValeurDefaut, k.ValeurDefaut, v => col.ValeurDefaut = v);
                Champ(s, ElementColonne, col.Id, col.Nom, "ordre", col.Ordre, k.Ordre, v => col.Ordre = v);
                resultat[k.Nom] = col;
            }

            foreach (var col in restantes)
            {
                if (col.EstSurchargee)
                {
                    Conflit(ElementColonne, col.Id, col.Nom, "source", col.Nom, null);
                    continue;
                }

                modeles.Supprimer(col);
            }

            return resultat;
        }

        private static string Cle(ColonneCalculee c) => c.AttributSourceId is { } a ? $"A:{a}" : c.PatteSourceId is { } p ? $"P:{p}" : $"N:{c.Nom}";

        private string Cle(Colonne c) => c.AttributSourceId is { } a ? $"A:{a}"
            : cles.FirstOrDefault(x => x.ColonneId == c.Id)?.PatteSourceId is { } p ? $"P:{p}" : $"N:{c.Nom}";

        /// <summary>Chaque élément calculé avec son élément persisté : même clé de source, sinon même nom parmi les restants ; les appariés sortent de <paramref name="restants"/>.</summary>
        private static List<(TCalcule Calcule, TPersiste? Persiste)> Apparier<TCalcule, TPersiste, TCle, TNom>(
            IEnumerable<TCalcule> calcules, List<TPersiste> restants, Func<TCalcule, TCle> cleCalculee, Func<TPersiste, TCle> clePersistee,
            Func<TCalcule, TNom> nomCalcule, Func<TPersiste, TNom> nomPersiste)
            where TPersiste : class
        {
            var paires = calcules.Select(c => (Calcule: c, Persiste: Retirer(restants, p => Equals(clePersistee(p), cleCalculee(c))))).ToList();
            for (var i = 0; i < paires.Count; i++)
            {
                paires[i] = (paires[i].Calcule, paires[i].Persiste ?? Retirer(restants, p => Equals(nomPersiste(p), nomCalcule(paires[i].Calcule))));
            }

            return paires;
        }

        private static T? Retirer<T>(List<T> liste, Predicate<T> critere) where T : class
        {
            var i = liste.FindIndex(critere);
            if (i < 0)
            {
                return null;
            }

            var element = liste[i];
            liste.RemoveAt(i);
            return element;
        }

        private T Ajouter<T>(T element) where T : Entities.EntiteAuditable
        {
            modeles.Ajouter(element);
            return element;
        }

        /// <summary>Applique la valeur recalculée, sauf sur un élément surchargé : la valeur est conservée et l'écart signalé.</summary>
        private void Champ<T>(bool surchargee, string element, Guid id, string? nom, string champ, T actuelle, T recalculee, Action<T> affecter)
        {
            if (EqualityComparer<T>.Default.Equals(actuelle, recalculee))
            {
                return;
            }

            if (surchargee)
            {
                Conflit(element, id, nom ?? "", champ, Texte(actuelle), Texte(recalculee));
                return;
            }

            affecter(recalculee);
        }

        private static void Affecter<T>(T actuelle, T recalculee, Action<T> affecter)
        {
            if (!EqualityComparer<T>.Default.Equals(actuelle, recalculee))
            {
                affecter(recalculee);
            }
        }

        private void Conflit(string element, Guid id, string nom, string champ, string? surchargee, string? recalculee) =>
            _conflits.Add(new ConflitSurcharge(element, id, nom, champ, surchargee, recalculee));

        private static string? Texte<T>(T valeur) => valeur switch
        {
            null => null,
            bool b => b ? "true" : "false",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => valeur.ToString(),
        };
    }
}
