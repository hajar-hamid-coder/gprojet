namespace Gprojet.Backend.Common.Qualite;

/// <summary>Client SonarQube (H-012), optionnel : <see cref="EstConfigure"/> est faux tant que l'URL manque. Toute erreur remonte en <see cref="SonarException"/>.</summary>
public interface IClientSonarQube
{
    bool EstConfigure { get; }

    /// <summary>Mesures du composant (clé de projet Sonar) ; null si Sonar ne le connaît pas.</summary>
    Task<MesuresSonar?> LireMesuresAsync(string cleProjet, CancellationToken ct = default);
}
