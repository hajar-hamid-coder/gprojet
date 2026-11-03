using System.Diagnostics;
using FluentAssertions;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Tests.Architecture;
using Gprojet.Backend.Tests.Unitaires.Generation;
using NetArchTest.Rules;
using Xunit.Abstractions;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Test de validation de P11-T02 : le backend généré pour le modèle d'exemple (3 entités, 1 N:N, 1 énumération) compile sans erreur ni
/// avertissement (<c>-warnaserror</c>, mêmes Directory.Build.props et versions de paquets que le dépôt) et respecte les règles de couches GP
/// (NetArchTest, <see cref="ReglesDeCouches"/>, lues sur la DLL produite sans la charger). Le projet de support (.csproj de bibliothèque) remplace
/// ceux de P11-T03 ; tout le code C# vient des templates. Aucune base : pas de PostgreSQL requis. Le dossier temporaire est supprimé.
/// </summary>
[Trait("Category", "Generation")]
public sealed class GenerationBackendCompileTests(ITestOutputHelper sortie)
{
    private const string Racine = "Ecole";

    private const string ProjetSupport = """
        <Project Sdk="Microsoft.NET.Sdk.Web">
          <!-- Support de test (le .csproj généré viendra de P11-T03) : bibliothèque, sans Program.cs. -->
          <PropertyGroup>
            <OutputType>Library</OutputType>
            <RootNamespace>Ecole.Backend</RootNamespace>
            <AssemblyName>Ecole.Backend</AssemblyName>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="FluentValidation" />
            <PackageReference Include="Riok.Mapperly" PrivateAssets="all" ExcludeAssets="runtime" />
            <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
            <PackageReference Include="Microsoft.EntityFrameworkCore.Relational" />
          </ItemGroup>
        </Project>
        """;

    [Fact]
    public async Task Backend_genere_compile_sans_avertissement_et_respecte_les_couches_GP()
    {
        var modele = ModeleExempleBackend.Construire(Racine);
        ControleCoherence.Controler(modele).Where(d => d.Gravite == GraviteDefaut.Erreur).Should().BeEmpty();
        var resultat = MoteurGeneration.Generer(modele, MoteurGenerationTests.Types, null, TemplatesBackendTests.Backend);
        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => f.Chemin).Should().Contain(
            "src/Ecole-Backend/Web/Controllers/Scolarite/EtudiantsController.g.cs", "src/Ecole-Backend/Web/Controllers/Scolarite/CoursController.g.cs",
            "src/Ecole-Backend/Web/Controllers/Personnel/EnseignantsController.g.cs");

        var dossier = Directory.CreateTempSubdirectory("gp-generation-").FullName;
        try
        {
            foreach (var f in resultat.Fichiers)
            {
                var chemin = Path.Combine(dossier, f.Chemin);
                Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
                await File.WriteAllBytesAsync(chemin, f.EnOctets());
            }

            var depot = RacineDepot();
            foreach (var commun in new[] { "Directory.Build.props", "Directory.Packages.props", "global.json" })
            {
                File.Copy(Path.Combine(depot, commun), Path.Combine(dossier, commun));
            }

            var projet = Path.Combine(dossier, $"src/{Racine}-Backend/{Racine}-Backend.csproj");
            await File.WriteAllTextAsync(projet, ProjetSupport);

            var (code, journal) = await DotnetAsync(dossier, "build", projet, "-warnaserror", "-nologo", "-v", "q", "-nodeReuse:false",
                "-p:UseSharedCompilation=false", "-c", "Release");
            sortie.WriteLine(journal);
            code.Should().Be(0, "le backend généré doit compiler sans erreur ni avertissement :\n{0}", journal);

            var dll = Directory.GetFiles(Path.Combine(dossier, $"src/{Racine}-Backend/bin"), $"{Racine}.Backend.dll", SearchOption.AllDirectories).Single();
            var echecs = ReglesDeCouches.Toutes
                .Select(r => (Regle: r.Key, Resultat: r.Value(() => Types.FromFile(dll), $"{Racine}.Backend")))
                .Where(r => !r.Resultat.IsSuccessful)
                .Select(r => $"{r.Regle} : {string.Join(", ", r.Resultat.FailingTypeNames ?? [])}")
                .ToList();
            echecs.Should().BeEmpty();
        }
        finally
        {
            Supprimer(dossier);
        }
    }

    internal static string RacineDepot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "Gprojet.slnx")))
            {
                return d.FullName;
            }
        }

        throw new InvalidOperationException("Racine du dépôt (Gprojet.slnx) introuvable.");
    }

    internal static async Task<(int Code, string Journal)> DotnetAsync(string dossier, params string[] arguments)
    {
        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = dossier,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in arguments)
        {
            info.ArgumentList.Add(a);
        }

        // Les variables MSBuild de « dotnet test » dérouteraient la compilation imbriquée.
        foreach (var cle in info.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)
                                                             || k.StartsWith("VSTEST", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(cle);
        }

        using var processus = Process.Start(info)!;
        var lecture = processus.StandardOutput.ReadToEndAsync();
        var erreurs = processus.StandardError.ReadToEndAsync();
        using var delai = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        await processus.WaitForExitAsync(delai.Token);
        return (processus.ExitCode, await lecture + await erreurs);
    }

    /// <summary>Suppression du dossier temporaire ; les poignées Cecil de NetArchTest sont libérées par le ramasse-miettes.</summary>
    internal static void Supprimer(string dossier)
    {
        for (var essai = 0; Directory.Exists(dossier); essai++)
        {
            try
            {
                Directory.Delete(dossier, recursive: true);
            }
            catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && essai < 10)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Thread.Sleep(200);
            }
        }
    }
}
