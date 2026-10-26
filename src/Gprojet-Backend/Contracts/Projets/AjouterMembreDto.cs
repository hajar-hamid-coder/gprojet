namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Ajout d'un membre ou d'un observateur ; le chef de projet se désigne parmi les membres (<see cref="DesignerChefProjetDto"/>).</summary>
public sealed record AjouterMembreDto(
    Guid AgentId,
    RoleDeProjet RoleProjet = RoleDeProjet.Membre,
    decimal QuotaPct = 100m,
    DateOnly? DateDebut = null,
    DateOnly? DateFin = null);
