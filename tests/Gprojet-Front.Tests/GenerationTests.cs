using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>
/// Interface de génération (P11-T06) : configuration, lancement (prévisualisation, confirmation par fichier, ZIP, modèle incohérent), historique et
/// éditeur de templates (erreurs avec ligne et colonne, restauration), avec leurs états vide / chargement / erreur et les droits affichés.
/// </summary>
[Trait("Category", "Generation")]
public sealed class GenerationTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly ModeleDto V1 = new(Guid.NewGuid(), ProjetId, "Gestion", 1, StatutModeleDto.Valide, "Acme", null, 1);
    private static readonly ModeleDto V2 = new(Guid.NewGuid(), ProjetId, "Gestion", 2, StatutModeleDto.Brouillon, "Acme", null, 1);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private Func<HttpRequestMessage, string?, HttpResponseMessage?>? _surcharge;
    private ConfigGenerationDto _config = new(null, ProjetId, StackBackDto.Dotnet10, StackFrontDto.BlazorWasm, ArchitectureGenerationDto.CouchesGp, null, "generation/socle", 0);

    public GenerationTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpDialogue.ouvrir", _ => true);
        JSInterop.SetupVoid("gpDialogue.fermer", _ => true);
        JSInterop.SetupVoid("gpTelecharger", _ => true).SetVoidResult();
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new GenerationApiClient(new HttpClient(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<GenerationService>();
    }

    private static HttpResponseMessage Json<T>(T valeur, HttpStatusCode statut = HttpStatusCode.OK) => new(statut) { Content = JsonContent.Create(valeur, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r, string? corps)
    {
        _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, corps));
        if (_surcharge?.Invoke(r, corps) is { } reponse)
        {
            return reponse;
        }

        var chemin = r.RequestUri.AbsolutePath;
        if (chemin.EndsWith("/configuration", StringComparison.Ordinal))
        {
            if (r.Method == HttpMethod.Put)
            {
                var saisie = JsonSerializer.Deserialize<SaisieConfigGenerationDto>(corps!, Web)!;
                _config = new ConfigGenerationDto(Guid.NewGuid(), ProjetId, saisie.StackBack, saisie.StackFront, saisie.Architecture, saisie.DepotGitlabId, saisie.BrancheCible, 7);
            }

            return r.Method == HttpMethod.Delete ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(_config);
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    // ---- Configuration ----

    [Fact]
    public void La_configuration_par_defaut_est_signalee_et_l_enregistrement_envoie_la_saisie_avec_le_jeton()
    {
        var cut = Render<ConfigurationGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.PeutEcrire, true));
        cut.WaitForAssertion(() => cut.Find("#gen-config-defaut").TextContent.Should().Contain("valeurs par défaut"));
        cut.Find("#gen-config-reinitialiser").HasAttribute("disabled").Should().BeTrue();
        cut.FindAll("#gen-stack-back option").Select(o => o.GetAttribute("value")).Should().Equal("Dotnet10");

        cut.Find("#gen-depot").Change("etat/projet-x");
        cut.Find("#gen-branche").Change("generation/v1");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put));
        var envoye = JsonSerializer.Deserialize<SaisieConfigGenerationDto>(_requetes.Single(r => r.Methode == HttpMethod.Put).Corps!, Web)!;
        (envoye.DepotGitlabId, envoye.BrancheCible, envoye.Version).Should().Be(("etat/projet-x", "generation/v1", 0u));
        cut.WaitForAssertion(() => cut.FindAll("#gen-config-defaut").Should().BeEmpty());
        cut.Find("#gen-config-reinitialiser").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Un_jeton_d_acces_comme_depot_est_refuse_sans_appel_serveur()
    {
        var cut = Render<ConfigurationGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.PeutEcrire, true));
        cut.WaitForAssertion(() => cut.Find("#gen-depot"));
        cut.Find("#gen-depot").Change("glpat-abcdefghij0123456789");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("jeton"));
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Put);
    }

    [Fact]
    public void Sans_droit_le_formulaire_est_desactive_avec_son_explication()
    {
        var cut = Render<ConfigurationGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.PeutEcrire, false));
        cut.WaitForAssertion(() => cut.Find("#gen-config-sans-droit").TextContent.Should().Contain("peuvent modifier"));
        cut.Find("fieldset").HasAttribute("disabled").Should().BeTrue();
        cut.Find("#gen-config-enregistrer").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Une_erreur_de_chargement_propose_de_reessayer_et_le_conflit_est_signale()
    {
        _surcharge = (r, _) => r.Method == HttpMethod.Get ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : null;
        var cut = Render<ConfigurationGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.PeutEcrire, true));
        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("Impossible de charger la configuration"));

        _surcharge = (r, _) => r.Method == HttpMethod.Get ? Json(_config) : new HttpResponseMessage(HttpStatusCode.Conflict);
        cut.Find("button.primary").Click();
        cut.WaitForAssertion(() => cut.Find("#gen-config-enregistrer"));
        cut.Find("form").Submit(); // 409 : géré par le gestionnaire d'erreurs, la page reste utilisable
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put));
        cut.Find("#gen-config-enregistrer").HasAttribute("disabled").Should().BeFalse();
    }

    // ---- Lancement ----

    private static PrevisualisationRegenerationDto Apercu(params ElementRegenerationDto[] elements) =>
        new(elements, new RapportRegenerationDto(elements.GroupBy(e => e.Statut).ToDictionary(g => g.Key, g => g.Count()), [], [], [], [], [], [], 3));

    private static readonly ElementRegenerationDto[] Plan =
    [
        new("src/Acme/Nouveau.g.cs", StatutRegenerationDto.Nouveau, "--- /dev/null\n+++ b/src/Acme/Nouveau.g.cs\n+ligne\n"),
        new("src/Acme/Retouche.g.cs", StatutRegenerationDto.Conflit, "--- a/x\n+++ b/x\n-ancien\n+nouveau\n"),
        new("src/Acme/Orphelin.g.cs", StatutRegenerationDto.SupprimeDuModele, "--- a/o\n+++ /dev/null\n-contenu\n"),
        new("README.md", StatutRegenerationDto.IgnoreUneSeuleFois, null),
    ];

    private IRenderedComponent<LancementGeneration> Lancement(bool peutEcrire = true) =>
        Render<LancementGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, [V2, V1]).Add(c => c.PeutEcrire, peutEcrire));

    [Fact]
    public void Sans_modele_l_etat_vide_oriente_vers_la_modelisation()
    {
        var cut = Render<LancementGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, []));
        cut.Find(".empty-state .title").TextContent.Should().Contain("Aucun modèle");
        cut.FindAll("#gen-zip").Should().BeEmpty();
    }

    [Fact]
    public void La_previsualisation_liste_les_fichiers_avec_statut_icone_et_libelle_et_diff_sans_rien_appliquer()
    {
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/previsualisation", StringComparison.Ordinal) ? Json(Apercu(Plan)) : null;
        var cut = Lancement();

        cut.Find("#gen-previsualiser").Click();

        cut.WaitForAssertion(() => cut.FindAll("table.gen-table tbody tr").Should().HaveCount(4));
        var lignes = cut.FindAll("table.gen-table tbody tr");
        lignes[1].TextContent.Should().Contain("Conflit").And.Contain("Écraser");
        lignes[1].QuerySelector("i.fa-solid")!.GetAttribute("aria-hidden").Should().Be("true"); // l'icône ne porte pas seule l'information
        lignes[0].QuerySelector("input[type=checkbox]").Should().BeNull();
        lignes[3].TextContent.Should().Contain("Généré une seule fois");
        cut.FindAll(".gen-diff-ajout").Should().NotBeEmpty();
        cut.FindAll(".gen-diff-retrait").Should().NotBeEmpty();
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);
        cut.Find("#gen-appliquer").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void L_application_n_envoie_que_les_fichiers_confirmes_un_par_un()
    {
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/previsualisation", StringComparison.Ordinal) ? Json(Apercu(Plan))
            : r.RequestUri.AbsolutePath.EndsWith("/application", StringComparison.Ordinal)
                ? Json(new RapportRegenerationDto(new Dictionary<StatutRegenerationDto, int>(), ["src/Acme/Nouveau.g.cs", "src/Acme/Retouche.g.cs"], [], [], ["src/Acme/Orphelin.g.cs"], [], [], 5))
                : null;
        var executions = 0;
        var cut = Render<LancementGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, [V2, V1]).Add(c => c.PeutEcrire, true)
            .Add(c => c.OnExecute, () => executions++));
        cut.Find("#gen-previsualiser").Click();
        cut.WaitForAssertion(() => cut.FindAll("table.gen-table tbody tr").Should().HaveCount(4));

        cut.FindAll("table.gen-table input[type=checkbox]")[0].Change(true); // le conflit seulement, pas la suppression
        cut.Find("#gen-appliquer").Click();

        cut.WaitForAssertion(() => cut.Find("#gen-rapport").TextContent.Should().Contain("2 fichier(s) écrit(s)").And.Contain("1 en attente"));
        var envoye = JsonSerializer.Deserialize<ApplicationRegenerationDto>(_requetes.Single(r => r.Url.Contains("/application", StringComparison.Ordinal)).Corps!, Web)!;
        envoye.CheminsConfirmes.Should().Equal("src/Acme/Retouche.g.cs");
        cut.WaitForAssertion(() => executions.Should().Be(1));
    }

    [Fact]
    public void Le_zip_est_telecharge_sous_le_nom_du_modele_et_la_page_previent_l_historique()
    {
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/zip", StringComparison.Ordinal)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) } : null;
        var executions = 0;
        var cut = Render<LancementGeneration>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, [V2, V1]).Add(c => c.PeutEcrire, true)
            .Add(c => c.OnExecute, () => executions++));

        cut.Find("#gen-zip").Click();

        cut.WaitForAssertion(() => JSInterop.Invocations.Should().Contain(i => i.Identifier == "gpTelecharger"));
        var appel = JSInterop.Invocations.Single(i => i.Identifier == "gpTelecharger");
        (appel.Arguments[0], appel.Arguments[1], appel.Arguments[2]).Should().Be(("Acme-v2.zip", "application/zip", Convert.ToBase64String([1, 2, 3])));
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.Contains($"/modeles/{V2.Id}/generation/zip", StringComparison.Ordinal));
        cut.WaitForAssertion(() => executions.Should().Be(1));
    }

    [Fact]
    public void Un_modele_incoherent_affiche_ses_erreurs_avec_position_et_ne_telecharge_rien()
    {
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/zip", StringComparison.Ordinal)
            ? Json(new ErreursGenerationDto([new ErreurGenerationDto("coherence", "client", "ENTITE_SANS_IDENTIFIANT : l'entité n'a pas d'identifiant", 4, 9)]), HttpStatusCode.UnprocessableEntity)
            : null;
        var cut = Lancement();

        cut.Find("#gen-zip").Click();

        cut.WaitForAssertion(() => cut.Find(".gen-erreurs[role=alert]").TextContent.Should().Contain("ENTITE_SANS_IDENTIFIANT").And.Contain("ligne 4, colonne 9"));
        JSInterop.Invocations.Should().NotContain(i => i.Identifier == "gpTelecharger");
    }

    [Fact]
    public void Sans_droit_le_zip_et_l_application_sont_desactives_mais_la_previsualisation_reste_permise()
    {
        var cut = Lancement(peutEcrire: false);
        cut.Find("#gen-zip").HasAttribute("disabled").Should().BeTrue();
        cut.Find("#gen-appliquer").HasAttribute("disabled").Should().BeTrue();
        cut.Find("#gen-previsualiser").HasAttribute("disabled").Should().BeFalse();
        cut.Find("#gen-zip-aide").TextContent.Should().Contain("peuvent modifier");
        cut.Find("#gen-zip").GetAttribute("aria-describedby").Should().Be("gen-zip-aide");
    }

    // ---- Historique ----

    private static PageDto<ExecutionGenerationDto> Historique(params ExecutionGenerationDto[] e) => new(e, e.Length, 1, 10);

    [Fact]
    public void L_historique_montre_version_fichiers_statut_duree_et_lanceur()
    {
        var execution = new ExecutionGenerationDto(Guid.NewGuid(), V1.Id, 3, Guid.NewGuid(), "Karim Alaoui", DateTimeOffset.Now, StatutExecutionDto.Succes, 76, 420);
        var echec = execution with { Id = Guid.NewGuid(), Statut = StatutExecutionDto.Echec, NbFichiers = 0, DureeMs = null };
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/executions", StringComparison.Ordinal) ? Json(Historique(execution, echec)) : null;

        var cut = Render<HistoriqueGeneration>(p => p.Add(c => c.ProjetId, ProjetId));

        cut.WaitForAssertion(() => cut.FindAll("table.gen-table tbody tr").Should().HaveCount(2));
        var l1 = cut.FindAll("table.gen-table tbody tr")[0].TextContent;
        l1.Should().Contain("v3").And.Contain("76").And.Contain("Réussie").And.Contain("420 ms").And.Contain("Karim Alaoui");
        cut.FindAll("table.gen-table tbody tr")[1].TextContent.Should().Contain("Échec");
        cut.FindAll("nav.gen-pagination").Should().BeEmpty();
    }

    [Fact]
    public void L_historique_vide_et_en_erreur_ont_leur_etat_et_la_pagination_demande_la_page_suivante()
    {
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/executions", StringComparison.Ordinal) ? Json(Historique()) : null;
        var vide = Render<HistoriqueGeneration>(p => p.Add(c => c.ProjetId, ProjetId));
        vide.WaitForAssertion(() => vide.Find(".empty-state .title").TextContent.Should().Contain("Aucune génération"));

        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/executions", StringComparison.Ordinal) ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : null;
        var erreur = Render<HistoriqueGeneration>(p => p.Add(c => c.ProjetId, ProjetId));
        erreur.WaitForAssertion(() => erreur.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger l'historique"));

        var e = new ExecutionGenerationDto(Guid.NewGuid(), V1.Id, 1, Guid.NewGuid(), "A B", DateTimeOffset.Now, StatutExecutionDto.Succes, 1, 1);
        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/executions", StringComparison.Ordinal) ? Json(new PageDto<ExecutionGenerationDto>([e], 25, 1, 10)) : null;
        var cut = Render<HistoriqueGeneration>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForAssertion(() => cut.Find("#gen-suivant"));
        cut.Find("#gen-precedent").HasAttribute("disabled").Should().BeTrue();
        cut.Find("#gen-suivant").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("page=2", StringComparison.Ordinal)));
    }

    // ---- Templates ----

    private static TemplateGenerationResumeDto Resume(string nom, OrigineTemplateDto origine, uint version = 0) =>
        new(nom, CoucheTemplateDto.Entite, PorteeTemplateDto.Entite, "out/{{ entite.classe }}.cs", origine, true, 0, version);

    private static TemplateGenerationDto Detail(string nom, OrigineTemplateDto origine, string contenu = "// {{ entite.classe }}", uint version = 0) =>
        new(nom, CoucheTemplateDto.Entite, PorteeTemplateDto.Entite, "out/{{ entite.classe }}.cs", contenu, origine, true, 0, version);

    private void SimulerTemplates(Func<HttpRequestMessage, string?, HttpResponseMessage?>? plus = null)
    {
        var origine = OrigineTemplateDto.Embarque;
        _surcharge = (r, corps) =>
        {
            if (plus?.Invoke(r, corps) is { } p)
            {
                if (r.Method == HttpMethod.Put && p.IsSuccessStatusCode)
                {
                    origine = OrigineTemplateDto.Projet;
                }

                return p;
            }

            var chemin = r.RequestUri!.AbsolutePath;
            if (r.Method == HttpMethod.Delete)
            {
                origine = OrigineTemplateDto.Embarque;
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            if (chemin.EndsWith("/templates", StringComparison.Ordinal))
            {
                return Json(new[] { Resume("backend-entite", origine), Resume("backend-service", OrigineTemplateDto.Global) });
            }

            return chemin.EndsWith("/templates/backend-entite", StringComparison.Ordinal) ? Json(Detail("backend-entite", origine, version: origine == OrigineTemplateDto.Projet ? 5u : 0u)) : null;
        };
    }

    private IRenderedComponent<EditeurTemplates> Editeur(bool peutEcrire = true)
    {
        var cut = Render<EditeurTemplates>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.PeutEcrire, peutEcrire));
        cut.WaitForAssertion(() => cut.FindAll(".gen-template-choix").Should().HaveCount(2));
        return cut;
    }

    [Fact]
    public void La_liste_montre_l_origine_de_chaque_template_et_se_filtre_par_nom()
    {
        SimulerTemplates();
        var cut = Editeur();
        cut.FindAll(".gen-template-choix")[0].TextContent.Should().Contain("backend-entite").And.Contain("Par défaut");
        cut.FindAll(".gen-template-choix")[1].TextContent.Should().Contain("Global");
        cut.Find(".gen-template-edition").TextContent.Should().Contain("Choisissez un template");

        cut.Find("#gen-templates-filtre").Input("service");

        cut.FindAll(".gen-template-choix").Should().ContainSingle().Which.TextContent.Should().Contain("backend-service");
    }

    [Fact]
    public void Un_template_invalide_affiche_ses_erreurs_avec_ligne_et_colonne_et_reste_non_enregistre()
    {
        SimulerTemplates((r, _) => r.Method == HttpMethod.Put
            ? Json(new ErreursGenerationDto([new ErreurGenerationDto("backend-entite", null, "contenu : Unexpected token", 2, 6)]), HttpStatusCode.UnprocessableEntity)
            : null);
        var cut = Editeur();
        cut.FindAll(".gen-template-choix")[0].Click();
        cut.WaitForAssertion(() => cut.Find("#gen-template-contenu"));

        cut.Find("#gen-template-contenu").Change("// ok\n{{ if }}\n");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Find("#gen-template-erreurs").TextContent.Should().Contain("ligne 2, colonne 6").And.Contain("Unexpected token"));
        cut.Find("#gen-template-contenu").GetAttribute("aria-describedby").Should().Be("gen-template-erreurs");
        cut.FindAll(".gen-template-choix")[0].TextContent.Should().Contain("Par défaut"); // rien d'enregistré
        cut.Find("#gen-template-restaurer").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Un_template_valide_devient_une_surcharge_puis_se_restaure_apres_confirmation()
    {
        SimulerTemplates((r, _) => r.Method == HttpMethod.Put ? Json(Detail("backend-entite", OrigineTemplateDto.Projet, "// surcharge", 5)) : null);
        var cut = Editeur();
        cut.FindAll(".gen-template-choix")[0].Click();
        cut.WaitForAssertion(() => cut.Find("#gen-template-contenu"));

        cut.Find("#gen-template-contenu").Change("// surcharge");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.FindAll(".gen-template-choix")[0].TextContent.Should().Contain("Surchargé"));
        cut.FindAll("#gen-template-erreurs").Should().BeEmpty();
        var put = _requetes.Single(r => r.Methode == HttpMethod.Put);
        put.Url.Should().EndWith("/templates/backend-entite");
        JsonSerializer.Deserialize<SaisieTemplateGenerationDto>(put.Corps!, Web)!.Contenu.Should().Be("// surcharge");
        cut.Find("#gen-template-restaurer").HasAttribute("disabled").Should().BeFalse();

        cut.Find("#gen-template-restaurer").Click();
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Delete); // confirmation d'abord
        cut.FindAll(".formulaire-actions button.primary")[^1].Click();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Delete && r.Url.EndsWith("/templates/backend-entite", StringComparison.Ordinal)));
        cut.WaitForAssertion(() => cut.FindAll(".gen-template-choix")[0].TextContent.Should().Contain("Par défaut"));
    }

    [Fact]
    public void Sans_droit_l_edition_est_desactivee_et_une_liste_vide_a_son_etat()
    {
        SimulerTemplates();
        var cut = Editeur(peutEcrire: false);
        cut.FindAll(".gen-template-choix")[0].Click();
        cut.WaitForAssertion(() => cut.Find("#gen-template-contenu"));
        cut.Find("#gen-template-contenu").HasAttribute("disabled").Should().BeTrue();
        cut.Find("#gen-template-enregistrer").HasAttribute("disabled").Should().BeTrue();

        _surcharge = (r, _) => r.RequestUri!.AbsolutePath.EndsWith("/templates", StringComparison.Ordinal) ? Json(Array.Empty<TemplateGenerationResumeDto>()) : null;
        var vide = Render<EditeurTemplates>(p => p.Add(c => c.ProjetId, ProjetId));
        vide.WaitForAssertion(() => vide.Find(".empty-state .title").TextContent.Should().Contain("Aucun template"));
    }

    // ---- Client d'API ----

    [Fact]
    public async Task Le_client_rend_les_erreurs_du_422_sans_les_perdre()
    {
        _surcharge = (r, _) => Json(new ErreursGenerationDto([new ErreurGenerationDto("t", "e", "m", 1, 2)]), HttpStatusCode.UnprocessableEntity);
        var api = Services.GetRequiredService<GenerationApiClient>();

        var zip = await api.ZipAsync(ProjetId, V1.Id, "x.zip");
        var tpl = await api.EnregistrerTemplateAsync(ProjetId, "backend-entite", new SaisieTemplateGenerationDto("p", "c"));

        zip.Contenu.Should().BeNull();
        zip.Echec!.Erreurs[0].Should().Be(new ErreurGenerationDto("t", "e", "m", 1, 2));
        tpl.Template.Should().BeNull();
        tpl.Echec!.Erreurs[0].Ligne.Should().Be(1);

        _surcharge = (r, _) => new HttpResponseMessage(HttpStatusCode.Forbidden);
        var act = () => api.ZipAsync(ProjetId, V1.Id, "x.zip");
        (await act.Should().ThrowAsync<ApiException>()).Which.Statut.Should().Be(403);
    }
}
