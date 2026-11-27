using Gprojet.Backend.Common.Webhooks;

namespace Gprojet.Backend.Infrastructure.Webhooks;

/// <summary>Envoie les livraisons de la file, avec 3 essais (attente 1 s puis 5 s) ; un échec définitif est déjà journalisé par <see cref="IEnvoiWebhook"/>.</summary>
public sealed class DiffuseurWebhooks(FileWebhooks file, IServiceScopeFactory scopes) : BackgroundService
{
    private static readonly TimeSpan[] Attentes = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var livraison in file.LireAsync(stoppingToken))
        {
            // shortcut: livraisons séquentielles (un destinataire lent retarde les autres, borné par 3 x 5 s) ; passer à un envoi parallèle si le volume l'exige.
            for (var essai = 0; ; essai++)
            {
                await using var scope = scopes.CreateAsyncScope();
                if (await scope.ServiceProvider.GetRequiredService<IEnvoiWebhook>().EnvoyerAsync(livraison, stoppingToken) || essai >= Attentes.Length)
                {
                    break;
                }

                await Task.Delay(Attentes[essai], stoppingToken);
            }
        }
    }
}
