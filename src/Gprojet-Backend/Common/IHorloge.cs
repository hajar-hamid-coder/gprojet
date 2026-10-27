namespace Gprojet.Backend.Common;

/// <summary>Source de temps injectable (remplaçable par une horloge factice en test).</summary>
public interface IHorloge
{
    DateTimeOffset Maintenant { get; }

    DateOnly Aujourdhui { get; }

    /// <summary>Jour civil de <paramref name="instant"/> dans le fuseau métier (le même que <see cref="Aujourdhui"/>).</summary>
    DateOnly DateDe(DateTimeOffset instant);
}
