namespace Gprojet.Backend.Common.Reporting;

/// <summary>Heures saisies par l'agent courant sur la semaine (lundi au dimanche) commençant le <paramref name="Debut"/>, face à sa capacité hebdomadaire.</summary>
public sealed record TempsSemaine(DateOnly Debut, decimal SaisiH, decimal CapaciteHebdoH);
