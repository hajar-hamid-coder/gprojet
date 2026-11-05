using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Services.Gitlab;

namespace Gprojet.Backend.Tests.Gitlab;

/// <summary>P12-T06 : les notes de version listent exactement les tickets fusionnés entre deux tags.</summary>
public sealed class GenerateurNotesVersionTests
{
    private static GitlabCommit C(string titre) => new("s", titre, "a", "u");

    private static GitlabMergeRequestResume Mr(string titre, string etat) => new(1, titre, etat, "u");

    [Fact]
    public void Numeros_des_commits_et_des_MR_fusionnees_sans_doublon_tries_casse_ignoree_MR_non_fusionnee_exclue()
    {
        var numeros = GenerateurNotesVersion.NumerosFusionnes(
            [C("Merge branch 'feature/prj-2026-0001-t12-x'"), C("PRJ-2026-0001-T3 fix et PRJ-2026-0001-T12 suite"), C("rien")],
            [Mr("PRJ-2026-0001-T3 : ok", "merged"), Mr("PRJ-2026-0001-T99 : en cours", "opened"), Mr("PRJ-2026-0001-T98", "closed")]);

        numeros.Should().Equal("PRJ-2026-0001-T12", "PRJ-2026-0001-T3");
    }

    [Fact]
    public void Texte_markdown_une_ligne_par_ticket_ou_mention_explicite_si_aucun()
    {
        GenerateurNotesVersion.Composer("v2", "v1", []).Should().Contain("Aucun ticket.");
        var md = GenerateurNotesVersion.Composer("v2", "v1", [("PRJ-2026-0001-T1", "Titre\nsur deux lignes")]);
        md.Should().Contain("## v2").And.Contain("- **PRJ-2026-0001-T1** : Titre sur deux lignes");
    }

    [Theory]
    [InlineData("v1.0", true)]
    [InlineData("release_2026-1", true)]
    [InlineData("../x", false)]
    [InlineData("a/b", false)]
    [InlineData("a..b", false)]
    [InlineData("-v1", false)]
    [InlineData("a b", false)]
    public void Nom_de_tag_strict(string nom, bool valide) => NomTag.EstValide(nom).Should().Be(valide);
}
