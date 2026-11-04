using System.Diagnostics;
using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Infrastructure.Generation;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Tests.Unitaires.Generation;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Test de validation de P11-T05 sur un dossier temporaire réel (aucune base) : génération initiale du modèle d'exemple, ajout d'un attribut
/// (seuls les fichiers qui dépendent de l'entité changent, liste exacte), fichier généré retouché à la main (CONFLIT non écrasé sans confirmation
/// de ce fichier), fichiers manuels jamais touchés, fichier sorti du modèle proposé à la suppression, traversée et lien symbolique refusés.
/// </summary>
[Trait("Category", "Generation")]
public sealed class RegenerationIncrementaleTests : IDisposable
{
    private const string Back = "src/Ecole-Backend";
    private const string Front = "src/Ecole-Front";
    private static readonly HashSet<string> Aucun = [];

    private readonly string _racine = Directory.CreateTempSubdirectory("gp-regeneration-").FullName;

    public void Dispose() => GenerationBackendCompileTests.Supprimer(_racine);

    private string Dossier => Path.Combine(_racine, "cible");

    private static IReadOnlyList<FichierGenere> Generer(ModeleDomaine modele)
    {
        var resultat = MoteurGeneration.Generer(modele, MoteurGenerationTests.Types, null, TemplatesEmbarques.Tous);
        resultat.Erreurs.Should().BeEmpty();
        return resultat.Fichiers;
    }

    private static void AjouterAttribut(ModeleDomaine modele, string entite, string nom)
    {
        var e = modele.Modules.SelectMany(m => m.Entites).Single(x => x.NomTechnique == entite);
        e.Attributs.Add(new Attribut
        {
            Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = TypeLogique.Texte, Longueur = 30,
            Ordre = (short)(e.Attributs.Count + 1),
        });
    }

    private string Lire(string chemin) => File.ReadAllText(Path.Combine(Dossier, chemin));

    private void Ecrire(string chemin, string contenu)
    {
        var complet = Path.Combine(Dossier, chemin);
        Directory.CreateDirectory(Path.GetDirectoryName(complet)!);
        File.WriteAllText(complet, contenu);
    }

    /// <summary>Chemins dont l'empreinte diffère entre deux inventaires (ajoutés, modifiés ou disparus), triés.</summary>
    private static List<string> Differences(IReadOnlyDictionary<string, string> avant, IReadOnlyDictionary<string, string> apres) =>
        [.. avant.Keys.Union(apres.Keys).Where(c => avant.GetValueOrDefault(c) != apres.GetValueOrDefault(c)).Order(StringComparer.Ordinal)];

    [Fact]
    public void Ajout_d_un_attribut_ne_reecrit_que_les_fichiers_de_l_entite_et_le_code_manuel_reste_intact()
    {
        var modele = ModeleExempleBackend.Construire("Ecole");
        var dossier = new DossierCibleDisque(Dossier);
        var initiaux = Generer(modele);

        // 1. Génération initiale : tout est nouveau ; le manifeste liste les seuls fichiers régénérés.
        Regenerateur.Previsualiser(initiaux, dossier).Elements.Should().OnlyContain(e => e.Statut == StatutRegeneration.Nouveau && e.Diff!.StartsWith("--- /dev/null\n"));
        Directory.EnumerateFiles(Dossier, "*", SearchOption.AllDirectories).Should().BeEmpty("la prévisualisation n'écrit rien");
        var rapport = Regenerateur.Appliquer(initiaux, dossier, Aucun);
        rapport.Ecrits.Should().HaveCount(initiaux.Count);
        rapport.EstReussi.Should().BeTrue();
        ManifesteGeneration.Lire(dossier.LireManifeste()).Keys.Should().BeEquivalentTo(initiaux.Where(f => !f.GenereUneSeuleFois).Select(f => f.Chemin));
        initiaux.Should().OnlyContain(f => Lire(f.Chemin) == f.Contenu);

        // 2. Code manuel : partial à côté de l'entité, code-behind d'une page, .csproj retouché (généré une seule fois).
        var partiel = $"{Back}/Entities/Personnel/Enseignant.cs";
        var page = initiaux.First(f => f.Chemin.StartsWith(Front, StringComparison.Ordinal) && f.Chemin.EndsWith(".razor", StringComparison.Ordinal)
                                       && f.Chemin.Contains("Enseignant", StringComparison.Ordinal)).Chemin;
        var codeBehind = page + ".cs";
        var csproj = $"{Back}/Ecole-Backend.csproj";
        initiaux.Single(f => f.Chemin == csproj).GenereUneSeuleFois.Should().BeTrue();
        Ecrire(partiel, "namespace Ecole.Backend.Entities.Personnel;\n\npublic partial class Enseignant { public string Manuel => \"m\"; }\n");
        Ecrire(codeBehind, "// code-behind manuel\n");
        Ecrire(csproj, Lire(csproj) + "<!-- retouché -->\n");
        var manuels = new[] { partiel, codeBehind, csproj }.ToDictionary(c => c, Lire);

        var plan = Regenerateur.Planifier(initiaux, dossier);
        plan.Elements.Where(e => e.Statut is not (StatutRegeneration.Inchange or StatutRegeneration.IgnoreUneSeuleFois)).Select(e => $"{e.Chemin}={e.Statut}")
            .Should().BeEquivalentTo($"{partiel}=Manuel", $"{codeBehind}=Manuel");
        plan.Elements.Single(e => e.Chemin == csproj).Statut.Should().Be(StatutRegeneration.IgnoreUneSeuleFois);

        // 3. Ajout d'un attribut à « enseignant » : prévisualisation (diffs), application, seuls les fichiers attendus changent.
        var avant = dossier.Inventorier();
        AjouterAttribut(modele, "enseignant", "telephone");
        var suivants = Generer(modele);
        string[] attendus =
        [
            // Tout ce qui décrit les colonnes d'enseignant, et rien d'autre (le mapper Mapperly, le contrôleur, le service, les autres entités ne
            // bougent pas). Liste issue des templates P11-T02 à T04 : à tenir à jour si un template change.
            "database/01-schema.sql",
            $"{Back}/Contracts/Personnel/CreerEnseignantDto.g.cs",
            $"{Back}/Contracts/Personnel/CreerEnseignantDtoValidator.g.cs",
            $"{Back}/Contracts/Personnel/EnseignantDto.g.cs",
            $"{Back}/Contracts/Personnel/EnseignantListeDto.g.cs",
            $"{Back}/Contracts/Personnel/ModifierEnseignantDto.g.cs",
            $"{Back}/Contracts/Personnel/ModifierEnseignantDtoValidator.g.cs",
            $"{Back}/Entities/Personnel/Enseignant.g.cs",
            $"{Back}/Repositories/Configurations/Personnel/EnseignantConfiguration.g.cs",
            $"{Front}/Models/Personnel/EnseignantFormulaire.g.cs",
            $"{Front}/Pages/Personnel/EnseignantDetail.razor",
            $"{Front}/Pages/Personnel/EnseignantEdition.razor",
            $"{Front}/Pages/Personnel/EnseignantsListe.razor",
            $"{Front}/Resources/Textes.resx",
            "tests/Ecole-Front.Tests/Pages/Personnel/EnseignantsListeTests.g.cs",
        ];

        var apercu = Regenerateur.Previsualiser(suivants, dossier);
        var modifies = apercu.Elements.Where(e => e.Statut == StatutRegeneration.ModifieParGenerateur).ToList();
        modifies.Select(e => e.Chemin).Should().Equal(attendus);
        modifies.Should().OnlyContain(e => e.Diff!.Contains("telephone", StringComparison.OrdinalIgnoreCase) || e.Diff.Contains("Telephone", StringComparison.Ordinal));
        apercu.Elements.Should().NotContain(e => e.Statut == StatutRegeneration.Conflit || e.Statut == StatutRegeneration.Nouveau
                                                 || e.Statut == StatutRegeneration.SupprimeDuModele);
        apercu.Rapport.Compteurs[StatutRegeneration.ModifieParGenerateur].Should().Be(attendus.Length);
        dossier.Inventorier().Should().BeEquivalentTo(avant, "la prévisualisation n'écrit rien");

        rapport = Regenerateur.Appliquer(suivants, dossier, Aucun);
        rapport.Ecrits.Should().Equal(attendus);
        Differences(avant, dossier.Inventorier()).Should().Equal(attendus);
        manuels.Should().OnlyContain(m => Lire(m.Key) == m.Value);
        suivants.Where(f => attendus.Contains(f.Chemin)).Should().OnlyContain(f => Lire(f.Chemin) == f.Contenu);
    }

    [Fact]
    public void Fichier_genere_retouche_a_la_main_est_un_conflit_ecrase_seulement_sur_confirmation_de_ce_fichier()
    {
        var modele = ModeleExempleBackend.Construire("Ecole");
        var dossier = new DossierCibleDisque(Dossier);
        Regenerateur.Appliquer(Generer(modele), dossier, Aucun).EstReussi.Should().BeTrue();

        var entite = $"{Back}/Entities/Personnel/Enseignant.g.cs";
        var dto = $"{Back}/Contracts/Personnel/EnseignantDto.g.cs";
        var retouche = Lire(entite).Replace("public partial class Enseignant", "// retouche manuelle\npublic partial class Enseignant", StringComparison.Ordinal);
        retouche.Should().NotBe(Lire(entite));
        Ecrire(entite, retouche);
        Ecrire(dto, Lire(dto) + "// retouche\n");

        AjouterAttribut(modele, "enseignant", "bureau");
        var suivants = Generer(modele);
        var apercu = Regenerateur.Previsualiser(suivants, dossier);
        apercu.Elements.Where(e => e.Statut == StatutRegeneration.Conflit).Select(e => e.Chemin).Should().Equal(dto, entite);
        apercu.Elements.Single(e => e.Chemin == entite).Diff.Should().Contain("-// retouche manuelle\n").And.Contain("Bureau");

        // Sans confirmation : les deux conflits restent intacts, le reste est écrit ; ils restent des conflits à la génération suivante.
        var rapport = Regenerateur.Appliquer(suivants, dossier, Aucun);
        rapport.Conflits.Should().Equal(dto, entite);
        rapport.Ecrits.Should().NotContain([entite, dto]).And.Contain($"{Back}/Repositories/Configurations/Personnel/EnseignantConfiguration.g.cs");
        Lire(entite).Should().Be(retouche);
        Regenerateur.Planifier(suivants, dossier).Elements.Where(e => e.Statut == StatutRegeneration.Conflit).Select(e => e.Chemin).Should().Equal(dto, entite);

        // Confirmation de la seule entité : elle est écrasée, le DTO retouché reste en conflit et intact.
        rapport = Regenerateur.Appliquer(suivants, dossier, new HashSet<string> { entite });
        rapport.Ecrits.Should().Equal(entite);
        rapport.Conflits.Should().Equal(dto);
        Lire(entite).Should().Be(suivants.Single(f => f.Chemin == entite).Contenu);
        Lire(dto).Should().EndWith("// retouche\n");
        Regenerateur.Planifier(suivants, dossier).Elements.Single(e => e.Chemin == entite).Statut.Should().Be(StatutRegeneration.Inchange);
    }

    [Fact]
    public void Fichier_sorti_du_modele_est_propose_a_la_suppression_et_supprime_seulement_sur_confirmation()
    {
        var fichiers = Generer(ModeleExempleBackend.Construire("Ecole"));
        var dossier = new DossierCibleDisque(Dossier);
        Regenerateur.Appliquer(fichiers, dossier, Aucun);
        var retire = $"{Back}/Entities/Personnel/Enseignant.g.cs";
        var restants = fichiers.Where(f => f.Chemin != retire).ToList();

        var apercu = Regenerateur.Previsualiser(restants, dossier);
        apercu.Elements.Where(e => e.Statut != StatutRegeneration.Inchange && e.Statut != StatutRegeneration.IgnoreUneSeuleFois)
            .Should().ContainSingle().Which.Should().Match<ElementPlan>(e => e.Chemin == retire && e.Statut == StatutRegeneration.SupprimeDuModele
                                                                             && e.Diff!.Contains("+++ /dev/null\n", StringComparison.Ordinal));

        Regenerateur.Appliquer(restants, dossier, Aucun).SuppressionsProposees.Should().Equal(retire);
        File.Exists(Path.Combine(Dossier, retire)).Should().BeTrue();

        var rapport = Regenerateur.Appliquer(restants, dossier, new HashSet<string> { retire });
        rapport.Supprimes.Should().Equal(retire);
        File.Exists(Path.Combine(Dossier, retire)).Should().BeFalse();
        ManifesteGeneration.Lire(dossier.LireManifeste()).Should().NotContainKey(retire);
    }

    [Fact]
    public void Traversee_et_lien_symbolique_sont_refuses_sans_rien_ecrire_hors_du_dossier()
    {
        var dossier = new DossierCibleDisque(Dossier);
        var dehors = Path.Combine(_racine, "dehors");
        Directory.CreateDirectory(dehors);

        // Chemin généré qui sortirait du dossier : tout le plan est refusé, rien n'est écrit.
        var appliquer = () => Regenerateur.Appliquer([new FichierGenere("ok.g.cs", "ok", "t"), new FichierGenere("../dehors/evasion.g.cs", "x", "t")], dossier, Aucun);
        appliquer.Should().Throw<ArgumentException>();
        Directory.EnumerateFileSystemEntries(Dossier).Should().BeEmpty();
        foreach (var chemin in new[] { "../dehors/x", "a/../../dehors/x", "a\\..\\..\\x", "C:/x", ".git/config", ".generation/manifeste.json" })
        {
            ((Action)(() => dossier.Ecrire(chemin, [1]))).Should().Throw<InvalidOperationException>(chemin);
        }

        // Lien symbolique (ou jonction) dans le dossier vers l'extérieur : jamais suivi, l'écriture est refusée et signalée.
        CreerLien(Path.Combine(Dossier, "lien"), dehors).Should().BeTrue("lien symbolique, ou jonction sous Windows sans privilège");

        var rapport = Regenerateur.Appliquer([new FichierGenere("lien/evasion.g.cs", "x", "t"), new FichierGenere("ok.g.cs", "ok", "t")], dossier, Aucun);
        rapport.Refus.Should().ContainSingle().Which.Should().StartWith("lien/evasion.g.cs : ");
        rapport.Ecrits.Should().Equal("ok.g.cs");
        Directory.EnumerateFileSystemEntries(dehors).Should().BeEmpty();
        ManifesteGeneration.Lire(dossier.LireManifeste()).Keys.Should().Equal("ok.g.cs");
        dossier.Inventorier().Keys.Should().Equal("ok.g.cs");
    }

    private static bool CreerLien(string lien, string cible)
    {
        try
        {
            Directory.CreateSymbolicLink(lien, cible);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }
        }

        using var p = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", lien, cible]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
        p.WaitForExit();
        return p.ExitCode == 0 && Directory.Exists(lien);
    }
}
