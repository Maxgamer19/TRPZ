using EmailClient.Configuration;
using EmailClient.Data;
using EmailClient.Desktop.Forms;
using EmailClient.Desktop.Services;

namespace EmailClient.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Шлях до БД береться з єдиного екземпляра налаштувань (Singleton)
        var settings = AppSettings.Instance;
        var db = new DatabaseContext(settings.DatabasePath);
        db.EnsureCreated();

        // Шар доступу до даних (Repository)
        var accounts = new AccountRepository(db);
        var folders = new FolderRepository(db);
        var attachments = new AttachmentRepository(db);
        var messages = new MessageRepository(db, attachments);
        var contacts = new ContactRepository(db);

        // Шар бізнес-логіки
        var accountService = new AccountService(accounts, folders);
        var mailService = new MailService(folders, messages, contacts, new SmtpMailSender(), new DemoIncomingMailSource());

        Application.Run(new MainForm(accountService, mailService));
    }
}
