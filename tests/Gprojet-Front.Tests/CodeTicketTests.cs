using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Models.Gitlab;
using Gprojet.Front.Models.Planification;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Onglet « Code » d'un ticket (P12-T05) : états de pipeline, nom de branche suggéré, création, états vide / erreur.</summary>
[Trait("Category", "Gitlab")]
public sealed class CodeTicketTests : BunitContext
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid TicketId = Guid.NewGuid();
    private readonly List<(HttpMethod Methode, string Url)> _requetes = [];
    private Func<HttpRequestMessage, HttpResponseMessage> _reponse = _ => new(HttpStatusCode.NotFound);

    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    public CodeTicketTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new GitlabApiClient(new HttpClient(new Simule(r =>
        {
            _requetes.Add((r.Method, r.RequestUri!.AbsolutePath));
            return _reponse(r);
        })) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<GitlabService>();
    }

    private static HttpResponseMessage Json<T>(T valeur, HttpStatusCode statut = HttpStatusCode.OK) => new(statut) { Content = JsonContent.Create(valeur, options: Web) };

    private static CodeTicketDto Code(string suggeree = "feature/p-t1-corriger", bool peut = true, params BrancheGitlabDto[] branches) =>
        new(EtatDuCode.Disponible, suggeree, peut, branches, [new CommitGitlabDto("abcdef1234567890", "Corrige le login", "Agent", "http://gl/c")],
            [new MergeRequestGitlabDto(12, "Login", "merged", "http://gl/m")]);

    private IRenderedComponent<OngletCodeTicket> Rendre() => Render<OngletCodeTicket>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.TicketId, TicketId));

    [Theory]
    [InlineData("success", "termine", "Réussi")]
    [InlineData("failed", "urgent", "Échoué")]
    [InlineData("running", "en-cours", "En cours")]
    [InlineData("pending", "en-attente", "En attente")]
    [InlineData("canceled", "annule", "Annulé")]
    [InlineData("manual", "a-faire", "Autre état")]
    public void Chaque_etat_de_pipeline_a_son_badge_de_la_charte_et_son_libelle_texte(string statut, string classe, string libelle)
    {
        _reponse = _ => Json(Code(branches: new BrancheGitlabDto("feature/p-t1-corriger", "http://gl/b", statut, "http://gl/p")));

        var cut = Rendre();

        var badge = cut.Find($"span.status-badge[data-pipeline='{statut}']");
        badge.ClassList.Should().Contain(["status-badge", classe]);
        badge.TextContent.Trim().Should().Be(libelle);
        ApparencePipeline.Classe(statut).Should().Be(classe);
    }

    [Fact]
    public void Affiche_branches_commits_et_merge_requests_avec_liens_surs_et_la_branche_suggeree()
    {
        _reponse = _ => Json(Code(peut: true, branches: new BrancheGitlabDto("feature/p-t1-corriger", "javascript:alert(1)", null, null)));

        var cut = Rendre();

        cut.Find("#co-branche-suggeree").TextContent.Should().Be("feature/p-t1-corriger");
        cut.Markup.Should().Contain("Corrige le login").And.Contain("abcdef12").And.Contain("!12").And.Contain("Fusionnée").And.Contain("Aucun pipeline");
        cut.Markup.Should().NotContain("javascript:");
        cut.FindAll("a[target=_blank]").Should().OnlyContain(a => a.GetAttribute("rel") == "noopener noreferrer");
        cut.FindAll("#co-creer-branche").Should().BeEmpty("la branche suggérée existe déjà");
    }

    [Fact]
    public void Creer_la_branche_appelle_l_API_puis_recharge_et_confirme()
    {
        var creee = false;
        _reponse = r => (r.Method.Method, r.RequestUri!.AbsolutePath) switch
        {
            ("POST", var chemin) when chemin.EndsWith("/gitlab/branche", StringComparison.Ordinal) => Json(new BrancheGitlabDto("feature/p-t1-corriger", "http://gl/b", null, null), HttpStatusCode.Created),
            _ => Json(creee ? Code(branches: new BrancheGitlabDto("feature/p-t1-corriger", "http://gl/b", "running", null)) : Code()),
        };
        var cut = Rendre();

        creee = true;
        cut.Find("#co-creer-branche").Click();

        _requetes.Should().Contain((HttpMethod.Post, $"/api/projets/{ProjetId}/tickets/{TicketId}/gitlab/branche"));
        cut.WaitForAssertion(() => cut.Find("span.status-badge[data-pipeline='running']"));
        cut.FindAll("#co-creer-branche").Should().BeEmpty();
        Services.GetRequiredService<NotificationUiService>().Messages.Should().ContainSingle(m => m.Type == TypeNotification.Succes && m.Message.Contains("feature/p-t1-corriger"));
    }

    [Fact]
    public void Un_observateur_ne_voit_pas_le_bouton_Creer_la_branche()
    {
        _reponse = _ => Json(Code(peut: false));

        var cut = Rendre();

        cut.FindAll("#co-creer-branche").Should().BeEmpty();
        cut.Find("#co-branche-suggeree").TextContent.Should().Be("feature/p-t1-corriger");
    }

    [Theory]
    [InlineData(EtatDuCode.NonConfigure, "GitLab n'est pas configuré")]
    [InlineData(EtatDuCode.SansDepot, "Aucun dépôt GitLab lié au projet")]
    public void Etat_vide_explicite_sans_GitLab_ou_sans_depot(EtatDuCode etat, string titre)
    {
        _reponse = _ => Json(new CodeTicketDto(etat, "feature/p-t1-x", false, [], [], []));

        var cut = Rendre();

        cut.Find(".empty-state .title").TextContent.Should().Be(titre);
        cut.FindAll("#co-creer-branche, table").Should().BeEmpty();
    }

    [Fact]
    public void Une_erreur_d_API_affiche_un_etat_d_erreur_avec_reessayer_qui_recharge()
    {
        var echec = true;
        _reponse = _ => echec
            ? new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = JsonContent.Create(new { title = "x", detail = "GitLab injoignable." }, mediaType: new("application/problem+json")) }
            : Json(Code());

        var cut = Rendre();

        cut.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger");
        echec = false;
        cut.Find("[role=alert] button").Click();
        cut.WaitForAssertion(() => cut.Find("#co-branche-suggeree"));
    }

    [Fact]
    public void La_fiche_ticket_ouvre_l_onglet_Code_au_clic_sans_charger_GitLab_avant()
    {
        _reponse = _ => Json(Code());
        var ticket = new TicketDto(TicketId, ProjetId, Guid.NewGuid(), "PRJ-T1", Guid.NewGuid(), Guid.NewGuid(), "Corriger", null, PrioriteProjet.Haute, null, 1, false,
            null, null, null, null, null, null, null, Guid.NewGuid(), 7);
        var plan = new PlanProjet([], [], [], [], []);

        var cut = Render<FicheTicketDialogue>(p => p.Add(c => c.Ticket, ticket).Add(c => c.Plan, plan));

        _requetes.Should().BeEmpty();
        cut.Find("#ft-onglet-details").GetAttribute("aria-selected").Should().Be("true");
        cut.Find("#ft-onglet-code").Click();
        cut.Find("#ft-onglet-code").GetAttribute("aria-selected").Should().Be("true");
        cut.WaitForAssertion(() => cut.Find("#co-branche-suggeree"));
    }
}
