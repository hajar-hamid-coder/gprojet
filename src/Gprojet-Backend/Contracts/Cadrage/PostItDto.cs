namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>
/// Post-it. <see cref="Auteur"/> est nul tant que la session est anonyme (jamais renvoyé aux autres participants) ; <see cref="EstMien"/> et
/// <see cref="AVote"/> concernent l'appelant (faux dans un événement diffusé).
/// </summary>
public sealed record PostItDto(
    Guid Id,
    Guid SessionId,
    string Libelle,
    string? Groupe,
    decimal PositionX,
    decimal PositionY,
    string? Auteur = null,
    bool EstMien = false,
    int NbVotes = 0,
    bool AVote = false,
    string? ExigenceCode = null);
