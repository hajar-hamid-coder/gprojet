using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Tests.Integration;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

public sealed class RegleOrganigrammeTests
{
    [Theory]
    [InlineData(NiveauOrganigramme.Direction, null, true)]
    [InlineData(NiveauOrganigramme.Direction, NiveauOrganigramme.Direction, false)]
    [InlineData(NiveauOrganigramme.Division, NiveauOrganigramme.Direction, true)]
    [InlineData(NiveauOrganigramme.Division, null, false)]
    [InlineData(NiveauOrganigramme.Service, NiveauOrganigramme.Division, true)]
    [InlineData(NiveauOrganigramme.Service, NiveauOrganigramme.Direction, false)]
    public void Verifier_applique_la_hierarchie(NiveauOrganigramme niveau, NiveauOrganigramme? parent, bool coherent) =>
        (RegleOrganigramme.Verifier(niveau, parent) is null).Should().Be(coherent);

    // Le service garde sa propre règle sur les entités (il ne voit pas Contracts) : les deux doivent rester alignées.
    [Theory]
    [InlineData(NiveauEntite.Direction)]
    [InlineData(NiveauEntite.Division)]
    [InlineData(NiveauEntite.Service)]
    public async Task Le_service_et_la_regle_partagee_acceptent_et_refusent_les_memes_parents(NiveauEntite niveau)
    {
        var service = new OrganigrammeService(new DepotEntitesFactice(), new UtilisateurFactice());
        foreach (var niveauParent in new NiveauEntite?[] { null, NiveauEntite.Direction, NiveauEntite.Division, NiveauEntite.Service })
        {
            var parent = niveauParent is { } n ? new EntiteOrganisationnelle { Niveau = n, Chemin = "a", Actif = true } : null;
            var partage = RegleOrganigramme.Verifier(
                EntiteOrganisationnelleMapper.VersContrat(niveau),
                niveauParent is { } p ? EntiteOrganisationnelleMapper.VersContrat(p) : null);

            var act = () => service.CreerAsync("C", "L", null, niveau, parent);
            if (partage is null)
            {
                await act.Should().NotThrowAsync();
            }
            else
            {
                (await act.Should().ThrowAsync<RequeteInvalideException>()).WithMessage(partage);
            }
        }
    }
}
