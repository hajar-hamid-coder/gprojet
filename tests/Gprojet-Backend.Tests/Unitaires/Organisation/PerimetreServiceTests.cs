using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Tests.Integration;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

public sealed class PerimetreServiceTests
{
    private static readonly DateOnly Jour = new(2026, 10, 16);

    private sealed class RepositoireFactice(EntiteOrganisationnelle? dirigee, params EntiteOrganisationnelle[] deleguees) : DepotEntitesFactice
    {
        public override Task<EntiteOrganisationnelle?> ObtenirDirigeeAsync(Guid agentId, CancellationToken ct = default) => Task.FromResult(dirigee);

        public override Task<IReadOnlyList<EntiteOrganisationnelle>> ListerDelegueesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EntiteOrganisationnelle>>(deleguees);
    }

    private static EntiteOrganisationnelle Entite(NiveauEntite niveau, string chemin) => new() { Code = chemin, Libelle = chemin, Niveau = niveau, Chemin = chemin };

    private static Task<Perimetre> CalculerAsync(IEntiteOrganisationnelleRepository repo) =>
        new PerimetreService(repo, new UtilisateurFactice(), new HorlogeFactice()).CalculerAsync(Guid.Empty, Jour);

    [Theory]
    [InlineData(NiveauEntite.Direction, RoleHierarchique.Directeur)]
    [InlineData(NiveauEntite.Division, RoleHierarchique.ChefDivision)]
    [InlineData(NiveauEntite.Service, RoleHierarchique.ChefService)]
    public async Task Le_role_est_deduit_du_niveau_de_l_entite_dirigee(NiveauEntite niveau, RoleHierarchique role)
    {
        var perimetre = await CalculerAsync(new RepositoireFactice(Entite(niveau, "a.b")));

        perimetre.Role.Should().Be(role);
        perimetre.Chemins.Should().Equal("a.b");
        perimetre.Date.Should().Be(Jour);
    }

    [Fact]
    public async Task Sans_entite_dirigee_ni_delegation_agent_sans_chemin()
    {
        var perimetre = await CalculerAsync(new RepositoireFactice(null));

        perimetre.Role.Should().Be(RoleHierarchique.Agent);
        perimetre.Chemins.Should().BeEmpty();
    }

    [Fact]
    public async Task La_delegation_ajoute_des_chemins_sans_changer_le_role()
    {
        var perimetre = await CalculerAsync(new RepositoireFactice(
            Entite(NiveauEntite.Service, "d.v.s"), Entite(NiveauEntite.Direction, "d"), Entite(NiveauEntite.Service, "d.v.s")));

        perimetre.Role.Should().Be(RoleHierarchique.ChefService);
        perimetre.Chemins.Should().Equal("d.v.s", "d");
    }

    [Fact]
    public async Task Agent_delegataire_reste_agent()
    {
        var perimetre = await CalculerAsync(new RepositoireFactice(null, Entite(NiveauEntite.Division, "d.v")));

        perimetre.Role.Should().Be(RoleHierarchique.Agent);
        perimetre.Chemins.Should().Equal("d.v");
    }
}
