namespace Gprojet.Backend.Contracts.Exigences;

public sealed record ExigenceDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    TypeDeExigence TypeExigence,
    string Titre,
    string? Description,
    PrioriteDeExigence Priorite,
    string? Source,
    StatutDeExigence Statut,
    Guid? IdeeId,
    Guid? PostItId,
    int Version = 1,
    bool EstCourante = true)
{
    /// <summary>Numéro lisible par projet : EXG-001.</summary>
    public string Code => $"EXG-{Numero:D3}";
}
