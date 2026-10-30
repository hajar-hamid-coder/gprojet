using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Audit;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Frise d'historique d'un élément (absent ou hors périmètre = IntrouvableException, 404) et vérification de la chaîne d'empreintes.</summary>
public interface IHistoriqueService
{
    Task<IReadOnlyList<IHistoriqueRepository.Lu>> FriseAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default);

    Task<ResultatVerificationChaine> VerifierChaineAsync(CancellationToken ct = default);
}
