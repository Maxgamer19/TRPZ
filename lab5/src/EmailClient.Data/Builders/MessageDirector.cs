using System.Text;
using EmailClient.Models;

namespace EmailClient.Builders;

/// <summary>
/// Director (Розпорядник): знає, в якому порядку і з якими даними викликати кроки
/// будівельника для різних видів листів. Не залежить від того, який продукт
/// збирає будівельник - модель для БД чи MIME-лист для SMTP.
/// </summary>
public class MessageDirector
{
    private IMessageBuilder _builder;

    public MessageDirector(IMessageBuilder builder) => _builder = builder;

    /// <summary>Будівельника можна замінити, щоб той самий процес дав інший продукт.</summary>
    public IMessageBuilder Builder
    {
        get => _builder;
        set => _builder = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Новий порожній лист з підписом.</summary>
    public void BuildNew(Account account, string signature)
    {
        _builder.Reset();
        _builder.SetSender(account.Email, account.DisplayName);
        _builder.SetDate(DateTime.Now);
        _builder.SetBody(SignatureBlock(signature));
    }

    /// <summary>Відповідь: адресат - відправник оригіналу, тема «Re:», цитата оригіналу.</summary>
    public void BuildReply(Account account, MailMessage original, string signature)
    {
        _builder.Reset();
        _builder.SetSender(account.Email, account.DisplayName);
        _builder.SetRecipients(original.From, "");
        _builder.SetSubject(WithPrefix("Re:", original.Subject));
        _builder.SetImportance(original.Importance);
        _builder.SetCategory(original.Category);
        _builder.SetDate(DateTime.Now);
        _builder.SetBody(SignatureBlock(signature) + "\r\n\r\n" +
                         $"{original.Date:dd.MM.yyyy HH:mm}, {original.From} написав(ла):\r\n" +
                         Quote(original.Body));
    }

    /// <summary>Пересилання: тема «Fwd:», заголовок оригіналу в тексті, ті самі вкладення.</summary>
    public void BuildForward(Account account, MailMessage original, string signature)
    {
        _builder.Reset();
        _builder.SetSender(account.Email, account.DisplayName);
        _builder.SetSubject(WithPrefix("Fwd:", original.Subject));
        _builder.SetImportance(original.Importance);
        _builder.SetCategory(original.Category);
        _builder.SetDate(DateTime.Now);
        _builder.SetBody(SignatureBlock(signature) + "\r\n\r\n" +
                         "---------- Переслане повідомлення ----------\r\n" +
                         $"Від: {original.From}\r\n" +
                         $"Дата: {original.Date:dd.MM.yyyy HH:mm}\r\n" +
                         $"Тема: {original.Subject}\r\n" +
                         $"Кому: {original.To}\r\n\r\n" +
                         original.Body);
        foreach (var a in original.Attachments) _builder.AddAttachment(a);
    }

    /// <summary>Повна копія існуючого листа (наприклад, щоб отримати з моделі MIME-лист).</summary>
    public void BuildCopy(Account account, MailMessage source)
    {
        _builder.Reset();
        _builder.SetSender(account.Email, account.DisplayName);
        _builder.SetRecipients(source.To, source.Cc);
        _builder.SetSubject(source.Subject);
        _builder.SetBody(source.Body);
        _builder.SetImportance(source.Importance);
        _builder.SetCategory(source.Category);
        _builder.SetDate(source.Date);
        foreach (var a in source.Attachments) _builder.AddAttachment(a);
    }

    private static string SignatureBlock(string signature) =>
        string.IsNullOrWhiteSpace(signature) ? "" : "\r\n\r\n-- \r\n" + signature.Trim();

    /// <summary>Додає префікс «Re:»/«Fwd:», не дублюючи його.</summary>
    private static string WithPrefix(string prefix, string subject) =>
        subject.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? subject : $"{prefix} {subject}".Trim();

    private static string Quote(string body)
    {
        var sb = new StringBuilder();
        foreach (var line in body.Replace("\r\n", "\n").Split('\n'))
            sb.Append("> ").Append(line).Append("\r\n");
        return sb.ToString();
    }
}
