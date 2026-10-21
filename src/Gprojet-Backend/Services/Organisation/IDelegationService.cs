using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>Règles des délégations : seul le responsable actuel de l'entité délègue ; la révocation est une suppression logique.</summary>
public interface IDelegationService
{
    /// <exception cref="Common.AccesRefuseException">Le délégant n'est pas le responsable de l'entité.</exception>
    /// <exception cref="Common.RequeteInvalideException">Entité inactive, délégataire inactif ou identique au délégant, période échue.</exception>
    Delegation Creer(Guid delegantId, EntiteOrganisationnelle entite, Agent delegataire, DateOnly debut, DateOnly fin, string? motif, bool peutCreerProjet, bool peutAffecter, bool peutValider);

    /// <exception cref="Common.AccesRefuseException">Seul le délégant révoque.</exception>
    void Revoquer(Delegation delegation, Guid agentId);
}
