namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Création d'une baseline : seul le libellé est saisi, le contenu est la photo du planning au moment de l'appel.</summary>
public sealed record SaisieBaselineDto(string Libelle);
