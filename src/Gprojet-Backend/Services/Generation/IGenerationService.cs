using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

public interface IGenerationService
{
    /// <summary>
    /// Génère le code d'un modèle chargé en entier, en lecture seule (quel que soit son statut) : contrôle de cohérence (une ERREUR bloque),
    /// templates résolus (projet &gt; global &gt; embarqué), correspondances de types, puis rendu par le moteur.
    /// </summary>
    Task<ResultatGeneration> GenererAsync(ModeleDomaine complet, CancellationToken ct = default);
}
