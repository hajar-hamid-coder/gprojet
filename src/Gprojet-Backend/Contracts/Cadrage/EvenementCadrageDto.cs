namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>
/// Message unique diffusé aux participants d'une session. Ne porte que des DTO sûrs : jamais l'auteur d'un post-it en mode anonyme, jamais
/// l'identité d'un votant (seulement le total).
/// </summary>
public sealed record EvenementCadrageDto(string Type, Guid SessionId, PostItDto? PostIt = null, Guid? PostItId = null, int? NbVotes = null, SessionAtelierDto? Session = null);
