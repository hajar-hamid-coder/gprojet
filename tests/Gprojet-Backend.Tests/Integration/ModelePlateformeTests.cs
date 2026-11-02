using System.Text;
using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Infrastructure.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Tests.Unitaires.Entites;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Dogfooding (P10-T06) : la plateforme se décrit elle-même. Chaîne rejouée de bout en bout sur pg-test, bases jetables gp_mpd_* supprimées à la fin :
/// database/01-schema.sql → catalogue → rétro-ingénierie → ajustements déclaratifs (<see cref="AjustementsModelePlateforme"/>) → modèle exporté
/// (= database/modele-plateforme.json octet par octet) → cohérence sans ERREUR → MLD → MPD (= database/modele-plateforme.sql) → comparaison des
/// catalogues (<see cref="ComparateurSchema"/>, mêmes requêtes que scripts/comparer-schema.py) = liste exacte des écarts irréductibles
/// (database/modele-plateforme.ecarts.txt, justifiés dans docs/modules/modelisation.md).
/// Régénérer les trois fichiers après une évolution voulue : variable GP_REGENERER_MODELE_PLATEFORME=1, puis relire le diff.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ModelePlateformeTests(PgTestFixture pg)
{
    private static readonly bool Regenerer = Environment.GetEnvironmentVariable("GP_REGENERER_MODELE_PLATEFORME") == "1";

    [Fact]
    public async Task La_plateforme_regeneree_depuis_son_modele_ne_differe_du_schema_de_reference_que_par_les_ecarts_irreductibles()
    {
        var reference = await File.ReadAllTextAsync(SchemaSql.Chemin());
        var types = await TypesPhysiquesAsync();
        await SurDeuxBasesViergesAsync(async (gauche, droite) =>
        {
            await new NpgsqlCommand(reference, gauche).ExecuteNonQueryAsync();
            var modele = RetroIngenierieMcd.Transformer(await LecteurCataloguePostgres.LireAsync(gauche), "GestionProjet", "Gprojet.Backend");
            AjustementsModelePlateforme.Appliquer(modele);

            var json = JsonSerializer.Serialize(EchangeModeleMapper.VersEchange(modele), FormatEchangeModele.Options) + "\n";
            ControleCoherence.Controler(modele).Where(d => d.Gravite == GraviteDefaut.Erreur).Should().BeEmpty();
            var mld = TransformationMcdMld.Calculer(modele, types);
            mld.Should().HaveCount(64);
            var sql = GenerateurMpdPostgres.Generer(mld);
            sql.Should().Be(GenerateurMpdPostgres.Generer(TransformationMcdMld.Calculer(modele, types)), "la génération est déterministe");

            await new NpgsqlCommand(sql, droite).ExecuteNonQueryAsync();
            var ecarts = await ComparateurSchema.ComparerAsync(gauche, droite, "01-schema.sql", "modele-plateforme.sql");

            Fichier("modele-plateforme.json", json);
            Fichier("modele-plateforme.sql", sql);
            Fichier("modele-plateforme.ecarts.txt", string.Concat(ecarts.Select(e => e + "\n")));
            // Répartition justifiée dans docs/modules/modelisation.md (§ Écarts irréductibles) : la changer, c'est revoir le document.
            ecarts.GroupBy(e => e[1..e.IndexOf(']', StringComparison.Ordinal)]).ToDictionary(g => g.Key, g => g.Count()).Should().BeEquivalentTo(
                new Dictionary<string, int> { ["extension"] = 1, ["relation"] = 1, ["colonne"] = 85, ["contrainte"] = 398, ["index"] = 143, ["trigger"] = 1, ["fonction"] = 1 });
            ecarts.Should().HaveCount(630);
        });
    }

    /// <summary>Contenu attendu du fichier du dépôt (database/), octet par octet ; réécrit en mode régénération.</summary>
    private static void Fichier(string nom, string contenu)
    {
        var chemin = Path.Combine(Path.GetDirectoryName(SchemaSql.Chemin())!, nom);
        if (Regenerer)
        {
            File.WriteAllBytes(chemin, Encoding.UTF8.GetBytes(contenu));
            return;
        }

        File.Exists(chemin).Should().BeTrue($"{nom} est versionné (régénérer avec GP_REGENERER_MODELE_PLATEFORME=1)");
        Encoding.UTF8.GetString(File.ReadAllBytes(chemin)).Should().Be(contenu, $"{nom} doit être celui que la chaîne régénère");
    }

    private async Task<IReadOnlyDictionary<TypeLogique, string>> TypesPhysiquesAsync()
    {
        var types = new Dictionary<TypeLogique, string>();
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await using var lecteur = await new NpgsqlCommand(
            "SELECT type_logique, type_physique FROM modelisation.correspondance_type WHERE cible = 'POSTGRESQL'", c).ExecuteReaderAsync();
        while (await lecteur.ReadAsync())
        {
            types[ValeurEnumSql.DepuisSql<TypeLogique>(lecteur.GetString(0))] = lecteur.GetString(1);
        }

        return types;
    }

    /// <summary>Deux bases vierges dédiées de l'instance de test, supprimées ensuite.</summary>
    private async Task SurDeuxBasesViergesAsync(Func<NpgsqlConnection, NpgsqlConnection, Task> action)
    {
        var noms = new[] { "gp_mpd_" + Guid.NewGuid().ToString("N")[..12], "gp_mpd_" + Guid.NewGuid().ToString("N")[..12] };
        var admin = new NpgsqlConnectionStringBuilder(pg.Chaine) { Database = "postgres", Pooling = false };
        try
        {
            await using (var c = new NpgsqlConnection(admin.ConnectionString))
            {
                await c.OpenAsync();
                foreach (var nom in noms)
                {
                    await new NpgsqlCommand($"CREATE DATABASE {nom}", c).ExecuteNonQueryAsync();
                }
            }

            await using var gauche = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = noms[0] }.ConnectionString);
            await using var droite = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = noms[1] }.ConnectionString);
            await gauche.OpenAsync();
            await droite.OpenAsync();
            await action(gauche, droite);
        }
        finally
        {
            await using var c = new NpgsqlConnection(admin.ConnectionString);
            await c.OpenAsync();
            foreach (var nom in noms)
            {
                await new NpgsqlCommand($"DROP DATABASE IF EXISTS {nom} WITH (FORCE)", c).ExecuteNonQueryAsync();
            }
        }
    }
}
