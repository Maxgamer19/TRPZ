using System.Net;
using System.Net.Mail;
using EmailClient.Builders;
using EmailClient.Models;
using MailMessage = EmailClient.Models.MailMessage;

namespace EmailClient.Desktop.Services;

/// <summary>Надсилання листів через SMTP-сервер облікового запису.</summary>
public class SmtpMailSender
{
    public void Send(Account account, MailMessage message)
    {
        // MIME-лист для SMTP будується тим самим розпорядником, що й листи для форм,
        // але з іншим будівельником (MimeMessageBuilder)
        var builder = new MimeMessageBuilder();
        new MessageDirector(builder).BuildCopy(account, message);
        using var mail = builder.GetResult();

        using var client = new SmtpClient(account.SmtpServer, account.SmtpPort)
        {
            EnableSsl = account.UseSsl,
            Credentials = new NetworkCredential(account.Email, account.Password),
            Timeout = 15000
        };
        client.Send(mail);
    }

    public static IEnumerable<string> SplitAddresses(string list) => MimeMessageBuilder.Split(list);
}
