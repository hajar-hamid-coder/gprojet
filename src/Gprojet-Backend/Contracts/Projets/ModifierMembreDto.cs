namespace Gprojet.Backend.Contracts.Projets;

/// <summary><see cref="RoleProjet"/> vide = inchangé ; le rôle du chef de projet ne se change qu'en en désignant un autre.</summary>
public sealed record ModifierMembreDto(
    decimal QuotaPct,
    DateOnly? DateDebut = null,
    DateOnly? DateFin = null,
    RoleDeProjet? RoleProjet = null);
