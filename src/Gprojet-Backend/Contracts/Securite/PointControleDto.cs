namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Point d'une checklist de sécurité (code du référentiel, verdict, vérificateur).</summary>
public sealed record PointControleDto(
    Guid Id,
    short Ordre,
    string Code,
    string Libelle,
    StatutDePointControle Statut,
    string? Commentaire,
    Guid? VerifieParId,
    DateTimeOffset? VerifieLe);
