using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public sealed class DelegationService(IDelegationRepository delegations, IHorloge horloge) : IDelegationService
{
    public Delegation Creer(Guid delegantId, EntiteOrganisationnelle entite, Agent delegataire, DateOnly debut, DateOnly fin, string? motif, bool peutCreerProjet, bool peutAffecter, bool peutValider)
    {
        if (!entite.Actif || entite.ResponsableId != delegantId)
        {
            throw new AccesRefuseException("Seul le responsable de l'entité peut déléguer.");
        }

        if (delegataire.Id == delegantId || !delegataire.Actif)
        {
            throw new RequeteInvalideException("Le délégataire doit être un agent actif, différent du délégant.");
        }

        if (fin < horloge.Aujourdhui)
        {
            throw new RequeteInvalideException("La période de délégation est déjà échue.");
        }

        var delegation = new Delegation
        {
            DelegantId = delegantId,
            DelegataireId = delegataire.Id,
            EntiteId = entite.Id,
            DateDebut = debut,
            DateFin = fin,
            Motif = motif,
            PeutCreerProjet = peutCreerProjet,
            PeutAffecter = peutAffecter,
            PeutValider = peutValider,
        };
        delegations.Ajouter(delegation);
        return delegation;
    }

    public void Revoquer(Delegation delegation, Guid agentId)
    {
        if (delegation.DelegantId != agentId)
        {
            throw new AccesRefuseException("Seul le délégant peut révoquer la délégation.");
        }

        delegations.Supprimer(delegation);
    }
}
