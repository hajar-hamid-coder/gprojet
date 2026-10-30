using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Suite anti-fuite des contrôleurs Projets (P5-T06, H-079). Les endpoints sont découverts par le routage : un endpoint sans cas
/// dans <see cref="Cas"/> fait échouer la suite. Organigramme : D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre de P, agt ancien
/// membre de P) et S2 (chefS2) ; D1 → V2 (chefV2 ; delegV2 reçoit V2 avec le droit d'affecter) ; D2 (dir2) → V3 (chefV3).
/// P : créé par dir, affecté V1 puis S1 (EN_COURS), avec affectations, membre, jalon et élément RAID. Projets « à soi » :
/// Q2 (dir2), Qv2 (chefV2, vu aussi par delegV2), Qs2 (chefS2), R (porté par S1, agt membre).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AntiFuiteProjetsTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Espace = "Gprojet.Backend.Web.Controllers.Projets";
    /// <summary>Les phases sont une ressource de projet (api/projets/{projetId}/phases) bien que rangées dans le module Planification.</summary>
    private static readonly string[] ControleursPhases =
    [
        "Gprojet.Backend.Web.Controllers.Planification.PhasesController",
        "Gprojet.Backend.Web.Controllers.Planification.ValidationsPhaseController",
        "Gprojet.Backend.Web.Controllers.Planification.TachesController",
        "Gprojet.Backend.Web.Controllers.Planification.TicketsController",
        "Gprojet.Backend.Web.Controllers.Planification.OrdonnancementController",
        "Gprojet.Backend.Web.Controllers.Planification.PlanningController",
        "Gprojet.Backend.Web.Controllers.Planification.BaselinesController",
        "Gprojet.Backend.Web.Controllers.Temps.SyntheseTempsController",
    ];

    private static readonly DateOnly Aujourdhui =DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private WebApplicationFactory<Program> _f = null!;

    /// <summary>Profils pour qui P est hors périmètre, et le projet que chacun doit voir (cas positif).</summary>
    public static TheoryData<string> ProfilsHorsPerimetre => ["dir2", "chefV2", "chefS2", "agt", "delegV2"];

    private static readonly Dictionary<string, string> ProjetDuProfil = new()
    {
        ["dir2"] = "Q2",
        ["chefV2"] = "Qv2",
        ["delegV2"] = "Qv2",
        ["chefS2"] = "Qs2",
        ["agt"] = "R",
    };

    private enum Genre
    {
        /// <summary>Route portant l'id d'un projet : 404 hors périmètre ou inexistant.</summary>
        Projet,

        /// <summary>GET api/projets : filtré par le périmètre.</summary>
        Liste,

        /// <summary>POST api/projets : pas d'id, garde PeutCreerProjet.</summary>
        Creation,

        /// <summary>Types de projet : lecture authentifiée, écriture Administration.</summary>
        Referentiel,
    }

    private sealed record CasEndpoint(Genre Genre, Func<AntiFuiteProjetsTests, object?> Corps);

    private static CasEndpoint P(Func<AntiFuiteProjetsTests, object?>? corps = null) => new(Genre.Projet, corps ?? (_ => null));

    private static CasEndpoint Ref() => new(Genre.Referentiel, _ => new { });

    /// <summary>Table de couverture : clé = « VERBE gabarit de route ». Tout endpoint Projets doit y figurer.</summary>
    private static readonly Dictionary<string, CasEndpoint> Cas = new()
    {
        ["GET api/projets"] = new(Genre.Liste, _ => null),
        ["GET api/projets/a-affecter"] = new(Genre.Liste, _ => null),
        ["GET api/projets/entites-creation"] = new(Genre.Creation, _ => null),
        ["POST api/projets"] = new(Genre.Creation, t => new CreerProjetDto("Interdit", t.Id("DEV"))),
        ["GET api/projets/{projetId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/historique"] = P(),
        ["GET api/projets/{projetId:guid}/affectations"] = P(),
        ["POST api/projets/{projetId:guid}/affectations"] = P(t => new AffecterProjetDto(t.Id("V1"))),
        ["POST api/projets/{projetId:guid}/affectations/{affectationId:guid}/acceptation"] = P(),
        ["POST api/projets/{projetId:guid}/affectations/{affectationId:guid}/renvoi"] = P(_ => new RenvoyerAffectationDto("Non")),
        ["POST api/projets/{projetId:guid}/affectations/{affectationId:guid}/annulation"] = P(),
        ["POST api/projets/{projetId:guid}/affectations/{affectationId:guid}/reaffectation"] = P(t => new ReaffecterProjetDto(t.Id("V1"), "Motif")),
        ["GET api/projets/{projetId:guid}/membres"] = P(),
        ["POST api/projets/{projetId:guid}/membres"] = P(t => new AjouterMembreDto(t.Id("a1"))),
        ["PUT api/projets/{projetId:guid}/membres/{membreId:guid}"] = P(_ => new ModifierMembreDto(10m)),
        ["DELETE api/projets/{projetId:guid}/membres/{membreId:guid}"] = P(),
        ["PUT api/projets/{projetId:guid}/chef-projet"] = P(t => new DesignerChefProjetDto(t.Id("a1"))),
        ["GET api/projets/{projetId:guid}/jalons"] = P(),
        ["POST api/projets/{projetId:guid}/jalons"] = P(_ => new SaisieJalonDto("Jalon", Aujourdhui)),
        ["PUT api/projets/{projetId:guid}/jalons/{jalonId:guid}"] = P(_ => new SaisieJalonDto("Jalon", Aujourdhui)),
        ["DELETE api/projets/{projetId:guid}/jalons/{jalonId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/raid"] = P(),
        ["POST api/projets/{projetId:guid}/raid"] = P(_ => new SaisieRaidDto(TypeDeRaid.Action, "Action")),
        ["PUT api/projets/{projetId:guid}/raid/{elementId:guid}"] = P(_ => new SaisieRaidDto(TypeDeRaid.Action, "Action")),
        ["DELETE api/projets/{projetId:guid}/raid/{elementId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/phases"] = P(),
        ["POST api/projets/{projetId:guid}/phases"] = P(_ => new SaisiePhaseDto("Interdite")),
        ["PUT api/projets/{projetId:guid}/phases/{phaseId:guid}"] = P(_ => new SaisiePhaseDto("Interdite")),
        ["PUT api/projets/{projetId:guid}/phases/{phaseId:guid}/ordre"] = P(_ => new DeplacerPhaseDto(1)),
        ["DELETE api/projets/{projetId:guid}/phases/{phaseId:guid}"] = P(),
        ["POST api/projets/{projetId:guid}/phases/{phaseId:guid}/livrables"] = P(_ => new SaisieLivrableDto("Interdit")),
        ["PUT api/projets/{projetId:guid}/phases/{phaseId:guid}/livrables/{livrableId:guid}"] = P(_ => new SaisieLivrableDto("Interdit")),
        ["DELETE api/projets/{projetId:guid}/phases/{phaseId:guid}/livrables/{livrableId:guid}"] = P(),
        ["POST api/projets/{projetId:guid}/phases/{phaseId:guid}/demarrage"] = P(),
        ["GET api/projets/{projetId:guid}/phases/{phaseId:guid}/validations"] = P(),
        ["POST api/projets/{projetId:guid}/phases/{phaseId:guid}/soumission"] = P(),
        ["POST api/projets/{projetId:guid}/phases/{phaseId:guid}/decision"] = P(_ => new DeciderValidationPhaseDto(true)),
        ["GET api/projets/{projetId:guid}/taches"] = P(),
        ["POST api/projets/{projetId:guid}/taches"] = P(t => new SaisieTacheDto("Interdite", t.Id("phase"))),
        ["PUT api/projets/{projetId:guid}/taches/{tacheId:guid}"] = P(_ => new SaisieTacheDto("Interdite")),
        ["PUT api/projets/{projetId:guid}/taches/{tacheId:guid}/ordre"] = P(_ => new DeplacerTacheDto(1)),
        ["DELETE api/projets/{projetId:guid}/taches/{tacheId:guid}"] = P(),
        ["POST api/projets/{projetId:guid}/taches/{tacheId:guid}/demarrage"] = P(_ => new DemarrerTacheDto(0, "Interdit")),
        ["GET api/projets/{projetId:guid}/taches/{tacheId:guid}/derogations"] = P(),
        ["POST api/projets/{projetId:guid}/taches/{tacheId:guid}/cloture"] = P(_ => new CloreTacheDto(0)),
        ["GET api/projets/{projetId:guid}/tickets"] = P(),
        ["GET api/projets/{projetId:guid}/tickets/transitions-autorisees"] = P(),
        ["POST api/projets/{projetId:guid}/tickets"] = P(t => new SaisieTicketDto("Interdit", t.Id("tache"), t.Id("tache"))),
        ["PUT api/projets/{projetId:guid}/tickets/{ticketId:guid}"] = P(_ => new SaisieTicketDto("Interdit")),
        ["PUT api/projets/{projetId:guid}/tickets/{ticketId:guid}/rang"] = P(_ => new DeplacerTicketDto(1)),
        ["POST api/projets/{projetId:guid}/tickets/{ticketId:guid}/transition"] = P(t => new TransiterTicketDto(t.Id("tache"), 0)),
        ["DELETE api/projets/{projetId:guid}/tickets/{ticketId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/tickets/{ticketId:guid}/liens"] = P(),
        ["POST api/projets/{projetId:guid}/tickets/{ticketId:guid}/liens"] = P(t => new SaisieLienTicketDto(t.Id("ticket2"), TypeDeLienTicket.LieA)),
        ["DELETE api/projets/{projetId:guid}/tickets/{ticketId:guid}/liens/{lienId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/dependances"] = P(),
        ["POST api/projets/{projetId:guid}/dependances"] = P(t => new SaisieDependanceDto(t.Id("tache2"), t.Id("tache"))),
        ["PUT api/projets/{projetId:guid}/dependances/{dependanceId:guid}"] = P(t => new SaisieDependanceDto(t.Id("tache2"), t.Id("tache"))),
        ["DELETE api/projets/{projetId:guid}/dependances/{dependanceId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/planning"] = P(),
        ["POST api/projets/{projetId:guid}/planning/recalcul"] = P(),
        ["GET api/projets/{projetId:guid}/baselines"] = P(),
        ["POST api/projets/{projetId:guid}/baselines"] = P(_ => new SaisieBaselineDto("Interdite")),
        ["GET api/projets/{projetId:guid}/baselines/{baselineId:guid}"] = P(),
        ["GET api/projets/{projetId:guid}/baselines/{baselineId:guid}/comparaison"] = P(),
        ["GET api/projets/{projetId:guid}/temps/synthese"] = P(),
        ["GET api/projets/types-projet"] = Ref(),
        ["GET api/projets/types-projet/{id:guid}"] = Ref(),
        ["POST api/projets/types-projet"] = Ref(),
        ["PUT api/projets/types-projet/{id:guid}"] = Ref(),
        ["DELETE api/projets/types-projet/{id:guid}"] = Ref(),
        ["GET api/projets/types-projet/{id:guid}/modeles-phases"] = Ref(),
        ["POST api/projets/types-projet/{id:guid}/modeles-phases"] = Ref(),
        ["PUT api/projets/types-projet/{id:guid}/modeles-phases/ordre"] = Ref(),
        ["PUT api/projets/types-projet/{id:guid}/modeles-phases/{modeleId:guid}"] = Ref(),
        ["DELETE api/projets/types-projet/{id:guid}/modeles-phases/{modeleId:guid}"] = Ref(),
    };

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "chefV2", "dir2", "chefV3", "a1", "agt", "delegV2"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "S2", "V2", "D2", "V3"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("S2", "SERVICE", "V1", Chemin("D1", "V1", "S2"), "chefS2"),
            ("V2", "DIVISION", "D1", Chemin("D1", "V2"), "chefV2"),
            ("D2", "DIRECTION", null, Chemin("D2"), "dir2"),
            ("V3", "DIVISION", "D2", Chemin("D2", "V3"), "chefV3"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = "S1";
        rattachement["agt"] = "S1";
        rattachement["delegV2"] = "V2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Jour(-30)}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        sql += $"INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_affecter) VALUES ('{Id("chefV2")}', '{Id("delegV2")}', '{Id("V2")}', '{Jour(-2)}', '{Jour(10)}', true);\n";
        await Executer(sql);
        _ids["DEV"] = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
        _ids["modele"] = Guid.Parse((await ScalarAsync($"SELECT id FROM projet.modele_phase WHERE type_projet_id = '{Id("DEV")}' AND NOT est_supprime LIMIT 1"))!);

        _f = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        });

        // P : D1 → V1 → S1, équipe (a1 actif ; agt ancien membre), jalon, RAID.
        _ids["P"] = await CreerAsync("dir", "Projet P");
        _ids["aff1"] = await AffecterAsync("dir", Id("P"), "V1", "chefV");
        _ids["aff2"] = await AffecterAsync("chefV", Id("P"), "S1", "chefS");
        _ids["mbr"] = await PosterAsync<MembreProjetDto>("chefS", $"/api/projets/{Id("P")}/membres", new AjouterMembreDto(Id("a1")), m => m.Id);
        var ancien = await PosterAsync<MembreProjetDto>("chefS", $"/api/projets/{Id("P")}/membres", new AjouterMembreDto(Id("agt")), m => m.Id);
        await Executer($"UPDATE projet.membre_projet SET date_debut = '{Jour(-10)}', date_fin = '{Jour(-1)}' WHERE id = '{ancien}'");
        _ids["jal"] = await PosterAsync<JalonDto>("chefS", $"/api/projets/{Id("P")}/jalons", new SaisieJalonDto("Recette", Aujourdhui.AddDays(20)), j => j.Id);
        _ids["raid"] = await PosterAsync<ElementRaidDto>("chefS", $"/api/projets/{Id("P")}/raid", new SaisieRaidDto(TypeDeRaid.Action, "Relancer"), e => e.Id);

        _ids["phase"] = (await PosterAsync<PhaseDto>("chefS", $"/api/projets/{Id("P")}/phases", new SaisiePhaseDto("Phase P"), x => x.Id));
        _ids["tache"] = await PosterAsync<TacheDto>("chefS", $"/api/projets/{Id("P")}/taches", new SaisieTacheDto("Tâche P", Id("phase")), x => x.Id);
        _ids["tache2"] = await PosterAsync<TacheDto>("chefS", $"/api/projets/{Id("P")}/taches", new SaisieTacheDto("Tâche P2", Id("phase")), x => x.Id);
        var typeBug = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        _ids["ticket"] = await PosterAsync<TicketDto>("chefS", $"/api/projets/{Id("P")}/tickets", new SaisieTicketDto("Ticket P", Id("tache"), typeBug), x => x.Id);
        _ids["ticket2"] = await PosterAsync<TicketDto>("chefS", $"/api/projets/{Id("P")}/tickets", new SaisieTicketDto("Ticket P2", Id("tache"), typeBug), x => x.Id);
        _ids["lien"] = await PosterAsync<LienTicketDto>("chefS", $"/api/projets/{Id("P")}/tickets/{Id("ticket")}/liens", new SaisieLienTicketDto(Id("ticket2"), TypeDeLienTicket.Bloque), x => x.Id);
        _ids["dependance"] = await PosterAsync<DependanceDto>("chefS", $"/api/projets/{Id("P")}/dependances", new SaisieDependanceDto(Id("tache"), Id("tache2")), x => x.Id);
        _ids["baseline"] = Guid.CreateVersion7();
        await Executer($"INSERT INTO planif.baseline (id, projet_id, libelle) VALUES ('{Id("baseline")}', '{Id("P")}', 'Baseline P'); INSERT INTO planif.baseline_tache (baseline_id, tache_id) VALUES ('{Id("baseline")}', '{Id("tache")}');");
        _ids["livrable"] = await PosterAsync<LivrableDto>("chefS", $"/api/projets/{Id("P")}/phases/{Id("phase")}/livrables", new SaisieLivrableDto("Livrable P"), x => x.Id);

        // Projets des profils (cas positifs).
        _ids["Q2"] = await CreerAsync("dir2", "Projet Q2");
        _ids["Qv2"] = await CreerAsync("chefV2", "Projet Qv2");
        _ids["Qs2"] = await CreerAsync("chefS2", "Projet Qs2");
        _ids["R"] = await CreerAsync("chefS", "Projet R");
        await PosterAsync<MembreProjetDto>("chefS", $"/api/projets/{Id("R")}/membres", new AjouterMembreDto(Id("agt")), m => m.Id);
    }

    public async Task DisposeAsync() => await _f.DisposeAsync();

    private static string Jour(int decalage) => Aujourdhui.AddDays(decalage).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    private HttpClient Client(string agent)
    {
        var c = _f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task<Guid> PosterAsync<T>(string acteur, string url, object? corps, Func<T, Guid> id)
    {
        var r = await Client(acteur).PostAsJsonAsync(url, corps);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return id((await r.Content.ReadFromJsonAsync<T>())!);
    }

    private Task<Guid> CreerAsync(string acteur, string intitule) =>
        PosterAsync<ProjetDto>(acteur, "/api/projets", new CreerProjetDto(intitule, Id("DEV")), p => p.Id);

    private async Task<Guid> AffecterAsync(string acteur, Guid projet, string cible, string accepteur)
    {
        var aff = await PosterAsync<AffectationDto>(acteur, $"/api/projets/{projet}/affectations", new AffecterProjetDto(Id(cible)), a => a.Id);
        (await Client(accepteur).PostAsync($"/api/projets/{projet}/affectations/{aff}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        return aff;
    }

    /// <summary>Endpoints des contrôleurs Projets, découverts par le routage : « VERBE gabarit » → politiques déclarées.</summary>
    private Dictionary<string, string[]> Endpoints() =>
        _f.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerTypeInfo is { } t
                && (t.Namespace == Espace || ControleursPhases.Contains(t.FullName)))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Select(v => (
                Cle: $"{v} {e.RoutePattern.RawText}",
                Politiques: e.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).OfType<string>().ToArray())))
            .ToDictionary(x => x.Cle, x => x.Politiques);

    /// <summary>Remplace les paramètres de route par des ids ; une sous-ressource absente du dictionnaire reçoit un id inconnu.</summary>
    private static string Url(string gabarit, Guid projet, IReadOnlyDictionary<string, Guid> sous) =>
        "/" + gabarit
            .Replace("{projetId:guid}", projet.ToString(), StringComparison.Ordinal)
            .Replace("{affectationId:guid}", (sous.GetValueOrDefault("affectationId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{membreId:guid}", (sous.GetValueOrDefault("membreId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{jalonId:guid}", (sous.GetValueOrDefault("jalonId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{elementId:guid}", (sous.GetValueOrDefault("elementId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{phaseId:guid}", (sous.GetValueOrDefault("phaseId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{tacheId:guid}", (sous.GetValueOrDefault("tacheId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{livrableId:guid}", (sous.GetValueOrDefault("livrableId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{ticketId:guid}", (sous.GetValueOrDefault("ticketId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{lienId:guid}", (sous.GetValueOrDefault("lienId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{baselineId:guid}", (sous.GetValueOrDefault("baselineId", Guid.NewGuid())).ToString(), StringComparison.Ordinal)
            .Replace("{dependanceId:guid}", (sous.GetValueOrDefault("dependanceId", Guid.NewGuid())).ToString(), StringComparison.Ordinal);

    private Dictionary<string, Guid> SousRessourcesDeP() => new()
    {
        ["affectationId"] = Id("aff2"),
        ["membreId"] = Id("mbr"),
        ["jalonId"] = Id("jal"),
        ["elementId"] = Id("raid"),
        ["phaseId"] = Id("phase"),
        ["livrableId"] = Id("livrable"),
        ["tacheId"] = Id("tache"),
        ["dependanceId"] = Id("dependance"),
        ["ticketId"] = Id("ticket"),
        ["lienId"] = Id("lien"),
        ["baselineId"] = Id("baseline"),
    };

    private async Task<HttpResponseMessage> EnvoyerAsync(string acteur, string cle, string url)
    {
        var verbe = cle[..cle.IndexOf(' ', StringComparison.Ordinal)];
        using var requete = new HttpRequestMessage(new HttpMethod(verbe), url);
        if (verbe is "POST" or "PUT")
        {
            requete.Content = JsonContent.Create(Cas[cle].Corps(this));
        }

        return await Client(acteur).SendAsync(requete);
    }

    /// <summary>ProblemDetails sans traceId (seule partie propre à la requête) : deux 404 « qui ne révèlent rien » sont identiques.</summary>
    private static async Task<string> CorpsNormaliseAsync(HttpResponseMessage r)
    {
        var json = JsonNode.Parse(await r.Content.ReadAsStringAsync())!.AsObject();
        json.Remove("traceId");
        return json.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
    }

    /// <summary>Empreinte de P et de ses sous-ressources (xmin change à toute écriture) : aucune requête refusée ne doit la modifier.</summary>
    private Task<string?> EmpreinteDePAsync()
    {
        var p = Id("P");
        return ScalarAsync($"""
            SELECT string_agg(x, ',' ORDER BY x) FROM (
              SELECT 'p' || xmin::text AS x FROM projet.projet WHERE id = '{p}'
              UNION ALL SELECT 'a' || id || xmin::text FROM projet.affectation_projet WHERE projet_id = '{p}'
              UNION ALL SELECT 'm' || id || xmin::text FROM projet.membre_projet WHERE projet_id = '{p}'
              UNION ALL SELECT 'j' || id || xmin::text FROM projet.jalon WHERE projet_id = '{p}'
              UNION ALL SELECT 'r' || id || xmin::text FROM projet.element_raid WHERE projet_id = '{p}'
              UNION ALL SELECT 'h' || id || xmin::text FROM planif.phase WHERE projet_id = '{p}'
              UNION ALL SELECT 't' || id || xmin::text FROM planif.tache WHERE projet_id = '{p}'
              UNION ALL SELECT 'l' || id || xmin::text FROM planif.livrable WHERE phase_id IN (SELECT id FROM planif.phase WHERE projet_id = '{p}')
              UNION ALL SELECT 'v' || id || xmin::text FROM planif.validation_phase WHERE phase_id IN (SELECT id FROM planif.phase WHERE projet_id = '{p}')
              UNION ALL SELECT 'k' || id || xmin::text FROM planif.ticket WHERE projet_id = '{p}'
              UNION ALL SELECT 'n' || id || xmin::text FROM planif.lien_ticket WHERE source_id IN (SELECT id FROM planif.ticket WHERE projet_id = '{p}')
              UNION ALL SELECT 'd' || id || xmin::text FROM planif.dependance_tache WHERE successeur_id IN (SELECT id FROM planif.tache WHERE projet_id = '{p}')
              UNION ALL SELECT 'b' || id || xmin::text FROM planif.baseline WHERE projet_id = '{p}'
              UNION ALL SELECT 'q' || id || xmin::text FROM planif.baseline_tache WHERE baseline_id IN (SELECT id FROM planif.baseline WHERE projet_id = '{p}')
              UNION ALL SELECT 'o' || id || xmin::text FROM planif.derogation_ordre WHERE tache_id IN (SELECT id FROM planif.tache WHERE projet_id = '{p}')) e
            """);
    }

    private async Task<List<Guid>> ListerProjetsAsync(string acteur, string filtres = "")
    {
        var page = await Client(acteur).GetFromJsonAsync<PageDto<ProjetResumeDto>>($"/api/projets?taille=200{filtres}");
        page!.Total.Should().BeLessThanOrEqualTo(200, "la liste tient sur une page dans ce jeu d'essai");
        return [.. page.Elements.Select(e => e.Id)];
    }

    [Fact]
    public void Tout_endpoint_Projets_a_un_cas_et_toute_route_de_projet_porte_PeutVoirProjet()
    {
        var endpoints = Endpoints();

        endpoints.Keys.Should().BeEquivalentTo(Cas.Keys, "un endpoint Projets ajouté sans cas anti-fuite (ou un cas orphelin) doit faire échouer la suite");
        foreach (var (cle, politiques) in endpoints.Where(e => e.Key.Contains("{projetId", StringComparison.Ordinal) || Cas[e.Key].Genre is Genre.Liste or Genre.Creation))
        {
            politiques.Should().Contain(RolesApplication.PolitiquePeutVoirProjet, cle);
        }

        endpoints["POST api/projets"].Should().Contain(RolesApplication.PolitiquePeutCreerProjet);
        endpoints["GET api/projets/entites-creation"].Should().Contain(RolesApplication.PolitiquePeutCreerProjet);
        foreach (var (cle, politiques) in endpoints.Where(e => Cas[e.Key].Genre == Genre.Referentiel && !e.Key.StartsWith("GET", StringComparison.Ordinal)))
        {
            politiques.Should().Contain(RolesApplication.PolitiqueAdministration, cle);
        }
    }

    [Theory]
    [MemberData(nameof(ProfilsHorsPerimetre))]
    public async Task Projet_hors_perimetre_ou_inexistant_404_identique_sur_tous_les_endpoints(string profil)
    {
        var avant = await EmpreinteDePAsync();
        var reference = await CorpsNormaliseAsync(await Client(profil).GetAsync($"/api/projets/{Guid.NewGuid()}"));
        reference.Should().Contain("\"status\":404").And.Contain("Projet introuvable.");
        var sousP = SousRessourcesDeP();

        foreach (var cle in Cas.Where(c => c.Value.Genre == Genre.Projet).Select(c => c.Key))
        {
            var gabarit = cle[(cle.IndexOf(' ', StringComparison.Ordinal) + 1)..];
            foreach (var (libelle, url) in new[]
                     {
                         ("hors périmètre", Url(gabarit, Id("P"), sousP)),
                         ("inexistant", Url(gabarit, Guid.NewGuid(), sousP)),
                         ("hors périmètre, sous-ressources inconnues", Url(gabarit, Id("P"), new Dictionary<string, Guid>())),
                     })
            {
                var r = await EnvoyerAsync(profil, cle, url);
                r.StatusCode.Should().Be(HttpStatusCode.NotFound, $"{profil} {cle} ({libelle})");
                (await CorpsNormaliseAsync(r)).Should().Be(reference, $"{profil} {cle} ({libelle}) : le 404 ne doit rien révéler");
            }

            // Sous-ressource de P adressée par le projet du profil : jamais de succès.
            if (gabarit.Count(ch => ch == '{') > 1)
            {
                var r = await EnvoyerAsync(profil, cle, Url(gabarit, Id(ProjetDuProfil[profil]), sousP));
                ((int)r.StatusCode).Should().BeOneOf([403, 404], $"{profil} {cle} : sous-ressource de P via son propre projet");
            }
        }

        (await EmpreinteDePAsync()).Should().Be(avant, "aucune requête refusée ne doit modifier P");
    }

    [Theory]
    [MemberData(nameof(ProfilsHorsPerimetre))]
    public async Task Aucune_liste_ne_contient_d_element_hors_perimetre_et_le_projet_du_profil_est_visible(string profil)
    {
        var sien = Id(ProjetDuProfil[profil]);
        var client = Client(profil);

        // Cas positif : le projet de son périmètre est visible, ses listes répondent.
        (await client.GetAsync($"/api/projets/{sien}")).StatusCode.Should().Be(HttpStatusCode.OK, profil);
        (await ListerProjetsAsync(profil)).Should().BeEquivalentTo([sien], $"{profil} ne voit que son périmètre");

        // Les filtres ne contournent pas le périmètre.
        (await ListerProjetsAsync(profil, $"&entiteId={Id("S1")}")).Should().NotContain(Id("P"));
        (await ListerProjetsAsync(profil, $"&entiteId={Id("D1")}&statut=EnCours")).Should().NotContain(Id("P"));

        var deP = SousRessourcesDeP().Values.Append(Id("aff1")).ToHashSet();
        foreach (var cle in Cas.Keys.Where(k => k.StartsWith("GET api/projets/{projetId:guid}/", StringComparison.Ordinal) && k.Count(ch => ch == '{') == 1))
        {
            var r = await client.GetAsync(Url(cle[4..], sien, new Dictionary<string, Guid>()));
            r.StatusCode.Should().Be(HttpStatusCode.OK, $"{profil} {cle}");
            var corps = await r.Content.ReadFromJsonAsync<JsonElement>();
            if (corps.ValueKind == JsonValueKind.Object)
            {
                // Corps objet (SyntheseTempsDto) : pas de projetId, les lignes phases/taches portent un id.
                var lignes = corps.GetProperty("phases").EnumerateArray().Concat(corps.GetProperty("taches").EnumerateArray()).Select(l => l.GetProperty("id").GetGuid());
                lignes.Should().NotIntersectWith(deP, $"{profil} {cle}");
                continue;
            }

            var elements = corps.EnumerateArray().ToList();
            elements.Where(e => e.GetProperty("projetId").GetGuid() != sien).Should().BeEmpty($"{profil} {cle}");
            // L'historique est identifié par un bigint : seuls les ids Guid sont comparés aux sous-ressources de P.
            elements.Select(e => e.GetProperty("id")).Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetGuid()).Should().NotIntersectWith(deP, $"{profil} {cle}");
        }
    }

    [Fact]
    public async Task Profils_du_perimetre_de_P_le_voient_avec_ses_sous_ressources()
    {
        // Garde contre une suite qui passerait à vide : P et ses sous-ressources existent et sont visibles de son périmètre.
        foreach (var profil in new[] { "dir", "chefV", "chefS", "a1" })
        {
            (await Client(profil).GetAsync($"/api/projets/{Id("P")}")).StatusCode.Should().Be(HttpStatusCode.OK, profil);
        }

        var chef = Client("chefS");
        (await chef.GetFromJsonAsync<List<AffectationDto>>($"/api/projets/{Id("P")}/affectations"))!.Select(a => a.Id).Should().Contain([Id("aff1"), Id("aff2")]);
        (await chef.GetFromJsonAsync<List<MembreProjetDto>>($"/api/projets/{Id("P")}/membres"))!.Select(m => m.Id).Should().Contain(Id("mbr"));
        (await chef.GetFromJsonAsync<List<HistoriqueProjetDto>>($"/api/projets/{Id("P")}/historique"))!.Should().NotBeEmpty().And.OnlyContain(h => h.ProjetId == Id("P"));
        (await chef.GetFromJsonAsync<List<JalonDto>>($"/api/projets/{Id("P")}/jalons"))!.Select(j => j.Id).Should().Equal(Id("jal"));
        (await chef.GetFromJsonAsync<List<ElementRaidDto>>($"/api/projets/{Id("P")}/raid"))!.Select(e => e.Id).Should().Equal(Id("raid"));

        (await ListerProjetsAsync("dir")).Should().BeEquivalentTo([Id("P"), Id("Qv2"), Id("Qs2"), Id("R")]);
        (await ListerProjetsAsync("a1")).Should().BeEquivalentTo([Id("P")]);
        (await ListerProjetsAsync("dir", $"&entiteId={Id("V1")}")).Should().BeEquivalentTo([Id("P"), Id("Qs2"), Id("R")]);
        (await ListerProjetsAsync("dir", "&statut=EnAffectation")).Should().BeEquivalentTo([Id("Qv2")]);
    }

    [Fact]
    public async Task Capacites_403_pour_un_projet_visible_404_d_abord_sinon()
    {
        // Visible mais sans la capacité : 403 (a1 membre de P n'affecte pas, ne gère pas l'équipe, ne crée pas).
        var a1 = Client("a1");
        (await a1.PostAsJsonAsync($"/api/projets/{Id("P")}/affectations", new AffecterProjetDto(Id("V1")))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await a1.PostAsync($"/api/projets/{Id("P")}/affectations/{Id("aff2")}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await a1.PostAsJsonAsync($"/api/projets/{Id("P")}/membres", new AjouterMembreDto(Id("agt")))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await a1.PostAsJsonAsync("/api/projets", new CreerProjetDto("Non", Id("DEV")))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client("agt").PostAsJsonAsync("/api/projets", Cas["POST api/projets"].Corps(this))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Le même refus de capacité sur un projet invisible reste un 404 (agt n'a aucune capacité).
        (await Client("agt").PostAsJsonAsync($"/api/projets/{Id("P")}/membres", new AjouterMembreDto(Id("agt")))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Sans authentification : 401, sans interroger le périmètre.
        (await _f.CreateClient().GetAsync($"/api/projets/{Id("P")}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Referentiel_types_projet_lecture_authentifiee_ecriture_administration()
    {
        var agt = Client("agt");
        var ids = new Dictionary<string, string> { ["{id:guid}"] = Id("DEV").ToString(), ["{modeleId:guid}"] = Id("modele").ToString() };
        foreach (var cle in Cas.Where(c => c.Value.Genre == Genre.Referentiel).Select(c => c.Key))
        {
            var url = ids.Aggregate(cle[(cle.IndexOf(' ', StringComparison.Ordinal) + 1)..], (u, kv) => u.Replace(kv.Key, kv.Value, StringComparison.Ordinal));
            var attendu = cle.StartsWith("GET", StringComparison.Ordinal) ? HttpStatusCode.OK : HttpStatusCode.Forbidden;
            (await EnvoyerAsync("agt", cle, "/" + url)).StatusCode.Should().Be(attendu, cle);
        }

        (await _f.CreateClient().GetAsync("/api/projets/types-projet")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await agt.GetAsync("/api/projets/types-projet")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
