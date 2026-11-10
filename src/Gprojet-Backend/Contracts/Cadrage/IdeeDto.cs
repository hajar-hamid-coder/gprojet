namespace Gprojet.Backend.Contracts.Cadrage;

public sealed record IdeeDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    string Titre,
    string? Contexte,
    string? Problematique,
    string? Objectifs,
    string? Beneficiaires,
    string? ContraintesReglementaires,
    StatutDeIdee Statut,
    short? Valeur,
    short? Effort,
    string? Auteur,
    int? Reach = null,
    decimal? Impact = null,
    decimal? Confiance = null)
{
    /// <summary>Numéro lisible par projet : IDE-001.</summary>
    public string Code => $"IDE-{Numero:D3}";
}
