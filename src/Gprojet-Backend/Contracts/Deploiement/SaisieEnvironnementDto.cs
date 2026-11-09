namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Création ou modification d'un environnement. <see cref="Url"/> : http(s) sans identifiants ; aucun secret ne se saisit ici.</summary>
public sealed record SaisieEnvironnementDto(
    TypeDeEnvironnement TypeEnvironnement,
    string Nom,
    string? Url = null,
    string? Serveurs = null,
    Guid? ResponsableId = null);
