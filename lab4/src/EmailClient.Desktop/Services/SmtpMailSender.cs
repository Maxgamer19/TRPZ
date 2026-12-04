using System.Net;
using System.Net.Mail;
using EmailClient.Models;
using SysMailMessage = System.Net.Mail.MailMessage;
using MailMessage = EmailClient.Models.MailMessage;

namespace EmailClient.Desktop.Services;

/// <summary>Надсилання листів через SMTP-сервер облікового запису.</summary>
public class SmtpMailSender
{
    public void Send(Account account, MailMessage message)
    {
        using var mail = new SysMailMessage
        {
            From = new MailAddress(account.Email, account.DisplayName),
            Subject = message.Subject,
            Body = message.Body,
            Priority = message.Importance switch
            {
                Importance.High => MailPriority.High,
                Importance.Low => MailPriority.Low,
                _ => MailPriority.Normal
            }
        };
        foreach (var to in SplitAddresses(message.To)) mail.To.Add(to);
        foreach (var cc in SplitAddresses(message.Cc)) mail.CC.Add(cc);
        foreach (var a in message.Attachments.Where(a => File.Exists(a.FilePath)))
            mail.Attachments.Add(new System.Net.Mail.Attachment(a.FilePath, a.MimeType));

        using var client = new SmtpClient(account.SmtpServer, account.SmtpPort)
        {
            EnableSsl = account.UseSsl,
            Credentials = new NetworkCredential(account.Email, account.Password),
            Timeout = 15000
        };
        client.Send(mail);
    }

    public static IEnumerable<string> SplitAddresses(string list) =>
        list.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
