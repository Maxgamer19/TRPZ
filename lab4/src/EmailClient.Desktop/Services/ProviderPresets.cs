using EmailClient.Models;

namespace EmailClient.Desktop.Services;

/// <summary>Готові налаштування серверів для основних поштових провайдерів України.</summary>
public static class ProviderPresets
{
    private record Preset(string InServer, int InPort, string SmtpServer, int SmtpPort);

    private static readonly Dictionary<string, Preset> Presets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmail.com"] = new("imap.gmail.com", 993, "smtp.gmail.com", 587),
        ["ukr.net"]   = new("imap.ukr.net", 993, "smtp.ukr.net", 465),
        ["i.ua"]      = new("imap.i.ua", 993, "smtp.i.ua", 465)
    };

    public static IEnumerable<string> KnownDomains => Presets.Keys;

    /// <summary>
    /// Заповнює налаштування серверів облікового запису за доменом адреси.
    /// Повертає false, якщо провайдер невідомий.
    /// </summary>
    public static bool TryApply(Account account)
    {
        var at = account.Email.LastIndexOf('@');
        if (at < 0) return false;

        var domain = account.Email[(at + 1)..].Trim();
        if (!Presets.TryGetValue(domain, out var p)) return false;

        account.IncomingProtocol = IncomingProtocol.Imap;
        account.IncomingServer = p.InServer;
        account.IncomingPort = p.InPort;
        account.SmtpServer = p.SmtpServer;
        account.SmtpPort = p.SmtpPort;
        account.UseSsl = true;
        return true;
    }
}
