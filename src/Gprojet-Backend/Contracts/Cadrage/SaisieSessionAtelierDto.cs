namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Création d'une session. Le mode anonyme se choisit à la création et ne change plus (aucune bascule en cours d'atelier).</summary>
public sealed record SaisieSessionAtelierDto(string Titre, TypeDAtelier TypeAtelier = TypeDAtelier.Libre, bool EstAnonyme = false);
