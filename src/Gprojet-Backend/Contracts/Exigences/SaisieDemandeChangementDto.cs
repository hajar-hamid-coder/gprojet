namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Demande de changement ; <c>TitrePropose</c> / <c>DescriptionProposee</c> (null = inchangé) alimentent la nouvelle version si la demande est acceptée.</summary>
public sealed record SaisieDemandeChangementDto(
    string Titre,
    string Description,
    Guid? ExigenceId = null,
    string? TitrePropose = null,
    string? DescriptionProposee = null);
