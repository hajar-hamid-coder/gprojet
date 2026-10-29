namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Tâche figée dans une baseline : dates prévues et charge estimée au moment de la photo.</summary>
public sealed record BaselineTacheDto(Guid TacheId, string CodeWbs, string Titre, DateOnly? DateDebut, DateOnly? DateFin, decimal? ChargeH);
