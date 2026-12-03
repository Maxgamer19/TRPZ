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

        // База даних зберігається в профілі користувача: %LocalAppData%\EmailClient\email_client.db
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EmailClient");
        Directory.CreateDirectory(dataDir);
        var db = new DatabaseContext(Path.Combine(dataDir, "email_client.db"));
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
