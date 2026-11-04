using System.IO.Compression;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>Archive ZIP de génération (P11-T06) : contenu exact, entrées normalisées, déterminisme octet par octet, bornes, zip-slip refusé.</summary>
public sealed class SortieZipTests
{
    private static readonly FichierGenere[] Fichiers =
    [
        new("src/App/B.g.cs", "// b\n", "t2"),
        new("README.md", "# App\n", "t1", GenereUneSeuleFois: true),
        new("src/App/A.g.cs", "// é\n", "t2"),
    ];

    private static List<(string Nom, string Contenu)> Lire(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return [.. archive.Entries.Select(e => (e.FullName, new StreamReader(e.Open()).ReadToEnd()))];
    }

    [Fact]
    public void Entrees_triees_normalisees_et_contenu_exact_y_compris_les_fichiers_une_seule_fois()
    {
        var entrees = Lire(ArchiveZip.Construire(Fichiers));
        entrees.Should().Equal(("README.md", "# App\n"), ("src/App/A.g.cs", "// é\n"), ("src/App/B.g.cs", "// b\n"));
        entrees.Select(e => e.Nom).Should().OnlyContain(n => !n.Contains('\\') && !n.StartsWith('/') && !n.Contains(".."));
    }

    [Fact]
    public async Task Meme_entree_meme_archive_octet_par_octet_meme_apres_un_delai()
    {
        var premiere = ArchiveZip.Construire(Fichiers);
        await Task.Delay(2100); // l'horodatage système ne doit jamais entrer dans l'archive
        ArchiveZip.Construire([.. Fichiers.Reverse()]).Should().Equal(premiere);
    }

    [Theory]
    [InlineData("../evil.cs")]
    [InlineData("/etc/passwd")]
    [InlineData("a/../../b.cs")]
    [InlineData("C:/x.cs")]
    [InlineData("a\\b.cs")]
    public void Chemin_dangereux_refuse(string chemin)
    {
        var act = () => ArchiveZip.Construire([new FichierGenere(chemin, "x", "t")]);
        act.Should().Throw<RegleMetierException>();
    }

    [Fact]
    public void Nombre_de_fichiers_borne()
    {
        var trop = Enumerable.Range(0, ArchiveZip.FichiersMax + 1).Select(i => new FichierGenere($"f{i}.txt", "x", "t")).ToList();
        var act = () => ArchiveZip.Construire(trop);
        act.Should().Throw<RegleMetierException>();
    }
}
