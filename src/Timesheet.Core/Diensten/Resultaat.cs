namespace Timesheet.Core.Diensten;

/// <summary>Uitkomst van een schrijvende dienstaanroep: geslaagd, of een lijst van Nederlandstalige foutmeldingen.</summary>
public record Resultaat(IReadOnlyList<string> Fouten)
{
    public bool Geslaagd => Fouten.Count == 0;

    public static Resultaat Ok() => new([]);
    public static Resultaat Mislukt(IEnumerable<string> fouten) => new(fouten.ToList());
}

public record Resultaat<T>(T? Waarde, IReadOnlyList<string> Fouten) : Resultaat(Fouten)
{
    public static Resultaat<T> Ok(T waarde) => new(waarde, []);
    public static new Resultaat<T> Mislukt(IEnumerable<string> fouten) => new(default, fouten.ToList());
}
