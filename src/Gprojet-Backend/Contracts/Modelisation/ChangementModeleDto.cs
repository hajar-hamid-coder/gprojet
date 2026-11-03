namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Une différence entre deux versions d'un modèle. <see cref="Chemin"/> = clés logiques (code de module, nom technique…) séparées par « / », jamais des
/// identifiants. Ajout / suppression : une ligne pour l'élément (ses descendants suivent) ; modification : une ligne par <see cref="Champ"/> changé,
/// avec l'ancienne et la nouvelle valeur (null = absente).
/// </summary>
public sealed record ChangementModeleDto(
    NatureChangementDto Nature,
    TypeElementComparaisonDto TypeElement,
    string Chemin,
    string? Champ = null,
    string? AncienneValeur = null,
    string? NouvelleValeur = null);
