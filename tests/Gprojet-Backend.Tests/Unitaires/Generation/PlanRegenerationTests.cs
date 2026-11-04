using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Plan de régénération (P11-T05), sans entrée-sortie : chaque statut, déterminisme, chemins refusés ; diff unifié exact ; manifeste.
/// </summary>
public sealed class PlanRegenerationTests
{
    private static FichierGenere G(string chemin, string contenu, bool uneFois = false) => new(chemin, contenu, "t", uneFois);

    private static string H(string contenu) => G("x", contenu).Empreinte();

    [Fact]
    public void Chaque_statut_est_attribue_selon_disque_manifeste_et_generation()
    {
        FichierGenere[] fichiers =
        [
            G("a/Nouveau.g.cs", "n\n"),
            G("a/Inchange.g.cs", "i\n"),
            G("a/Modifie.g.cs", "m2\n"),
            G("a/Conflit.g.cs", "c2\n"),
            G("a/ConflitConverge.g.cs", "v\n"),
            G("a/Inconnu.g.cs", "k2\n"),
            G("a/Projet.csproj", "p2\n", uneFois: true),
            G("a/Program.cs", "neuf\n", uneFois: true),
        ];
        var manifeste = new Dictionary<string, string>
        {
            ["a/Inchange.g.cs"] = H("i\n"),
            ["a/Modifie.g.cs"] = H("m1\n"),
            ["a/Conflit.g.cs"] = H("c1\n"),
            ["a/ConflitConverge.g.cs"] = H("v0\n"),
            ["a/Disparu.g.cs"] = H("d\n"),
            ["a/DisparuAbsent.g.cs"] = H("z\n"),
        };
        var disque = new Dictionary<string, string>
        {
            ["a/Inchange.g.cs"] = H("i\n"),
            ["a/Modifie.g.cs"] = H("m1\n"),
            ["a/Conflit.g.cs"] = H("c1 retouché\n"),
            ["a/ConflitConverge.g.cs"] = H("v\n"),
            ["a/Inconnu.g.cs"] = H("k manuel\n"),
            ["a/Projet.csproj"] = H("p retouché\n"),
            ["a/Disparu.g.cs"] = H("d\n"),
            ["a/Etudiant.cs"] = H("partial manuel\n"),
        };

        var plan = PlanRegeneration.Calculer(fichiers, manifeste, disque);

        plan.Elements.Select(e => $"{e.Chemin}={e.Statut}").Should().Equal(
            "a/Conflit.g.cs=Conflit",
            "a/ConflitConverge.g.cs=Inchange",
            "a/Disparu.g.cs=SupprimeDuModele",
            "a/Etudiant.cs=Manuel",
            "a/Inchange.g.cs=Inchange",
            "a/Inconnu.g.cs=Conflit",
            "a/Modifie.g.cs=ModifieParGenerateur",
            "a/Nouveau.g.cs=Nouveau",
            "a/Program.cs=Nouveau",
            "a/Projet.csproj=IgnoreUneSeuleFois");
        plan.Elements.Single(e => e.Chemin == "a/Conflit.g.cs").Should().Match<ElementPlan>(e =>
            e.EmpreinteDisque == H("c1 retouché\n") && e.EmpreinteManifeste == H("c1\n") && e.Fichier!.Contenu == "c2\n");
        plan.Elements.Single(e => e.Chemin == "a/Disparu.g.cs").Fichier.Should().BeNull();
        plan.Compter(StatutRegeneration.Conflit).Should().Be(2);
    }

    [Fact]
    public void Plan_deterministe_quel_que_soit_l_ordre_des_entrees()
    {
        var fichiers = Enumerable.Range(0, 30).Select(i => G($"d{i % 7}/F{i}.g.cs", $"c{i}\n")).ToList();
        var manifeste = fichiers.Where((_, i) => i % 2 == 0).ToDictionary(f => f.Chemin, f => H("ancien " + f.Chemin));
        var disque = fichiers.Where((_, i) => i % 3 == 0).ToDictionary(f => f.Chemin, f => H("ancien " + f.Chemin));

        var a = PlanRegeneration.Calculer(fichiers, manifeste, disque);
        var b = PlanRegeneration.Calculer(Enumerable.Reverse(fichiers), manifeste.Reverse().ToDictionary(), disque.Reverse().ToDictionary());

        b.Elements.Should().Equal(a.Elements);
        a.Elements.Select(e => e.Chemin).Should().BeInAscendingOrder(StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("../evasion.g.cs")]
    [InlineData("src/../../evasion.g.cs")]
    [InlineData("/absolu.g.cs")]
    [InlineData("C:/absolu.g.cs")]
    [InlineData(".git/hooks/pre-commit")]
    [InlineData("src/.git/config")]
    [InlineData(".generation/manifeste.json")]
    public void Chemin_genere_hors_dossier_ou_reserve_rejette_tout_le_plan(string chemin)
    {
        var calcul = () => PlanRegeneration.Calculer([G("ok.g.cs", "x"), G(chemin, "x")], new Dictionary<string, string>(), new Dictionary<string, string>());
        calcul.Should().Throw<ArgumentException>().WithMessage($"*{chemin}*");
    }

    [Fact]
    public void Diff_unifie_exact_avec_contexte_et_blocs_separes()
    {
        var avant = string.Concat(Enumerable.Range(1, 20).Select(i => $"l{i}\n"));
        var apres = avant.Replace("l2\n", "l2 bis\n", StringComparison.Ordinal).Replace("l18\n", "", StringComparison.Ordinal) + "l21\n";

        DiffUnifie.Calculer("src/A.g.cs", avant, apres).Should().Be(
            """
            --- a/src/A.g.cs
            +++ b/src/A.g.cs
            @@ -1,5 +1,5 @@
             l1
            -l2
            +l2 bis
             l3
             l4
             l5
            @@ -15,6 +15,6 @@
             l15
             l16
             l17
            -l18
             l19
             l20
            +l21

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Diff_unifie_creation_suppression_et_troncature()
    {
        DiffUnifie.Calculer("N.g.cs", null, "a\nb\n").Should().Be("--- /dev/null\n+++ b/N.g.cs\n@@ -0,0 +1,2 @@\n+a\n+b\n");
        DiffUnifie.Calculer("S.g.cs", "a\n", null).Should().Be("--- a/S.g.cs\n+++ /dev/null\n@@ -1 +0,0 @@\n-a\n");

        var long_ = DiffUnifie.Calculer("L.g.cs", null, string.Concat(Enumerable.Range(0, 1000).Select(i => $"ligne {i}\n")), tailleMax: 200);
        long_.Length.Should().BeLessThanOrEqualTo(200 + DiffUnifie.MarqueTronque.Length);
        long_.Should().EndWith("\n" + DiffUnifie.MarqueTronque).And.StartWith("--- /dev/null\n+++ b/L.g.cs\n@@ -0,0 +1,1000 @@\n+ligne 0\n");
    }

    [Fact]
    public void Manifeste_trie_sans_date_relu_a_l_identique_et_refuse_s_il_est_altere()
    {
        var fichiers = new Dictionary<string, string> { ["b/Z.g.cs"] = H("z"), ["a/A.g.cs"] = H("a") };
        var json = ManifesteGeneration.Ecrire(fichiers);

        json.Should().Be($"{{\n  \"version\": 1,\n  \"fichiers\": {{\n    \"a/A.g.cs\": \"{H("a")}\",\n    \"b/Z.g.cs\": \"{H("z")}\"\n  }}\n}}\n");
        ManifesteGeneration.Lire(json).Should().BeEquivalentTo(fichiers);
        ManifesteGeneration.Lire(null).Should().BeEmpty();
        foreach (var altere in new[] { "{", "{\"version\":2,\"fichiers\":{}}", $"{{\"version\":1,\"fichiers\":{{\"../x\":\"{H("a")}\"}}}}",
                     "{\"version\":1,\"fichiers\":{\"a.g.cs\":\"pas-une-empreinte\"}}" })
        {
            ((Action)(() => ManifesteGeneration.Lire(altere))).Should().Throw<RegleMetierException>();
        }
    }
}
