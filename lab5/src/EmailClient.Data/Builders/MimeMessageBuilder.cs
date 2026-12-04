using System.Net.Mail;
using System.Text;
using EmailClient.Models;
using Attachment = EmailClient.Models.Attachment;
using MimeMessage = System.Net.Mail.MailMessage;

namespace EmailClient.Builders;

/// <summary>
/// ConcreteBuilder №2: з тих самих кроків будує MIME-лист (System.Net.Mail.MailMessage),
/// який надсилається через SMTP або зберігається у файл .eml.
/// </summary>
public class MimeMessageBuilder : IMessageBuilder
{
    private MimeMessage _mime = new();

    public MimeMessageBuilder() => Reset();

    public void Reset()
    {
        _mime = new MimeMessage
        {
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8,
            HeadersEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        _mime.Headers.Add("X-Mailer", "EmailClient (KPI IA-42)");
    }

    public void SetSender(string email, string displayName) =>
        _mime.From = new MailAddress(email, displayName, Encoding.UTF8);

    public void SetRecipients(string to, string cc)
    {
        foreach (var address in Split(to)) _mime.To.Add(address);
        foreach (var address in Split(cc)) _mime.CC.Add(address);
    }

    public void SetSubject(string subject) => _mime.Subject = subject.Trim();

    public void SetBody(string body) => _mime.Body = body;

    public void SetImportance(Importance importance) => _mime.Priority = importance switch
    {
        Importance.High => MailPriority.High,
        Importance.Low => MailPriority.Low,
        _ => MailPriority.Normal
    };

    // у MIME немає поля «категорія», тому вона передається власним заголовком
    public void SetCategory(string category)
    {
        if (!string.IsNullOrWhiteSpace(category)) _mime.Headers["X-Category"] = category;
    }

    public void SetDate(DateTime date) => _mime.Headers["X-Created"] = date.ToUniversalTime().ToString("R");

    public void AddAttachment(Attachment attachment)
    {
        if (File.Exists(attachment.FilePath))
            _mime.Attachments.Add(new System.Net.Mail.Attachment(attachment.FilePath, attachment.MimeType));
    }

    public MimeMessage GetResult()
    {
        var result = _mime;
        Reset();
        return result;
    }

    public static IEnumerable<string> Split(string list) =>
        list.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
