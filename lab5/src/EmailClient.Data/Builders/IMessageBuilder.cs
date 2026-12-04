using EmailClient.Models;

namespace EmailClient.Builders;

/// <summary>
/// Builder (Будівельник): спільний інтерфейс покрокової побудови листа.
/// Кожен крок задає одну частину листа; конкретні будівельники
/// збирають з цих частин різні представлення (продукти).
/// </summary>
public interface IMessageBuilder
{
    /// <summary>Починає побудову нового продукту.</summary>
    void Reset();

    void SetSender(string email, string displayName);
    void SetRecipients(string to, string cc);
    void SetSubject(string subject);
    void SetBody(string body);
    void SetImportance(Importance importance);
    void SetCategory(string category);
    void SetDate(DateTime date);
    void AddAttachment(Attachment attachment);
}
