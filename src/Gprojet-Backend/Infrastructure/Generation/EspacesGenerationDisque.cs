using System.Globalization;
using Gprojet.Backend.Common;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Generation;

/// <summary>Un dossier par projet et par modèle sous l'espace de travail : noms formés des seuls identifiants (format N, déjà assainis).</summary>
public sealed class EspacesGenerationDisque(IOptions<GenerationOptions> options) : IEspacesGeneration
{
    public IDossierCible Dossier(Guid projetId, Guid modeleId) =>
        new DossierCibleDisque(Path.Combine(options.Value.EspaceTravailEffectif, projetId.ToString("N", CultureInfo.InvariantCulture),
            modeleId.ToString("N", CultureInfo.InvariantCulture)));
}
