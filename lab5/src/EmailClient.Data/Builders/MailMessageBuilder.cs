using EmailClient.Models;

namespace EmailClient.Builders;

/// <summary>
/// ConcreteBuilder №1: будує лист у вигляді моделі MailMessage,
/// яку програма показує на формах і зберігає в базі даних.
/// </summary>
public class MailMessageBuilder : IMessageBuilder
{
    private MailMessage _message = new();

    public MailMessageBuilder() => Reset();

    public void Reset() => _message = new MailMessage { Date = DateTime.Now, Importance = Importance.Normal };

    public void SetSender(string email, string displayName) => _message.From = email;

    public void SetRecipients(string to, string cc)
    {
        _message.To = to.Trim();
        _message.Cc = cc.Trim();
    }

    public void SetSubject(string subject) => _message.Subject = subject.Trim();

    public void SetBody(string body) => _message.Body = body;

    public void SetImportance(Importance importance) => _message.Importance = importance;

    public void SetCategory(string category) => _message.Category = category;

    public void SetDate(DateTime date) => _message.Date = date;

    public void AddAttachment(Attachment attachment)
    {
        // копія вкладення: новий лист не повинен ділити об'єкт із листом-джерелом
        _message.Attachments.Add(new Attachment
        {
            FileName = attachment.FileName,
            MimeType = attachment.MimeType,
            Size = attachment.Size,
            FilePath = attachment.FilePath
        });
    }

    /// <summary>Повертає готовий продукт і готує будівельника до наступної побудови.</summary>
    public MailMessage GetResult()
    {
        var result = _message;
        Reset();
        return result;
    }
}
