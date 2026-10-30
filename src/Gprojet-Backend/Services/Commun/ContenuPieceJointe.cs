using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Pièce jointe et son flux ouvert (à fermer par l'appelant).</summary>
public sealed record ContenuPieceJointe(PieceJointe PieceJointe, Stream Flux);
