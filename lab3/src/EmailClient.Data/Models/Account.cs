namespace EmailClient.Models;

/// <summary>Поштовий обліковий запис користувача (gmail, ukr.net, i.ua тощо).</summary>
public class Account
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Password { get; set; } = "";

    public IncomingProtocol IncomingProtocol { get; set; } = IncomingProtocol.Imap;
    public string IncomingServer { get; set; } = "";
    public int IncomingPort { get; set; }
    public string SmtpServer { get; set; } = "";
    public int SmtpPort { get; set; }
    public bool UseSsl { get; set; } = true;

    public List<Folder> Folders { get; set; } = new();

    public override string ToString() =>
        $"[{Id}] {DisplayName} <{Email}> ({IncomingProtocol}: {IncomingServer}:{IncomingPort}, SMTP: {SmtpServer}:{SmtpPort})";
}
