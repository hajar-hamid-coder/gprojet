using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Tests.Integration;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

public sealed class AgentServiceTests
{
    private readonly DepotAgentsFactice _agents = new();
    private readonly DepotEntitesFactice _entites = new();
    private readonly HorlogeFactice _horloge = new();
    private readonly AgentService _service;
    private readonly EntiteOrganisationnelle _a = new() { Code = "A", Libelle = "A", Chemin = "a" };
    private readonly EntiteOrganisationnelle _b = new() { Code = "B", Libelle = "B", Chemin = "b" };
    private readonly Agent _agent;

    public AgentServiceTests()
    {
        _service = new AgentService(_agents, _entites, _horloge);
        _agent = new Agent { Matricule = "M1", Nom = "N", Prenom = "P", Email = "p@x.ma", EntiteId = _a.Id, Entite = _a };
        _agents.Agents.Add(_agent);
        var ouvert = new Rattachement { AgentId = _agent.Id, Agent = _agent, EntiteId = _a.Id, DateDebut = _horloge.Aujourdhui.AddDays(-10) };
        _agent.Rattachements.Add(ouvert);
        _agents.Rattachements.Add(ouvert);
    }

    [Fact]
    public async Task Muter_cloture_la_veille_ouvre_le_nouveau_et_change_l_entite()
    {
        await _service.MuterAsync(_agent, _b, "Réorganisation");

        _agents.Rattachements.Should().HaveCount(2);
        _agents.Rattachements.Where(r => r.DateFin is null).Should().ContainSingle().Which.EntiteId.Should().Be(_b.Id);
        _agents.Rattachements.Single(r => r.EntiteId == _a.Id).DateFin.Should().Be(_horloge.Aujourdhui.AddDays(-1));
        _agent.EntiteId.Should().Be(_b.Id);
    }

    [Fact]
    public void Ouvrir_un_second_rattachement_est_refuse()
    {
        var act = () => _service.OuvrirRattachement(_agent, _b, null);

        act.Should().Throw<ConflitException>();
        _agents.Rattachements.Should().HaveCount(1);
    }

    [Fact]
    public async Task Muter_refuse_un_responsable_en_poste()
    {
        _entites.Entites.Add(new EntiteOrganisationnelle { Code = "A", Libelle = "A", Chemin = "a", ResponsableId = _agent.Id });

        var act = () => _service.MuterAsync(_agent, _b, null);

        await act.Should().ThrowAsync<ConflitException>();
        _agent.EntiteId.Should().Be(_a.Id);
    }

    [Fact]
    public async Task Muter_refuse_un_rattachement_date_d_aujourd_hui()
    {
        _agents.Rattachements[0].DateDebut = _horloge.Aujourdhui;

        var act = () => _service.MuterAsync(_agent, _b, null);

        await act.Should().ThrowAsync<ConflitException>();
    }

    [Fact]
    public async Task Muter_refuse_une_entite_inactive_ou_identique_et_un_agent_inactif()
    {
        _b.Actif = false;
        var inactive = () => _service.MuterAsync(_agent, _b, null);
        var identique = () => _service.MuterAsync(_agent, _a, null);
        _agent.Actif = false;
        var agentInactif = () => _service.MuterAsync(_agent, _a, null);

        await inactive.Should().ThrowAsync<RequeteInvalideException>();
        await identique.Should().ThrowAsync<RequeteInvalideException>();
        await agentInactif.Should().ThrowAsync<RequeteInvalideException>();
    }

    [Fact]
    public async Task Creer_refuse_un_matricule_ou_un_email_deja_utilise_sans_tenir_compte_de_la_casse()
    {
        var matricule = () => _service.CreerAsync("M1", "N", "P", "autre@x.ma", null, _a, null, 40m);
        var email = () => _service.CreerAsync("M2", "N", "P", "P@X.MA", null, _a, null, 40m);

        await matricule.Should().ThrowAsync<ConflitException>();
        await email.Should().ThrowAsync<ConflitException>();
    }

    [Fact]
    public async Task Creer_ouvre_le_premier_rattachement()
    {
        var cree = await _service.CreerAsync("M2", "N", "P", "m2@x.ma", null, _a, null, 40m);

        _agents.Rattachements.Should().Contain(r => r.AgentId == cree.Id && r.DateFin == null && r.EntiteId == _a.Id);
    }

    [Fact]
    public void Definir_competence_ajoute_puis_met_a_jour_le_niveau_et_retirer_est_404_si_absente()
    {
        var c = new Competence { Code = "C", Libelle = "C" };

        _service.DefinirCompetence(_agent, c, 2);
        _service.DefinirCompetence(_agent, c, 4);

        _agent.AgentCompetences.Should().ContainSingle().Which.Niveau.Should().Be(4);
        _service.RetirerCompetence(_agent, c.Id);
        _agent.AgentCompetences.Should().BeEmpty();
        var act = () => _service.RetirerCompetence(_agent, c.Id);
        act.Should().Throw<IntrouvableException>();
    }
}
