namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>
/// Session d'atelier. Le minuteur est entièrement serveur : <see cref="MinuteurFinLe"/> et <see cref="MaintenantServeur"/> permettent au client
/// de décompter sans prendre sa propre horloge pour référence. <see cref="PeutEcrire"/> / <see cref="PeutAnimer"/> concernent l'appelant
/// (toujours faux dans un événement diffusé).
/// </summary>
public sealed record SessionAtelierDto(
    Guid Id,
    Guid ProjetId,
    string Titre,
    TypeDAtelier TypeAtelier,
    StatutDeSession Statut,
    Guid? AnimateurId,
    bool EstAnonyme,
    DateTimeOffset? DebutLe,
    DateTimeOffset? FinLe,
    short? DureeMinuteurMin,
    DateTimeOffset? MinuteurFinLe = null,
    DateTimeOffset MaintenantServeur = default,
    bool PeutEcrire = false,
    bool PeutAnimer = false);
