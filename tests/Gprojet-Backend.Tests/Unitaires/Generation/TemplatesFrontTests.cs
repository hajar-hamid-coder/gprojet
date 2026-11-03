using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Tests.Integration;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Templates du front (P11-T04) sur le modèle d'exemple : arborescence exacte, convention de régénération, déterminisme, en-têtes, un type par fichier,
/// aucun texte en dur ni ressource externe, ressources complètes, contrôles selon le type et <c>controle_ui</c>, charte HCP, pagination alignée sur le
/// backend. La compilation du front généré et ses tests bUnit : <c>GenerationApplicationTests</c>.
/// </summary>
public sealed partial class TemplatesFrontTests
{
    private const string Front = "src/Ecole-Front/";
    private const string Tests = "tests/Ecole-Front.Tests/";

    internal static IEnumerable<DefinitionTemplate> Templates => TemplatesEmbarques.Tous.Where(t => t.Nom.StartsWith("front-", StringComparison.Ordinal));

    private static readonly string[] GeneresUneFois =
    [
        Front + "App.razor", Front + "Ecole-Front.csproj", Front + "Layouts/MainLayout.razor", Front + "Program.cs", Front + "_Imports.razor",
        Front + "wwwroot/css/app.front.css", Front + "wwwroot/index.html", Tests + "Ecole-Front.Tests.csproj",
    ];

    private static readonly string[] Modele =
    [
        Front + "Api/ApiClientBase.g.cs", Front + "Api/ApiException.g.cs", Front + "Components/AlerteErreur.razor", Front + "Components/Pagination.razor",
        Front + "DependancesFront.g.cs", Front + "Layouts/MenuNavigation.razor", Front + "Models/OptionListe.g.cs", Front + "Resources/Textes.g.cs",
        Front + "Resources/Textes.resx", Front + "Resources/TextesExtensions.g.cs", Front + "wwwroot/css/app.css", Tests + "ReponsesSimulees.g.cs",
    ];

    private static readonly (string Module, string Entite, string Pluriel)[] Entites =
    [
        ("Scolarite", "Cours", "Cours"), ("Scolarite", "Etudiant", "Etudiants"), ("Personnel", "Enseignant", "Enseignants"),
    ];

    private static ResultatGeneration Generer(ModeleDomaine modele, IEnumerable<DefinitionTemplate>? templates = null) =>
        MoteurGeneration.Generer(modele, MoteurGenerationTests.Types, null, templates ?? Templates);

    private static Dictionary<string, FichierGenere> Fichiers(ModeleDomaine? modele = null) =>
        Generer(modele ?? ModeleExempleBackend.Construire()).Fichiers.ToDictionary(f => f.Chemin, StringComparer.Ordinal);

    private static IEnumerable<string> AttendusParEntite() => Entites.SelectMany(e => new[]
    {
        $"{Front}Api/{e.Module}/{e.Pluriel}ApiClient.g.cs", $"{Front}Models/{e.Module}/{e.Entite}Formulaire.g.cs",
        $"{Front}Pages/{e.Module}/{e.Entite}Detail.razor", $"{Front}Pages/{e.Module}/{e.Entite}Edition.razor", $"{Front}Pages/{e.Module}/{e.Pluriel}Liste.razor",
        $"{Front}Services/{e.Module}/{e.Entite}Service.g.cs", $"{Tests}Pages/{e.Module}/{e.Pluriel}ListeTests.g.cs",
    });

    [GeneratedRegex(@"^(?:public|internal)\s+(?:(?:sealed|static|abstract)\s+)*(partial\s+)?(class|record|interface|enum)\s+(\w+)", RegexOptions.Multiline)]
    private static partial Regex DeclarationType();

    [GeneratedRegex(@"@\*.*?\*@", RegexOptions.Singleline)]
    private static partial Regex CommentaireRazor();

    [GeneratedRegex(@"@code\s*\{.*\z", RegexOptions.Singleline)]
    private static partial Regex BlocCode();

    [GeneratedRegex(@"^@(?:page|using|inject|inherits)\b.*$", RegexOptions.Multiline)]
    private static partial Regex Directive();

    [GeneratedRegex(@"@\((?:[^()]|\((?:[^()]|\([^()]*\))*\))*\)")]
    private static partial Regex ExpressionEntreParentheses();

    [GeneratedRegex(@"@T\[[^\]]*\]|@[\w.]+(?:\([^)]*\))?")]
    private static partial Regex ExpressionImplicite();

    [GeneratedRegex(@"^\s*@?(?:else\s+if|else|if|foreach|switch|var)\b[^\n]*$", RegexOptions.Multiline)]
    private static partial Regex ControleDeFlux();

    [GeneratedRegex(@"(?<![=\-])>([^<>]+)<")]
    private static partial Regex TexteEntreBalises();

    [GeneratedRegex(@"T\[""([^""@]+)""\]")]
    private static partial Regex CleTexte();

    /// <summary>Textes nus d'un composant Razor : ce qui reste entre les balises une fois retirés commentaires, directives, code et expressions.</summary>
    internal static IEnumerable<string> TextesEnDur(string razor)
    {
        var sans = BlocCode().Replace(Directive().Replace(CommentaireRazor().Replace(razor, ""), ""), "");
        sans = ControleDeFlux().Replace(sans, "").Replace("{", "").Replace("}", "");
        sans = ExpressionImplicite().Replace(ExpressionEntreParentheses().Replace(sans, ""), "");
        return TexteEntreBalises().Matches(sans).Select(m => m.Groups[1].Value.Trim()).Where(t => t.Any(char.IsLetter));
    }

    [Fact]
    public void Catalogue_front_et_convention_de_regeneration()
    {
        Templates.Should().HaveCount(27).And.OnlyContain(t => !t.ParEnumeration && t.Origine == OrigineTemplate.Embarque);
        Templates.Where(t => t.Portee == PorteeTemplate.Entite).Select(t => t.Nom).Should().BeEquivalentTo(
            "front-api-client", "front-formulaire-modele", "front-page-detail", "front-page-edition", "front-page-liste", "front-service", "front-test-liste");
        Templates.Where(t => t.GenereUneSeuleFois).Select(t => t.Nom).Should().BeEquivalentTo(
            "front-app", "front-csproj", "front-layout", "front-program", "front-imports", "front-css-complement", "front-index", "front-tests-csproj");
    }

    [Fact]
    public void Modele_d_exemple_produit_l_arborescence_exacte_du_front()
    {
        var resultat = Generer(ModeleExempleBackend.Construire());

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => f.Chemin).Should().BeEquivalentTo(Modele.Concat(GeneresUneFois).Concat(AttendusParEntite()));
        resultat.Fichiers.Should().OnlyContain(f => f.GenereUneSeuleFois == GeneresUneFois.Contains(f.Chemin));
    }

    [Fact]
    public void Generation_du_front_est_deterministe_octet_par_octet()
    {
        var premier = Generer(ModeleExempleBackend.Construire());
        var second = Generer(ModeleExempleBackend.Construire(), Templates.Reverse());

        premier.Fichiers.Select(f => (f.Chemin, Convert.ToHexString(f.EnOctets()))).Should().Equal(second.Fichiers.Select(f => (f.Chemin, Convert.ToHexString(f.EnOctets()))));
    }

    [Fact]
    public void Fichiers_generes_ont_un_en_tete_stable_et_un_type_par_fichier()
    {
        foreach (var f in Fichiers().Values.Where(f => f.Chemin.EndsWith(".g.cs", StringComparison.Ordinal)))
        {
            f.Contenu.Should().StartWith("// <auto-generated>\n", f.Chemin).And.Contain("\n#nullable enable\n", f.Chemin).And.NotContain("TODO", f.Chemin);
            var types = DeclarationType().Matches(f.Contenu);
            types.Should().ContainSingle(f.Chemin);
            Path.GetFileName(f.Chemin).Should().Be(types[0].Groups[3].Value + ".g.cs", f.Chemin);
            types[0].Groups[1].Success.Should().BeTrue($"{f.Chemin} doit être partial pour accueillir le code manuel");
        }

        // Pages et composants régénérés : commentaire Razor auto-generated ; le code manuel va dans un X.razor.cs voisin.
        foreach (var f in Fichiers().Values.Where(f => f.Chemin.EndsWith(".razor", StringComparison.Ordinal) && !f.GenereUneSeuleFois))
        {
            f.Contenu.Should().StartWith("@* <auto-generated>\n", f.Chemin).And.Contain(Path.GetFileNameWithoutExtension(f.Chemin) + ".razor.cs, classe partial", f.Chemin);
        }
    }

    [Fact]
    public void Aucun_texte_en_dur_dans_les_composants_les_pages_et_les_mises_en_page()
    {
        var razors = Fichiers().Values.Where(f => f.Chemin.EndsWith(".razor", StringComparison.Ordinal)).ToList();

        razors.Should().HaveCountGreaterThan(10);
        foreach (var f in razors)
        {
            TextesEnDur(f.Contenu).Should().BeEmpty(f.Chemin);
            f.Contenu.Should().NotMatchRegex(@"(?:aria-label|title|placeholder|alt)=""(?!@)", f.Chemin);
        }

        // Le détecteur détecte bien un texte planté.
        TextesEnDur("<h1>Bonjour</h1>\n<p>@T[\"x\"]</p>").Should().Equal("Bonjour");
    }

    [Fact]
    public void Aucune_ressource_externe_chargee_depuis_Internet()
    {
        foreach (var f in Fichiers().Values)
        {
            Regex.Matches(f.Contenu, @"(?i)(?:https?:)?//[\w.-]+\.[a-z]{2,}").Where(m => !m.Value.Contains("w3.org", StringComparison.Ordinal)).Should().BeEmpty(f.Chemin);
            f.Contenu.Should().NotMatchRegex(@"(?i)@import|googleapis|gstatic|cdn\.|unpkg|jsdelivr|(?:src|href)=""https?:", f.Chemin);
        }
    }

    [Fact]
    public void Ressources_completes_chaque_cle_utilisee_existe_dans_Textes_resx()
    {
        var f = Fichiers();
        var resx = XDocument.Parse(f[Front + "Resources/Textes.resx"].Contenu).Root!.Elements("data").ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

        resx.Should().ContainKeys("App.Titre", "Module.SCOLARITE", "Module.PERSONNEL", "Scolarite.Etudiant.Libelle", "Scolarite.Etudiant.Pluriel",
            "Scolarite.Etudiant.Attr.Matricule", "Scolarite.Etudiant.Nav.Cours", "Scolarite.Cours.Nav.Enseignant", "Enum.Niveau.Licence", "Enum.Niveau.DoctoratEnCours");
        resx["Enum.Niveau.DoctoratEnCours"].Should().Be("Doctorat \"en cours\"");
        resx["Scolarite.Etudiant.Nav.Cours"].Should().Be("Cours");
        foreach (var fichier in f.Values.Where(x => x.Chemin.EndsWith(".razor", StringComparison.Ordinal) || x.Chemin.EndsWith(".cs", StringComparison.Ordinal)))
        {
            foreach (var cle in CleTexte().Matches(fichier.Contenu).Select(m => m.Groups[1].Value))
            {
                resx.Should().ContainKey(cle, $"{fichier.Chemin} utilise la clé « {cle} »");
            }
        }

        // Tous les membres de toutes les énumérations du modèle ont leur libellé (clé construite à l'exécution : Enum.{Type}.{Membre}).
        resx.Keys.Count(k => k.StartsWith("Enum.Niveau.", StringComparison.Ordinal)).Should().Be(3);
    }

    [Fact]
    public void Page_liste_suit_le_balisage_de_la_charte_et_la_pagination_bornee_du_backend()
    {
        var f = Fichiers();
        var liste = f[Front + "Pages/Scolarite/EtudiantsListe.razor"].Contenu;

        liste.Should().Contain("@page \"/scolarite/etudiants\"").And.Contain("class=\"explorer-table table-generee").And.Contain("class=\"explorer-header\"")
            .And.Contain("class=\"explorer-row\"").And.Contain("class=\"toolbar-btn primary\" href=\"scolarite/etudiants/nouveau\"").And.Contain("class=\"empty-state\"")
            .And.Contain("role=\"status\"").And.Contain("<AlerteErreur").And.Contain("<Pagination Page=\"_page\"").And.Contain("--colonnes: 11")
            .And.NotContain("HttpClient");
        f[Front + "Services/Scolarite/EtudiantService.g.cs"].Contenu.Should().Contain("public const int Taille = 20;").And.Contain("api.ListerAsync(page, Taille, ct)");
        f[Front + "Api/Scolarite/EtudiantsApiClient.g.cs"].Contenu.Should().Contain("?page={page}&taille={taille}").And.Contain("ApiClientBase(http)");
    }

    [Fact]
    public void Formulaire_choisit_le_controle_selon_le_type_et_controle_ui_et_valide_avec_les_validateurs_partages()
    {
        var f = Fichiers();
        var edition = f[Front + "Pages/Scolarite/EtudiantEdition.razor"].Contenu;

        edition.Should().Contain("class=\"form-group\"")
            .And.Contain("id=\"champ-Matricule\"").And.Contain("maxlength=\"20\"")
            .And.MatchRegex("<textarea id=\"champ-Biographie\"")
            .And.MatchRegex("type=\"number\" step=\"1\" min=\"16\" max=\"99\"[^>]*@bind=\"_f.Age\"")
            .And.MatchRegex("type=\"number\" step=\"any\" min=\"0\" max=\"20.00\"[^>]*@bind=\"_f.Moyenne\"")
            .And.Contain("<input type=\"checkbox\" id=\"champ-Boursier\" @bind=\"_f.Boursier\" />")
            .And.MatchRegex("type=\"date\"[^>]*@bind=\"_f.DateNaissance\"")
            .And.MatchRegex("type=\"datetime-local\"[^>]*@bind=\"_f.InscritLe\"")
            .And.MatchRegex("<textarea id=\"champ-Preferences\"")
            .And.Contain("<select id=\"champ-Niveau\"").And.Contain("<option value=\"@Niveau.DoctoratEnCours\">@T[\"Enum.Niveau.DoctoratEnCours\"]</option>")
            .And.Contain("<fieldset>").And.Contain("_optionsCours").And.Contain("aria-required=\"true\"")
            .And.Contain("role=\"alert\"").And.Contain("@onsubmit:preventDefault").And.Contain("FocusAsync()");
        // Association 1:N obligatoire : liste déroulante alimentée par le service de l'entité liée.
        f[Front + "Pages/Scolarite/CoursEdition.razor"].Contenu.Should().Contain("@inject EnseignantService SvcEnseignant").And.Contain("@bind=\"_f.EnseignantId\"")
            .And.Contain("@foreach (var option in _optionsEnseignant)").And.Contain("@using Ecole.Front.Services.Personnel");
        f[Front + "Services/Scolarite/EtudiantService.g.cs"].Contenu.Should().Contain("new CreerEtudiantDtoValidator().Validate(formulaire.VersCreation())")
            .And.Contain("new ModifierEtudiantDtoValidator().Validate(formulaire.VersModification())");
        f[Front + "Models/Scolarite/EtudiantFormulaire.g.cs"].Contenu.Should().Contain("public List<Guid> CoursIds { get; set; } = [];").And.Contain("public string? Preferences { get; set; }")
            .And.Contain("public uint Version { get; set; }").And.Contain("public Niveau Niveau { get; set; }");
    }

    [Fact]
    public void Front_est_branche_sur_le_backend_et_la_solution()
    {
        var f = Fichiers(); // front seul : le slnx et le .csproj du backend sont dans le socle
        f[Front + "Ecole-Front.csproj"].Contenu.Should().Contain("Microsoft.NET.Sdk.BlazorWebAssembly").And.Contain("<RootNamespace>Ecole.Front</RootNamespace>")
            .And.Contain("Include=\"../Ecole-Backend/Contracts/**/*.cs\"").And.Contain("Link=\"Contracts/%(RecursiveDir)%(Filename)%(Extension)\"");
        f[Front + "DependancesFront.g.cs"].Contenu.Should().Contain("AddEcoleFront(this IServiceCollection services, Uri adresseApi)")
            .And.Contain("services.AddHttpClient<EtudiantsApiClient>(c => c.BaseAddress = adresseApi);").And.Contain("services.AddScoped<EnseignantService>();");
        f[Front + "wwwroot/index.html"].Contenu.Should().Contain("<link rel=\"stylesheet\" href=\"css/app.css\" />").And.Contain("blazor.webassembly.js");
        f[Front + "Layouts/MenuNavigation.razor"].Contenu.Should().Contain("href=\"scolarite/etudiants\"").And.Contain("href=\"personnel/enseignants\"").And.Contain("@T[\"Module.SCOLARITE\"]");

        var socle = TemplatesEmbarques.Tous.Where(t => t.Nom.StartsWith("socle-", StringComparison.Ordinal));
        var g = Generer(ModeleExempleBackend.Construire(), socle).Fichiers.ToDictionary(x => x.Chemin, StringComparer.Ordinal);
        g["Ecole.slnx"].Contenu.Should().Contain("<Project Path=\"src/Ecole-Front/Ecole-Front.csproj\" />").And.Contain("<Project Path=\"tests/Ecole-Front.Tests/Ecole-Front.Tests.csproj\" />");
        g["src/Ecole-Backend/Ecole-Backend.csproj"].Contenu.Should().Contain("<ProjectReference Include=\"../Ecole-Front/Ecole-Front.csproj\" ReferenceOutputAssembly=\"false\" />")
            .And.Contain("Microsoft.AspNetCore.Components.WebAssembly.Server");
        g["src/Ecole-Backend/Program.cs"].Contenu.Should().Contain("app.UseBlazorFrameworkFiles();").And.Contain("app.MapFallbackToFile(\"/\", \"index.html\");")
            .And.Contain("^(?!api(/|$)|health|openapi).*$");
    }

    [Fact]
    public void Feuille_de_charte_est_la_copie_fidele_sans_import_externe()
    {
        var depot = GenerationBackendCompileTests.RacineDepot();
        var charte = File.ReadAllLines(Path.Combine(depot, "design/charte-hcp/app.css")).Where(l => !l.StartsWith("@import", StringComparison.Ordinal));
        var generee = Fichiers()[Front + "wwwroot/css/app.css"].Contenu.Split('\n').Skip(3); // 3 lignes d'en-tete ajoutees avant la copie

        string.Join("\n", generee).Trim().Should().Be(string.Join("\n", charte.Select(l => l.TrimEnd('\r'))).Trim());
        Fichiers()[Front + "wwwroot/css/app.front.css"].Contenu.Should().Contain("prefers-reduced-motion: reduce");
    }

    [Fact]
    public void Entite_sans_pages_ou_sans_api_ne_produit_aucun_fichier_front()
    {
        var modele = ModeleExempleBackend.Construire();
        modele.Modules.SelectMany(m => m.Entites).Single(e => e.NomTechnique == "enseignant").GenererPages = false;
        modele.Modules.SelectMany(m => m.Entites).Single(e => e.NomTechnique == "cours").GenererApi = false;

        var chemins = Generer(modele).Fichiers.Select(f => f.Chemin).ToList();

        chemins.Should().NotContain(c => c.Contains("Enseignant", StringComparison.Ordinal) || c.Contains("Cours", StringComparison.Ordinal));
        chemins.Should().Contain(Front + "Pages/Scolarite/EtudiantEdition.razor");
        // L'étudiant reste généré, sans liste déroulante ni case à cocher pour l'entité liée absente du front.
        Fichiers(modele)[Front + "Pages/Scolarite/EtudiantEdition.razor"].Contenu.Should().NotContain("_optionsCours").And.NotContain("<fieldset>");
        Fichiers(modele)[Front + "Layouts/MenuNavigation.razor"].Contenu.Should().NotContain("personnel/");
    }

    [Fact]
    public void Libelles_hostiles_ne_cassent_ni_le_resx_ni_les_pages()
    {
        var modele = ModeleExempleBackend.Construire();
        modele.Nom = "École <b>\"&\"</b> */";
        var etudiant = modele.Modules.SelectMany(m => m.Entites).Single(e => e.NomTechnique == "etudiant");
        etudiant.LibelleUi = "Étudiant <script>alert(1)</script> @{ }";
        etudiant.Attributs.Single(a => a.NomTechnique == "nom").LibelleUi = "Nom & \"prénom\" ]]>";

        var f = Fichiers(modele);

        var resx = XDocument.Parse(f[Front + "Resources/Textes.resx"].Contenu).Root!.Elements("data").ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);
        resx["Scolarite.Etudiant.Libelle"].Should().Be("Étudiant <script>alert(1)</script> @{ }");
        resx["Scolarite.Etudiant.Attr.Nom"].Should().Be("Nom & \"prénom\" ]]>");
        f[Front + "wwwroot/css/app.css"].Contenu.Should().NotContain("<b>");
        f[Front + "Pages/Scolarite/EtudiantEdition.razor"].Contenu.Should().NotContain("alert(1)");
        TextesEnDur(f[Front + "Pages/Scolarite/EtudiantsListe.razor"].Contenu).Should().BeEmpty();
    }
}
