namespace Gprojet.Front.Models.Planification;

/// <summary>Dépendance du réseau PERT : type et délai déjà libellés ; critique quand elle relie deux tâches critiques.</summary>
public sealed record LienPert(string Id, string Source, string Cible, string Libelle, bool Critique);
