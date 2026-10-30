using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Clé étrangère du MLD calculé : colonne de la table porteuse vers la colonne <c>id</c> de la table de l'entité référencée
/// (<see cref="EntiteReferenceeId"/> = entité propriétaire de cette table). Source : la patte de l'entité référencée, ou aucune pour le lien
/// d'héritage TPT (sous-table → table parente).
/// </summary>
public sealed record CleEtrangereCalculee(
    string Nom,
    string Colonne,
    Guid EntiteReferenceeId,
    string SchemaReference,
    string TableReference,
    string ColonneReference,
    RegleSuppression OnDelete,
    Guid? PatteSourceId);
