namespace Gprojet.Backend.Common;

/// <summary>Écran du projet vu par la matrice, avec son entité principale du modèle (même projet, sinon nulle).</summary>
public sealed record EcranTrace(Guid Id, int Numero, string Nom, Guid? EntiteId, string? EntiteNomTechnique, string? EntiteNom)
{
    public string Code => $"ECR-{Numero:D3}";
}
