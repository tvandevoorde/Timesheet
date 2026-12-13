namespace Timesheet.Core.Gebruikers;

public static class GebruikerRegels
{
    /// <summary>Langst mogelijke e-mailadres (RFC 5321).</summary>
    public const int MaxEmailLengte = 320;

    /// <summary>Getrimd en in kleine letters, zodat <c>Iemand@Voorbeeld.be</c> en <c>iemand@voorbeeld.be</c> dezelfde gebruiker zijn.</summary>
    public static string NormaliseerEmail(string email) => email.Trim().ToLowerInvariant();
}
