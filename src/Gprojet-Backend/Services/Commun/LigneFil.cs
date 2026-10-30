using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Commentaire d'un fil avec sa profondeur (0 = racine).</summary>
public sealed record LigneFil(Commentaire Commentaire, int Profondeur);
