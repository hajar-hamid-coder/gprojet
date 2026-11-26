using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Services.Wiki;

namespace Gprojet.Backend.Tests.Unitaires.Wiki;

public class WikiTests
{
    [Fact]
    public void Diff_marque_les_lignes_supprimees_et_ajoutees()
    {
        var diff = DiffLignes.Comparer("a\nb\nc", "a\nB\nc\nd");

        diff.Select(l => (l.Type, l.Texte)).Should().Equal(
            (SortLigne.Identique, "a"), (SortLigne.Supprimee, "b"), (SortLigne.Ajoutee, "B"), (SortLigne.Identique, "c"), (SortLigne.Ajoutee, "d"));
        DiffLignes.Comparer("x", "x").Should().OnlyContain(l => l.Type == SortLigne.Identique);
    }

    [Fact]
    public void Diff_refuse_deux_textes_demesures()
    {
        var long1 = string.Join('\n', Enumerable.Repeat("a", 3000));
        var act = () => DiffLignes.Comparer(long1, long1);
        act.Should().Throw<RegleMetierException>();
    }

    [Fact]
    public void Liens_ticket_distincts_et_syntaxe_stricte()
    {
        LiensWiki.NumerosTickets("[[ticket:PRJ-1-T3]] x [[ticket:PRJ-1-T3]] [[ticket:A B]] [[tache:T1]] [[ticket:X-9]]")
            .Should().Equal("PRJ-1-T3", "X-9");
    }
}
