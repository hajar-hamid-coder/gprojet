using System.Runtime.CompilerServices;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Les hôtes de test écrivent sur la console de la suite (JSON Serilog) : au niveau Information, chaque commande SQL EF y figure, ce qui ralentit
/// les tests d'intégration et noie les rapports. Variable d'environnement, lue par la configuration de chaque hôte (Program.cs, ReadFrom.Configuration).
/// </summary>
internal static class JournalisationAllegee
{
    [ModuleInitializer]
    internal static void Alleger()
    {
        Environment.SetEnvironmentVariable("Serilog__MinimumLevel__Default", "Warning");
        // Les erreurs métier (409, 422...) lèvent des exceptions traduites en ProblemDetails : les journaliser avec leur pile (lecture des PDB)
        // coûte 0,3 à 0,6 s par requête en échec, soit l'essentiel de la durée des tests de cas d'erreur.
        Environment.SetEnvironmentVariable("Serilog__MinimumLevel__Override__Microsoft.AspNetCore.Diagnostics", "Fatal");
        Environment.SetEnvironmentVariable("Serilog__MinimumLevel__Override__Serilog.AspNetCore.RequestLoggingMiddleware", "Fatal");
    }
}
