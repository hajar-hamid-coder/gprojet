namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Création ou modification d'un écran (le numéro ECR-nnn est attribué par le serveur).</summary>
public sealed record SaisieEcranDto(
    string Nom,
    TypeDeEcran TypeEcran = TypeDeEcran.Formulaire,
    StatutDeEcran Statut = StatutDeEcran.Brouillon,
    string? ModuleFonctionnel = null,
    string? Description = null,
    string? ProfilsAutorises = null,
    Guid? EntiteId = null);
