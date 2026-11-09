namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Environnement d'un projet ; <see cref="ResponsableLibelle"/> (« Prénom Nom ») n'est renseigné que dans la liste, comme <see cref="Etat"/> (version déployée et santé).</summary>
public sealed record EnvironnementDto(
    Guid Id,
    Guid ProjetId,
    TypeDeEnvironnement TypeEnvironnement,
    string Nom,
    string? Url,
    string? Serveurs,
    Guid? ResponsableId,
    uint Version,
    string? ResponsableLibelle = null,
    EtatEnvironnementDto? Etat = null);
