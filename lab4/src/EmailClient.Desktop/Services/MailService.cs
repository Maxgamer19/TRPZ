using EmailClient.Configuration;
using EmailClient.Data;
using EmailClient.Models;

namespace EmailClient.Desktop.Services;

/// <summary>Результат надсилання листа.</summary>
public record SendResult(bool Sent, string Message);

/// <summary>Бізнес-логіка роботи з листами, папками та контактами.</summary>
public class MailService
{
    private readonly FolderRepository _folders;
    private readonly MessageRepository _messages;
    private readonly ContactRepository _contacts;
    private readonly SmtpMailSender _sender;
    private readonly DemoIncomingMailSource _incoming;

    public MailService(FolderRepository folders, MessageRepository messages, ContactRepository contacts,
                       SmtpMailSender sender, DemoIncomingMailSource incoming)
    {
        _folders = folders;
        _messages = messages;
        _contacts = contacts;
        _sender = sender;
        _incoming = incoming;
    }

    // ---------- папки та перегляд ----------

    public IEnumerable<Folder> GetFolders(int accountId) => _folders.GetByAccount(accountId);

    public int CountUnread(int folderId) => _messages.CountUnread(folderId);

    public IEnumerable<MailMessage> GetMessages(int folderId) => _messages.GetByFolder(folderId);

    public IEnumerable<MailMessage> Search(int accountId, string text)
    {
        var folderIds = GetFolders(accountId).Select(f => f.Id).ToHashSet();
        return _messages.Search(text).Where(m => folderIds.Contains(m.FolderId));
    }

    public void MarkAsRead(MailMessage message, bool isRead = true)
    {
        _messages.MarkAsRead(message.Id, isRead);
        message.IsRead = isRead;
    }

    public void MoveToFolder(MailMessage message, Folder target) => _messages.MoveToFolder(message.Id, target.Id);

    /// <summary>Лист переміщується в «Кошик»; з «Кошика» видаляється остаточно.</summary>
    public void Delete(Account account, MailMessage message)
    {
        var trash = GetFolder(account, FolderType.Trash);
        if (message.FolderId == trash.Id) _messages.Delete(message.Id);
        else _messages.MoveToFolder(message.Id, trash.Id);
    }

    // ---------- отримання ----------

    /// <summary>Завантажує нові листи і розкладає їх по папках («Реклама» потрапляє в «Спам»).</summary>
    public int ReceiveMail(Account account)
    {
        var inbox = GetFolder(account, FolderType.Inbox);
        var spam = GetFolder(account, FolderType.Spam);
        var count = 0;
        foreach (var m in _incoming.FetchNew(account))
        {
            m.FolderId = m.Category == "Реклама" ? spam.Id : inbox.Id;
            m.IsRead = false;
            _messages.Add(m);
            count++;
        }
        return count;
    }

    // ---------- написання ----------

    public Attachment CreateAttachment(string filePath)
    {
        var info = new FileInfo(filePath);
        var settings = AppSettings.Instance; // ліміт береться з єдиного об'єкта налаштувань
        if (info.Length > settings.MaxAttachmentSizeBytes)
            throw new InvalidOperationException(
                $"Файл «{info.Name}» більший за {settings.MaxAttachmentSizeMb} МБ і не може бути прикріплений.");
        return new Attachment
        {
            FileName = info.Name,
            FilePath = info.FullName,
            Size = info.Length,
            MimeType = GuessMimeType(info.Extension)
        };
    }

    public void SaveDraft(Account account, MailMessage message)
    {
        message.From = account.Email;
        message.Date = DateTime.Now;
        message.IsDraft = true;
        message.IsRead = true;
        Store(account, message, FolderType.Drafts);
    }

    /// <summary>
    /// Надсилає лист. Якщо useServer = false, лист лише зберігається в «Надіслані» (офлайн-режим).
    /// У разі помилки сервера лист зберігається в «Чернетки».
    /// </summary>
    public SendResult Send(Account account, MailMessage message, bool useServer)
    {
        var recipients = SmtpMailSender.SplitAddresses(message.To).Concat(SmtpMailSender.SplitAddresses(message.Cc)).ToList();
        if (recipients.Count == 0)
            throw new ArgumentException("Вкажіть хоча б одного одержувача.");
        var bad = recipients.FirstOrDefault(r => !AccountService.IsValidEmail(r));
        if (bad != null)
            throw new ArgumentException($"Некоректна адреса одержувача: {bad}");

        message.From = account.Email;
        message.Date = DateTime.Now;

        if (useServer)
        {
            try
            {
                _sender.Send(account, message);
            }
            catch (Exception ex)
            {
                SaveDraft(account, message);
                return new SendResult(false, $"Не вдалося надіслати лист ({ex.Message}). Лист збережено в «Чернетки».");
            }
        }

        message.IsDraft = false;
        message.IsRead = true;
        Store(account, message, FolderType.Sent);
        foreach (var r in recipients) AddContactIfMissing(account, r);
        return new SendResult(true, useServer ? "Лист надіслано." : "Лист збережено в «Надіслані» (офлайн-режим).");
    }

    // ---------- контакти ----------

    public IEnumerable<Contact> GetContacts(int accountId) => _contacts.GetByAccount(accountId);

    private void AddContactIfMissing(Account account, string email)
    {
        if (_contacts.GetByAccount(account.Id).Any(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
            return;
        _contacts.Add(new Contact { AccountId = account.Id, Email = email, Name = email.Split('@')[0] });
    }

    // ---------- допоміжне ----------

    private Folder GetFolder(Account account, FolderType type) =>
        _folders.GetByType(account.Id, type) ?? throw new InvalidOperationException($"Немає папки {type}.");

    /// <summary>Зберігає лист у потрібній папці; стара версія (чернетка) замінюється новою.</summary>
    private void Store(Account account, MailMessage message, FolderType type)
    {
        if (message.Id > 0) _messages.Delete(message.Id);
        message.Id = 0;
        message.FolderId = GetFolder(account, type).Id;
        foreach (var a in message.Attachments) a.Id = 0;
        _messages.Add(message);
    }

    private static string GuessMimeType(string ext) => ext.ToLowerInvariant() switch
    {
        ".txt" => "text/plain",
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".zip" => "application/zip",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => "application/octet-stream"
    };
}
