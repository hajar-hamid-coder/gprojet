namespace Gprojet.Backend.Contracts.Planification;

/// <summary><see cref="Origine"/> : EXPLICITE (saisie), NOM (même code ou libellé), CATEGORIE (déduite du mot), DEFAUT (inconnu : statut initial).</summary>
public sealed record CorrespondanceStatutDto(string Source, string Nature, string Cible, string Origine);
