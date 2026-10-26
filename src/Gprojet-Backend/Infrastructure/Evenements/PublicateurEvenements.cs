using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Infrastructure.Evenements;

/// <summary>
/// Publication en mémoire, sans outbox (H-074). La transaction est déjà validée : l'échec d'un gestionnaire est journalisé
/// sans faire échouer la requête ni priver les gestionnaires suivants de l'événement.
/// </summary>
public sealed partial class PublicateurEvenements(IEnumerable<IGestionnaireEvenement> gestionnaires, ILogger<PublicateurEvenements> journal) : IPublicateurEvenements
{
    public async Task PublierAsync(IEvenementDomaine evenement, CancellationToken ct = default)
    {
        foreach (var gestionnaire in gestionnaires)
        {
            try
            {
                await gestionnaire.TraiterAsync(evenement, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Echec(journal, ex, gestionnaire.GetType().Name, evenement.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Le gestionnaire {Gestionnaire} a échoué sur l'événement {Evenement}.")]
    private static partial void Echec(ILogger journal, Exception ex, string gestionnaire, string evenement);
}
