namespace Timesheet.Core.Diensten;

/// <summary>
/// Uitkomst van een schrijvende dienstaanroep: geslaagd, of een lijst van Nederlandstalige foutmeldingen.
/// Een geslaagde aanroep kan waarschuwingen meegeven (bv. een feestdag op een dag met registraties).
/// </summary>
public record Resultaat(IReadOnlyList<string> Fouten)
{
    public bool Geslaagd => Fouten.Count == 0;

    public IReadOnlyList<string> Waarschuwingen { get; init; } = [];

    public static Resultaat Ok() => new([]);
    public static Resultaat Ok(IEnumerable<string> waarschuwingen) => new([]) { Waarschuwingen = waarschuwingen.ToList() };
    public static Resultaat Mislukt(IEnumerable<string> fouten) => new(fouten.ToList());
}

public record Resultaat<T>(T? Waarde, IReadOnlyList<string> Fouten) : Resultaat(Fouten)
{
    public static Resultaat<T> Ok(T waarde) => new(waarde, []);
    public static Resultaat<T> Ok(T waarde, IEnumerable<string> waarschuwingen) => new(waarde, []) { Waarschuwingen = waarschuwingen.ToList() };
    public static new Resultaat<T> Mislukt(IEnumerable<string> fouten) => new(default, fouten.ToList());
}
