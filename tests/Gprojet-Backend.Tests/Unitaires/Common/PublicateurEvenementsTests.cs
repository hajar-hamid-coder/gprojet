using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Infrastructure.Evenements;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gprojet.Backend.Tests.Unitaires.Common;

public sealed class PublicateurEvenementsTests
{
    private sealed record Evenement : IEvenementDomaine;

    private sealed class Gestionnaire(bool echoue) : IGestionnaireEvenement
    {
        public List<IEvenementDomaine> Recus { get; } = [];

        public Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default)
        {
            Recus.Add(evenement);
            return echoue ? throw new InvalidOperationException("panne") : Task.CompletedTask;
        }
    }

    [Fact]
    public async Task L_echec_d_un_gestionnaire_ne_prive_pas_les_suivants_et_ne_remonte_pas()
    {
        var enPanne = new Gestionnaire(echoue: true);
        var sain = new Gestionnaire(echoue: false);
        var evenement = new Evenement();

        await new PublicateurEvenements([enPanne, sain], NullLogger<PublicateurEvenements>.Instance).PublierAsync(evenement);

        enPanne.Recus.Should().ContainSingle();
        sain.Recus.Should().Equal(evenement);
    }

    [Fact]
    public async Task L_annulation_remonte()
    {
        var annule = new Gestionnaire(echoue: false);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var annuleur = new Annuleur();

        var act = () => new PublicateurEvenements([annuleur, annule], NullLogger<PublicateurEvenements>.Instance).PublierAsync(new Evenement(), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        annule.Recus.Should().BeEmpty();
    }

    private sealed class Annuleur : IGestionnaireEvenement
    {
        public Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default) => Task.FromCanceled(ct);
    }
}
