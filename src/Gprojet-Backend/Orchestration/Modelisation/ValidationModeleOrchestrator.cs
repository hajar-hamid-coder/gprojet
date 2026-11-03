using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Modelisation.Evenements;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Circuit de validation d'un modèle (soumission, validation, refus, gel, réouverture) et notification des valideurs / du chef de projet.</summary>
public sealed class ValidationModeleOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IModeleValidationService service,
    IValidator<TransitionModeleDto> validateur,
    IPublicateurEvenements evenements)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<EtatValidationModeleDto> EtatAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        var etat = await service.EtatAsync(await LireProjetPourSuiviAsync(projetId, ct), ActeurId, Aujourdhui, ct);
        return new EtatValidationModeleDto(etat.PeutSoumettre, etat.PeutDecider);
    }

    public async Task<ModeleDto> TransitionnerAsync(Guid projetId, Guid modeleId, TransitionModeleDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var cible = Enum.Parse<StatutModeleDomaine>(dto.Cible.ToString());
        IReadOnlyList<Guid> valideurs = [];
        var modele = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            valideurs = await service.TransitionnerAsync(c, cible, dto.Motif, t);
            return c.ModeleRequis;
        }, ct);
        IEvenementDomaine evenement = cible == StatutModeleDomaine.EnValidation
            ? new ValidationModeleDemandee(projetId, modeleId, valideurs, ActeurId)
            : new StatutModeleDecide(projetId, modeleId, cible, dto.Motif?.Trim(), ActeurId);
        await evenements.PublierAsync(evenement, ct);
        return ModelisationMapper.VersDto(modele);
    }
}
