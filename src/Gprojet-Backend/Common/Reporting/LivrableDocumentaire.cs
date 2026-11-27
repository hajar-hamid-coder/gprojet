namespace Gprojet.Backend.Common.Reporting;

/// <summary>Livrable documentaire (SFG, SFD, dossier de conception, DAT, dictionnaire de données, cahier de recette) prêt à rendre en Word ou PDF.</summary>
public sealed record LivrableDocumentaire(string Titre, string Code, EnTeteLivrable EnTete, IReadOnlyList<ChapitreLivrable> Chapitres);
