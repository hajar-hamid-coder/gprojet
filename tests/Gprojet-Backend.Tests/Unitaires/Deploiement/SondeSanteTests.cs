using System.Net;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Infrastructure.Deploiement;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Tests.Unitaires.Deploiement;

/// <summary>Sonde de santé (P13-T03) contre un vrai serveur Kestrel local sur port libre, puis garde SSRF avec la configuration par défaut.</summary>
public sealed class SondeSanteTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private string _base = null!;

    public async Task InitializeAsync()
    {
        var b = WebApplication.CreateBuilder();
        b.Logging.ClearProviders();
        b.WebHost.UseUrls("http://127.0.0.1:0");
        _app = b.Build();
        _app.MapGet("/ok/health", () => Results.Ok("secret-interne"));
        _app.MapGet("/ko/health", () => Results.StatusCode(500));
        _app.MapGet("/lent/health", async () => { await Task.Delay(TimeSpan.FromSeconds(5)); return Results.Ok(); });
        _app.MapGet("/redir/health", () => Results.Redirect("/ok/health"));
        await _app.StartAsync();
        _base = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
    }

    public Task DisposeAsync() => _app.DisposeAsync().AsTask();

    private static SondeSante Sonde(bool locaux = true, int timeout = 1)
    {
        var o = new DeploiementOptions { AutoriserHotesLocaux = locaux, TimeoutSondeSecondes = timeout };
        return new SondeSante(new HttpClient(SondeSante.CreerHandler(o)), Options.Create(o), new HorlogeSysteme());
    }

    [Fact]
    public async Task Health_200_donne_OK_avec_code_et_latence_sans_contenu_de_reponse()
    {
        var r = await Sonde().SonderAsync(_base + "/ok");
        r.Should().Match<ResultatSonde>(x => x.Ok && x.CodeHttp == 200 && x.LatenceMs >= 0 && x.Motif == null);
    }

    [Fact]
    public async Task Code_500_donne_KO()
    {
        var r = await Sonde().SonderAsync(_base + "/ko");
        r.Should().Match<ResultatSonde>(x => !x.Ok && x.CodeHttp == 500);
    }

    [Fact]
    public async Task Redirection_non_suivie_donne_KO_302()
    {
        var r = await Sonde().SonderAsync(_base + "/redir");
        r.Should().Match<ResultatSonde>(x => !x.Ok && x.CodeHttp == 302);
    }

    [Fact]
    public async Task Reponse_trop_lente_donne_KO_apres_le_delai()
    {
        var r = await Sonde(timeout: 1).SonderAsync(_base + "/lent");
        r.Ok.Should().BeFalse();
        r.Motif.Should().Be("Délai dépassé.");
        r.LatenceMs.Should().BeInRange(900, 4000);
    }

    [Fact]
    public async Task Serveur_arrete_donne_KO()
    {
        var url = _base + "/ok";
        (await Sonde().SonderAsync(url)).Ok.Should().BeTrue();
        await _app.StopAsync();
        (await Sonde().SonderAsync(url)).Ok.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://127.0.0.1:1")]
    [InlineData("http://localhost:1")]
    [InlineData("http://[::1]:1")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://[::ffff:127.0.0.1]:1")]
    [InlineData("http://0.0.0.0:1")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://exemple.ma")]
    [InlineData("http://user:pass@exemple.ma")]
    public async Task Cibles_interdites_refusees_avec_la_configuration_par_defaut(string url)
    {
        var r = await Sonde(locaux: false).SonderAsync(url);
        r.Ok.Should().BeFalse();
        r.CodeHttp.Should().BeNull();
    }

    [Fact]
    public async Task Hote_local_refuse_par_defaut_meme_si_le_serveur_repond()
    {
        var r = await Sonde(locaux: false).SonderAsync(_base + "/ok");
        r.Ok.Should().BeFalse("loopback interdit : le serveur local n'est jamais contacté");
    }

    [Theory]
    [InlineData("10.1.2.3", false)]
    [InlineData("192.168.0.5", false)]
    [InlineData("172.16.0.1", false)]
    [InlineData("8.8.8.8", false)]
    [InlineData("127.0.0.1", true)]
    [InlineData("127.255.0.9", true)]
    [InlineData("169.254.169.254", true)]
    [InlineData("::1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("::ffff:169.254.169.254", true)]
    [InlineData("0.0.0.0", true)]
    [InlineData("224.0.0.1", true)]
    [InlineData("fd00:ec2::254", true)]
    public void Classification_des_adresses(string ip, bool interdite) =>
        SondeSante.EstInterdite(IPAddress.Parse(ip), autoriserLocaux: false).Should().Be(interdite);
}
