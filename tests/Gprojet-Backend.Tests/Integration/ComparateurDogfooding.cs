using System.Reflection;
using System.Runtime.Loader;
using Gprojet.Backend.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Comparaison reproductible (P11-T07) du squelette généré depuis le modèle de la plateforme avec le code réel de GestionProjet. Lecture seule des
/// deux côtés : arborescences (projets, couches, modules), modèles EF de conception (sans base : <see cref="GpDbContext"/> d'un côté, DbContext
/// généré chargé dans un contexte de chargement isolé et déchargeable de l'autre), types des contrats (DTO). Les entités se correspondent par table
/// (schéma.table), les colonnes par nom, les clés étrangères par colonne, les index et CHECK par nom, les DTO par nom de type.
/// Chaque écart est une ligne <c>[CODE] élément : détail</c> ; liste triée en ordinal (sortie déterministe).
/// </summary>
internal static class ComparateurDogfooding
{
    /// <summary>Dossiers ignorés : sorties de compilation, ressources statiques, résultats de test.</summary>
    private static readonly HashSet<string> Ignores = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "wwwroot", "Properties", "TestResults" };

    private static readonly string[] RacinesProjets = ["src", "tests"];

    public static List<string> Comparer(string depot, string genere, string dllGeneree)
    {
        var ecarts = new List<string>();
        Structure(depot, genere, ecarts);
        var contexte = new ContexteIsole(Path.GetDirectoryName(dllGeneree)!);
        try
        {
            var assembly = contexte.LoadFromStream(new MemoryStream(File.ReadAllBytes(dllGeneree)));
            var typeContexte = assembly.GetTypes().Single(t => t.IsSubclassOf(typeof(DbContext)));
            var reel = ModeleEf(typeof(GpDbContext));
            var gen = ModeleEf(typeContexte);
            var correspondances = Entites(reel, gen, ecarts);
            Contrats(typeof(GpDbContext).Assembly, assembly, correspondances, ecarts);
        }
        finally
        {
            contexte.Unload();
        }

        ecarts.Sort(StringComparer.Ordinal);
        return ecarts;
    }

    private static void Structure(string depot, string genere, List<string> ecarts)
    {
        static IEnumerable<string> Projets(string racine) =>
            RacinesProjets.Select(d => Path.Combine(racine, d)).Where(Directory.Exists)
                .SelectMany(d => Directory.GetFiles(d, "*.csproj", SearchOption.AllDirectories))
                .Select(f => Path.GetRelativePath(racine, Path.GetDirectoryName(f)!).Replace('\\', '/'));

        static IEnumerable<string> Dossiers(string dossier) =>
            Directory.Exists(dossier) ? Directory.GetDirectories(dossier).Select(Path.GetFileName).OfType<string>().Where(n => !Ignores.Contains(n)) : [];

        Diff("STRUCT-PROJET", "solution", Projets(depot), Projets(genere), ecarts);
        foreach (var projet in Projets(depot).Intersect(Projets(genere)).Where(p => p.StartsWith("src/", StringComparison.Ordinal)))
        {
            var couchesReel = Dossiers(Path.Combine(depot, projet)).ToList();
            var couchesGen = Dossiers(Path.Combine(genere, projet)).ToList();
            Diff("STRUCT-COUCHE", projet, couchesReel, couchesGen, ecarts);
            foreach (var couche in couchesReel.Intersect(couchesGen))
            {
                Diff("STRUCT-MODULE", $"{projet}/{couche}", Dossiers(Path.Combine(depot, projet, couche)), Dossiers(Path.Combine(genere, projet, couche)), ecarts);
            }
        }
    }

    /// <summary>Éléments présents d'un seul côté : « absent du généré » (code réel seulement) ou « absent du réel » (généré seulement).</summary>
    private static void Diff(string code, string element, IEnumerable<string> reel, IEnumerable<string> gen, List<string> ecarts)
    {
        var r = reel.ToHashSet(StringComparer.Ordinal);
        var g = gen.ToHashSet(StringComparer.Ordinal);
        ecarts.AddRange(r.Except(g).Select(x => $"[{code}] {element} : {x} absent du généré"));
        ecarts.AddRange(g.Except(r).Select(x => $"[{code}] {element} : {x} absent du réel"));
    }

    private static IModel ModeleEf(Type typeContexte)
    {
        var options = (DbContextOptionsBuilder)Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(typeContexte))!;
        options.UseNpgsql("Host=localhost;Database=factice");
        var optionsType = typeof(DbContextOptions<>).MakeGenericType(typeContexte);
        using var contexte = (DbContext)typeContexte.GetConstructors().Single(c => c.GetParameters() is [var p] && p.ParameterType == optionsType)
            .Invoke([options.Options]);
        return contexte.GetService<IDesignTimeModel>().Model;
    }

    private static string Table(IEntityType e) => $"{e.GetSchema()}.{e.GetTableName()}";

    /// <summary>Entités par table (les types sans table propre, sous-types TPH, sont comparés avec la table de leur racine) ; renvoie les classes appariées.</summary>
    private static List<(Type Reel, Type Gen)> Entites(IModel reel, IModel gen, List<string> ecarts)
    {
        static Dictionary<string, IEntityType> ParTable(IModel m) =>
            m.GetEntityTypes().Where(e => e.GetTableName() is not null && e.BaseType is null).ToDictionary(Table, StringComparer.Ordinal);

        var r = ParTable(reel);
        var g = ParTable(gen);
        Diff("ENT-TABLE", "modèle EF", r.Keys, g.Keys, ecarts);
        var paires = new List<(Type, Type)>();
        foreach (var table in r.Keys.Intersect(g.Keys).Order(StringComparer.Ordinal))
        {
            var (er, eg) = (r[table], g[table]);
            if (er.HasSharedClrType != eg.HasSharedClrType)
            {
                ecarts.Add($"[ENT-CLASSE] {table} : {Classe(er)} (réel) / {Classe(eg)} (généré)");
                continue;
            }

            if (!er.HasSharedClrType)
            {
                if (er.ClrType.Name != eg.ClrType.Name)
                {
                    ecarts.Add($"[ENT-CLASSE] {table} : {er.ClrType.Name} (réel) / {eg.ClrType.Name} (généré)");
                }

                paires.Add((er.ClrType, eg.ClrType));
            }

            Diff("ENT-SOUS-TYPE", table, er.GetDerivedTypes().Select(Classe), eg.GetDerivedTypes().Select(Classe), ecarts);
            Colonnes(table, er, eg, ecarts);
            Navigations(table, er, eg, ecarts);
            Configuration(table, er, eg, ecarts);
        }

        return paires;
    }

    private static string Classe(IEntityType e) => e.HasSharedClrType ? "(table d'association sans classe)" : e.ClrType.Name;

    private static Dictionary<string, IProperty> ProprietesParColonne(IEntityType e) =>
        e.GetDerivedTypesInclusive().SelectMany(t => t.GetDeclaredProperties()).GroupBy(p => p.GetColumnName()).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);

    private static void Colonnes(string table, IEntityType er, IEntityType eg, List<string> ecarts)
    {
        var r = ProprietesParColonne(er);
        var g = ProprietesParColonne(eg);
        Diff("ENT-COLONNE", table, r.Keys, g.Keys, ecarts);
        foreach (var colonne in r.Keys.Intersect(g.Keys).Order(StringComparer.Ordinal))
        {
            var (pr, pg) = (r[colonne], g[colonne]);
            if (pr.Name != pg.Name)
            {
                ecarts.Add($"[ENT-PROPRIETE-NOM] {table}.{colonne} : {pr.Name} (réel) / {pg.Name} (généré)");
            }

            if (NomType(pr.ClrType) != NomType(pg.ClrType))
            {
                ecarts.Add($"[ENT-PROPRIETE-TYPE] {table}.{colonne} : {NomType(pr.ClrType)} (réel) / {NomType(pg.ClrType)} (généré)");
            }
            else if (pr.IsNullable != pg.IsNullable)
            {
                ecarts.Add($"[ENT-NULLABILITE] {table}.{colonne} : {(pr.IsNullable ? "nullable" : "obligatoire")} (réel) / {(pg.IsNullable ? "nullable" : "obligatoire")} (généré)");
            }
        }
    }

    private static string NomType(Type t) => Nullable.GetUnderlyingType(t) is { } s ? NomType(s) + "?"
        : t.IsGenericType ? $"{t.Name[..t.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(",", t.GetGenericArguments().Select(NomType))}>"
        : t.Name;

    private static void Navigations(string table, IEntityType er, IEntityType eg, List<string> ecarts)
    {
        static IEnumerable<string> Noms(IEntityType e) => e.GetDerivedTypesInclusive()
            .SelectMany(t => t.GetDeclaredNavigations().Select(n => n.Name).Concat(t.GetDeclaredSkipNavigations().Select(n => n.Name)));
        Diff("ENT-NAVIGATION", table, Noms(er), Noms(eg), ecarts);
    }

    private static void Configuration(string table, IEntityType er, IEntityType eg, List<string> ecarts)
    {
        static Dictionary<string, IForeignKey> Fk(IEntityType e) => e.GetDerivedTypesInclusive().SelectMany(t => t.GetDeclaredForeignKeys())
            .GroupBy(k => string.Join(",", k.Properties.Select(p => p.GetColumnName()))).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        var (fr, fg) = (Fk(er), Fk(eg));
        Diff("EF-FK", table, fr.Keys, fg.Keys, ecarts);
        foreach (var colonne in fr.Keys.Intersect(fg.Keys).Order(StringComparer.Ordinal))
        {
            var (kr, kg) = (fr[colonne], fg[colonne]);
            if (Table(kr.PrincipalEntityType.GetRootType()) != Table(kg.PrincipalEntityType.GetRootType()))
            {
                ecarts.Add($"[EF-FK-CIBLE] {table}.{colonne} : {Table(kr.PrincipalEntityType.GetRootType())} (réel) / {Table(kg.PrincipalEntityType.GetRootType())} (généré)");
            }

            if (kr.GetConstraintName() != kg.GetConstraintName())
            {
                ecarts.Add($"[EF-FK-NOM] {table}.{colonne} : {kr.GetConstraintName()} (réel) / {kg.GetConstraintName()} (généré)");
            }

            if (kr.DeleteBehavior != kg.DeleteBehavior)
            {
                ecarts.Add($"[EF-FK-ON-DELETE] {table}.{colonne} : {kr.DeleteBehavior} (réel) / {kg.DeleteBehavior} (généré)");
            }
        }

        static Dictionary<string, IIndex> Index(IEntityType e) => e.GetDerivedTypesInclusive().SelectMany(t => t.GetDeclaredIndexes())
            .GroupBy(i => i.GetDatabaseName()!).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        var (ir, ig) = (Index(er), Index(eg));
        Diff("EF-INDEX", table, ir.Keys, ig.Keys, ecarts);
        foreach (var nom in ir.Keys.Intersect(ig.Keys).Order(StringComparer.Ordinal))
        {
            static string Definition(IIndex i) =>
                $"({string.Join(",", i.Properties.Select(p => p.GetColumnName()))}){(i.IsUnique ? " unique" : "")}{(i.GetFilter() is { } f ? " filtre" : "")}";
            if (Definition(ir[nom]) != Definition(ig[nom]))
            {
                ecarts.Add($"[EF-INDEX-DEFINITION] {table}.{nom} : {Definition(ir[nom])} (réel) / {Definition(ig[nom])} (généré)");
            }
        }

        static IEnumerable<string> Checks(IEntityType e) => e.GetDerivedTypesInclusive().SelectMany(t => t.GetDeclaredCheckConstraints()).Select(c => c.ModelName);
        Diff("EF-CHECK", table, Checks(er), Checks(eg), ecarts);
    }

    /// <summary>Les quatre DTO générés par entité (lecture, création, modification, liste), cherchés par nom dans les contrats réels ; propriétés comparées si présents.</summary>
    private static void Contrats(Assembly reel, Assembly gen, List<(Type Reel, Type Gen)> entites, List<string> ecarts)
    {
        static Dictionary<string, Type> Dto(Assembly a) => a.GetTypes()
            .Where(t => t.Namespace?.Contains(".Contracts", StringComparison.Ordinal) == true && t.Name.EndsWith("Dto", StringComparison.Ordinal))
            .GroupBy(t => t.Name).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        var (dr, dg) = (Dto(reel), Dto(gen));
        foreach (var (_, classeGen) in entites.OrderBy(x => x.Gen.Name, StringComparer.Ordinal))
        {
            foreach (var nom in new[] { $"{classeGen.Name}Dto", $"Creer{classeGen.Name}Dto", $"Modifier{classeGen.Name}Dto", $"{classeGen.Name}ListeDto" }.Where(dg.ContainsKey))
            {
                if (!dr.TryGetValue(nom, out var typeReel))
                {
                    ecarts.Add($"[DTO-ABSENT] {nom} : absent du réel");
                    continue;
                }

                static IEnumerable<string> Proprietes(Type t) =>
                    t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != "EqualityContract").Select(p => $"{p.Name}:{NomType(p.PropertyType)}");
                Diff("DTO-PROPRIETE", nom, Proprietes(typeReel), Proprietes(dg[nom]), ecarts);
            }
        }
    }

    /// <summary>Chargement isolé et déchargeable de la DLL générée : les assemblies déjà fournies à l'hôte (EF Core, Npgsql…) sont partagées.</summary>
    private sealed class ContexteIsole(string dossier) : AssemblyLoadContext(isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (File.Exists(Path.Combine(AppContext.BaseDirectory, assemblyName.Name + ".dll")))
            {
                return null;
            }

            var chemin = Path.Combine(dossier, assemblyName.Name + ".dll");
            return File.Exists(chemin) ? LoadFromStream(new MemoryStream(File.ReadAllBytes(chemin))) : null;
        }
    }
}
