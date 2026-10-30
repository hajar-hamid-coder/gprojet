using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Pièces jointes sur pg-test (P9-T02) : 413, 400, empreinte SHA-256, anti path traversal, téléchargement et suppression par le périmètre.
/// D1 (chef dir, a1 membre) porte le projet ; D2 (chef hors) est hors périmètre. Stockage dans un dossier temporaire nettoyé.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class PiecesJointesApiTests(PgTestFixture pg) : IDisposable
{
    private const int TailleMax = 2048;

    private readonly string _dossier = Path.Combine(Path.GetTempPath(), "gp-pj-" + Guid.NewGuid().ToString("N"));

    private sealed record Monde(string Sfx, Guid Projet, Guid Phase);

    public void Dispose()
    {
        if (Directory.Exists(_dossier))
        {
            Directory.Delete(_dossier, true);
        }
    }

    private async Task<Monde> SemerAsync()
    {
        var (d1, d2, dir, hors, type, projet, phase) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var s = Guid.NewGuid().ToString("N")[..8];
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PJ-{s}', 'Projet pièces jointes', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Phase', 1);
            """, c).ExecuteNonQueryAsync();
        return new Monde(s, projet, phase);
    }

    private WebApplicationFactory<Program> Fabrique() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        b.UseSetting("PiecesJointes:Dossier", _dossier);
        b.UseSetting("PiecesJointes:TailleMaxOctets", TailleMax.ToString(System.Globalization.CultureInfo.InvariantCulture));
    });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    private static Task<HttpResponseMessage> TeleverserAsync(HttpClient c, string type, Guid cible, string nom, byte[] contenu)
    {
        var corps = new MultipartFormDataContent { { new ByteArrayContent(contenu), "fichier", nom } };
        return c.PostAsync($"/api/pieces-jointes?typeCible={type}&cibleId={cible}", corps);
    }

    private IEnumerable<string> FichiersStockes() =>
        Directory.Exists(_dossier) ? Directory.EnumerateFiles(_dossier, "*", SearchOption.AllDirectories) : [];

    [Fact]
    public async Task Fichier_au_dela_de_la_taille_max_donne_413_sans_rien_laisser_sur_disque()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var dir = Client(f, "dir" + m.Sfx);

        (await TeleverserAsync(dir, "Projet", m.Projet, "gros.pdf", new byte[TailleMax + 1])).StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        FichiersStockes().Should().BeEmpty();
        (await TeleverserAsync(dir, "Projet", m.Projet, "juste.pdf", new byte[TailleMax])).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Extension_interdite_ou_absente_donne_400()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var dir = Client(f, "dir" + m.Sfx);

        foreach (var nom in new[] { "virus.exe", "script.ps1", "sans_extension", "double.pdf.exe" })
        {
            (await TeleverserAsync(dir, "Projet", m.Projet, nom, [1, 2, 3])).StatusCode.Should().Be(HttpStatusCode.BadRequest, nom);
        }

        FichiersStockes().Should().BeEmpty();
    }

    [Fact]
    public async Task L_empreinte_stockee_correspond_au_fichier_et_le_nom_d_origine_n_est_pas_un_chemin()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var dir = Client(f, "dir" + m.Sfx);
        var contenu = RandomNumberGenerator.GetBytes(1500);

        var r = await TeleverserAsync(dir, "Phase", m.Phase, "..\\..\\evil/../rapport.PDF", contenu);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var piece = (await r.Content.ReadFromJsonAsync<PieceJointeDto>())!;

        var attendu = Convert.ToHexStringLower(SHA256.HashData(contenu));
        piece.EmpreinteSha256.Should().Be(attendu);
        piece.NomFichier.Should().Be("rapport.PDF");
        piece.TailleOctets.Should().Be(contenu.Length);
        piece.TypeCible.Should().Be("PHASE");

        // Colonne en base, fichier sur disque (nom généré, sous la racine) et contenu relu identiques.
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var chemin = (string)(await new NpgsqlCommand($"SELECT chemin_stockage || '|' || empreinte_sha256 FROM commun.piece_jointe WHERE id = '{piece.Id}'", c).ExecuteScalarAsync())!;
        var (cheminStocke, empreinteBase) = (chemin.Split('|')[0], chemin.Split('|')[1]);
        empreinteBase.Should().Be(attendu);
        cheminStocke.Should().NotContain("evil").And.NotContain("rapport").And.NotContain("..");
        var fichier = FichiersStockes().Should().ContainSingle().Subject;
        Path.GetFullPath(fichier).Should().StartWith(Path.GetFullPath(_dossier));
        Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(fichier))).Should().Be(attendu);
    }

    [Fact]
    public async Task Telechargement_et_liste_hors_perimetre_donnent_404_et_les_en_tetes_sont_sures()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var dir = Client(f, "dir" + m.Sfx);
        var hors = Client(f, "hors" + m.Sfx);
        var contenu = RandomNumberGenerator.GetBytes(300);

        // Hors périmètre : téléverser, lister, télécharger, supprimer = 404, jamais 403.
        (await TeleverserAsync(hors, "Projet", m.Projet, "x.pdf", contenu)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.GetAsync($"/api/pieces-jointes?typeCible=Projet&cibleId={m.Projet}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var piece = (await (await TeleverserAsync(dir, "Projet", m.Projet, "note.txt", contenu)).Content.ReadFromJsonAsync<PieceJointeDto>())!;
        (await hors.GetAsync($"/api/pieces-jointes/{piece.Id}/contenu")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.DeleteAsync($"/api/pieces-jointes/{piece.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await dir.GetAsync($"/api/pieces-jointes/{Guid.CreateVersion7()}/contenu")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var ok = await dir.GetAsync($"/api/pieces-jointes/{piece.Id}/contenu");
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ok.Content.ReadAsByteArrayAsync()).Should().Equal(contenu);
        ok.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        ok.Content.Headers.ContentDisposition.FileName.Should().Be("note.txt");
        ok.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");

        (await dir.GetFromJsonAsync<List<PieceJointeDto>>($"/api/pieces-jointes?typeCible=Projet&cibleId={m.Projet}"))!.Select(p => p.Id).Should().Equal(piece.Id);

        // Suppression logique : la pièce disparaît de la liste et du téléchargement, la ligne reste en base.
        (await dir.DeleteAsync($"/api/pieces-jointes/{piece.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await dir.GetAsync($"/api/pieces-jointes/{piece.Id}/contenu")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        ((bool)(await new NpgsqlCommand($"SELECT est_supprime FROM commun.piece_jointe WHERE id = '{piece.Id}'", c).ExecuteScalarAsync())!).Should().BeTrue();
    }
}
