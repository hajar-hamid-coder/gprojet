namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Réponse de création : <see cref="Valeur"/> n'est affichée qu'une fois, seule son empreinte est conservée.</summary>
public sealed record JetonCreeDto(JetonDto Jeton, string Valeur);
