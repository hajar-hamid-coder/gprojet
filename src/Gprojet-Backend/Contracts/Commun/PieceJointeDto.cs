namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Pièce jointe ; TypeCible reprend la valeur SQL (PROJET, PHASE, TACHE, TICKET).</summary>
public sealed record PieceJointeDto(
    Guid Id,
    string TypeCible,
    Guid CibleId,
    string NomFichier,
    string TypeMime,
    long TailleOctets,
    string EmpreinteSha256,
    Guid TeleverseParId,
    string TeleverseParLibelle,
    DateTimeOffset CreeLe);
