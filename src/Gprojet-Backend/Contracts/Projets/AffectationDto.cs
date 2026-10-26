using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>
/// Maillon de la chaîne d'affectation d'un projet. <see cref="PrecedenteId"/> désigne l'affectation acceptée qui a amené le
/// projet à l'entité source ; <see cref="EstActive"/> marque le maillon courant (au plus un par projet).
/// Les libellés « Prénom Nom » des agents ne sont renseignés que par la chaîne d'une affectation (frise).
/// </summary>
public sealed record AffectationDto(
    Guid Id,
    Guid ProjetId,
    Guid? PrecedenteId,
    Guid EntiteSourceId,
    string EntiteSourceLibelle,
    Guid EntiteCibleId,
    string EntiteCibleLibelle,
    NiveauOrganigramme NiveauCible,
    StatutDAffectation Statut,
    string? Instructions,
    DateOnly? EcheanceSouhaitee,
    decimal? ChargePrevueJh,
    Guid AffecteParId,
    DateTimeOffset DateAffectation,
    Guid? ReponduParId,
    DateTimeOffset? DateReponse,
    string? MotifReponse,
    bool EstActive,
    string? AffecteParLibelle = null,
    string? ReponduParLibelle = null);
