namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>État d'une page à un numéro de version.</summary>
public sealed record VersionPageWikiDto(int Numero, string Titre, string Contenu, string? Commentaire, Guid? AuteurId, DateTimeOffset CreeLe);
