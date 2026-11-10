namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Fiche d'idée. Le statut Convertie ne se saisit pas : il résulte de la conversion en exigence.</summary>
public sealed record SaisieIdeeDto(
    string Titre,
    string? Contexte = null,
    string? Problematique = null,
    string? Objectifs = null,
    string? Beneficiaires = null,
    string? ContraintesReglementaires = null,
    StatutDeIdee Statut = StatutDeIdee.Proposee,
    short? Valeur = null,
    short? Effort = null);
