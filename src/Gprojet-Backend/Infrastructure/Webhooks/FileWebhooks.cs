using System.Threading.Channels;
using Gprojet.Backend.Common.Webhooks;

namespace Gprojet.Backend.Infrastructure.Webhooks;

/// <summary>File bornée (1000) : au-delà, la plus ancienne livraison est abandonnée plutôt que de bloquer une requête ou de saturer la mémoire.</summary>
public sealed class FileWebhooks : IFileWebhooks
{
    private readonly Channel<LivraisonWebhook> _canal = Channel.CreateBounded<LivraisonWebhook>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public void Enfiler(LivraisonWebhook livraison) => _canal.Writer.TryWrite(livraison);

    public IAsyncEnumerable<LivraisonWebhook> LireAsync(CancellationToken ct) => _canal.Reader.ReadAllAsync(ct);
}
