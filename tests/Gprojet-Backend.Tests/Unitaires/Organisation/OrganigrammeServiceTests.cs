using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Tests.Integration;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

public sealed class OrganigrammeServiceTests
{
    private readonly DepotEntitesFactice _depot = new();
    private readonly OrganigrammeService _service;
    private readonly EntiteOrganisationnelle _direction;
    private readonly EntiteOrganisationnelle _division;
    private readonly EntiteOrganisationnelle _serviceA;

    public OrganigrammeServiceTests()
    {
        _service = new OrganigrammeService(_depot, new UtilisateurFactice());
        _direction = Ajouter("DIR", NiveauEntite.Direction, null);
        _division = Ajouter("DIV", NiveauEntite.Division, _direction);
        _serviceA = Ajouter("SRV", NiveauEntite.Service, _division);
    }

    private EntiteOrganisationnelle Ajouter(string code, NiveauEntite niveau, EntiteOrganisationnelle? parent)
    {
        var e = new EntiteOrganisationnelle { Code = code, Libelle = code, Niveau = niveau, ParentId = parent?.Id };
        e.Chemin = parent is null ? e.Id.ToString("N") : $"{parent.Chemin}.{e.Id:N}";
        _depot.Entites.Add(e);
        return e;
    }

    [Fact]
    public async Task Creer_calcule_le_chemin_sous_le_parent()
    {
        var cree = await _service.CreerAsync("NEW", "Nouveau", null, NiveauEntite.Service, _division);

        cree.Chemin.Should().Be($"{_division.Chemin}.{cree.Id:N}");
        cree.ParentId.Should().Be(_division.Id);
    }

    [Theory]
    [InlineData(NiveauEntite.Service, "DIR")] // service sous une direction
    [InlineData(NiveauEntite.Division, "SRV")] // division sous un service
    [InlineData(NiveauEntite.Direction, "DIR")] // direction avec parent
    [InlineData(NiveauEntite.Service, null)] // service sans parent
    public async Task Creer_refuse_un_niveau_incoherent_avec_le_parent(NiveauEntite niveau, string? codeParent)
    {
        var parent = codeParent is null ? null : _depot.Entites.Single(e => e.Code == codeParent);

        var act = () => _service.CreerAsync("NEW", "Nouveau", null, niveau, parent);

        await act.Should().ThrowAsync<RequeteInvalideException>();
    }

    [Fact]
    public async Task Creer_refuse_un_code_deja_utilise()
    {
        var act = () => _service.CreerAsync("SRV", "Doublon", null, NiveauEntite.Service, _division);

        await act.Should().ThrowAsync<ConflitException>();
    }

    [Fact]
    public async Task Deplacer_recalcule_le_chemin_et_le_sous_arbre()
    {
        var autre = Ajouter("DIV2", NiveauEntite.Division, _direction);
        var ancien = _serviceA.Chemin;

        await _service.DeplacerAsync(_serviceA, autre);

        _serviceA.ParentId.Should().Be(autre.Id);
        _serviceA.Chemin.Should().Be($"{autre.Chemin}.{_serviceA.Id:N}");
        _depot.Deplacements.Should().ContainSingle().Which.Should().Be((ancien, _serviceA.Chemin));
    }

    [Fact]
    public async Task Deplacer_refuse_un_niveau_incoherent()
    {
        var act = () => _service.DeplacerAsync(_serviceA, _direction);

        await act.Should().ThrowAsync<RequeteInvalideException>();
    }

    [Fact]
    public async Task Deplacer_refuse_de_passer_sous_son_propre_sous_arbre()
    {
        var sousDivision = Ajouter("DIV-X", NiveauEntite.Division, _direction);
        var act = () => _service.DeplacerAsync(_direction, sousDivision); // direction : niveau déjà refusé ; vérifie le cycle sur une division

        await act.Should().ThrowAsync<RequeteInvalideException>();
        var cycle = () => _service.DeplacerAsync(_division, _division);
        await cycle.Should().ThrowAsync<RequeteInvalideException>();
    }

    [Fact]
    public async Task Nommer_refuse_un_agent_qui_dirige_deja_une_autre_entite()
    {
        var agent = new Agent { EntiteId = _serviceA.Id, Entite = _serviceA };
        _depot.Agents.Add(agent);
        _serviceA.ResponsableId = agent.Id;

        var act = () => _service.NommerResponsableAsync(_division, agent.Id);

        await act.Should().ThrowAsync<ConflitException>();
    }

    [Fact]
    public async Task Nommer_accepte_un_agent_de_l_entite_et_refuse_un_agent_etranger()
    {
        var interne = new Agent { EntiteId = _serviceA.Id, Entite = _serviceA };
        var etranger = new Agent { EntiteId = _direction.Id, Entite = _direction };
        _depot.Agents.AddRange(interne, etranger);

        await _service.NommerResponsableAsync(_serviceA, interne.Id);
        _serviceA.ResponsableId.Should().Be(interne.Id);

        var act = () => _service.NommerResponsableAsync(_division, etranger.Id);
        await act.Should().ThrowAsync<RequeteInvalideException>("l'agent de la direction n'est pas dans la division");
    }

    [Fact]
    public async Task Desactiver_refuse_s_il_reste_une_sous_entite_active_ou_un_agent()
    {
        var act = () => _service.DesactiverAsync(_division);
        await act.Should().ThrowAsync<ConflitException>();

        _serviceA.Actif = false;
        _depot.Agents.Add(new Agent { EntiteId = _division.Id, Entite = _division });
        await act.Should().ThrowAsync<ConflitException>();
    }

    [Fact]
    public async Task Desactiver_libere_le_responsable()
    {
        var agent = new Agent { EntiteId = _serviceA.Id, Entite = _serviceA };
        _serviceA.ResponsableId = agent.Id;

        await _service.DesactiverAsync(_serviceA);

        _serviceA.Actif.Should().BeFalse();
        _serviceA.ResponsableId.Should().BeNull();
    }
}
