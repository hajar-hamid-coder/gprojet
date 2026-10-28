using FluentAssertions;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Tests.Unitaires.Planification;

/// <summary>Détection de cycle sur le graphe des dépendances (P6-T05), sans base.</summary>
public sealed class GrapheDependancesTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid(), E = Guid.NewGuid();

    [Fact]
    public void Fermer_A_B_C_par_C_vers_A_renvoie_le_cycle()
    {
        GrapheDependances.CycleCree([(A, B), (B, C)], C, A).Should().Equal(C, A, B, C);
    }

    [Fact]
    public void Arc_inverse_direct_est_un_cycle()
    {
        GrapheDependances.CycleCree([(A, B)], B, A).Should().Equal(B, A, B);
    }

    [Fact]
    public void Auto_dependance_est_un_cycle()
    {
        GrapheDependances.CycleCree([], A, A).Should().Equal(A, A);
    }

    [Fact]
    public void Losange_et_raccourci_sans_retour_ne_font_pas_de_cycle()
    {
        (Guid, Guid)[] arcs = [(A, B), (A, C), (B, D), (C, D)];

        GrapheDependances.CycleCree(arcs, A, D).Should().BeNull();
        GrapheDependances.CycleCree(arcs, D, E).Should().BeNull();
        GrapheDependances.CycleCree([], A, B).Should().BeNull();
    }

    [Fact]
    public void Cycle_long_dans_un_graphe_avec_branches_mortes()
    {
        (Guid, Guid)[] arcs = [(A, B), (B, E), (B, C), (C, D)];

        GrapheDependances.CycleCree(arcs, D, A).Should().Equal(D, A, B, C, D);
    }

    [Fact]
    public void Graphe_profond_ne_deborde_pas_la_pile()
    {
        var noeuds = Enumerable.Range(0, 20_000).Select(_ => Guid.NewGuid()).ToArray();
        var arcs = noeuds.Zip(noeuds.Skip(1));

        GrapheDependances.CycleCree(arcs, noeuds[^1], noeuds[0]).Should().HaveCount(noeuds.Length + 1);
    }
}
