namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Rapport d'un import ou de sa simulation (<see cref="Simulation"/> : rien n'a été écrit, les compteurs sont ceux qu'un import réel créerait).</summary>
public sealed record RapportImportDto(
    bool Simulation,
    int Lues,
    int TachesCreees,
    int TicketsCrees,
    int Rejetees,
    IReadOnlyList<CorrespondanceStatutDto> Statuts,
    IReadOnlyList<ElementImporteDto> Elements,
    IReadOnlyList<string> Avertissements);
