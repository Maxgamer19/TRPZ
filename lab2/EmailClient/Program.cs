using System.Text;
using EmailClient.Data;
using EmailClient.Models;

Console.OutputEncoding = Encoding.UTF8;

const string dbPath = "email_client.db";
if (File.Exists(dbPath)) File.Delete(dbPath);

var db = new DatabaseContext(dbPath);
db.EnsureCreated();

var accounts = new AccountRepository(db);
var folders = new FolderRepository(db);
var attachments = new AttachmentRepository(db);
var messages = new MessageRepository(db, attachments);
var contacts = new ContactRepository(db);

// 1. Додавання облікового запису (автоналаштування для gmail)
var account = new Account
{
    Email = "horishnii.maksym@gmail.com",
    DisplayName = "Maksym Horishnii",
    Password = "app-password",
    IncomingProtocol = IncomingProtocol.Imap,
    IncomingServer = "imap.gmail.com",
    IncomingPort = 993,
    SmtpServer = "smtp.gmail.com",
    SmtpPort = 465
};
accounts.Add(account);
folders.CreateDefaultFolders(account.Id);

Console.WriteLine("=== Облікові записи ===");
foreach (var a in accounts.GetAll()) Console.WriteLine(a);

Console.WriteLine("\n=== Папки ===");
foreach (var f in folders.GetByAccount(account.Id)) Console.WriteLine(f);

// 2. Контакти
contacts.Add(new Contact { AccountId = account.Id, Name = "Олександр Амонс", Email = "amons@kpi.ua" });
contacts.Add(new Contact { AccountId = account.Id, Name = "Іван Петренко", Email = "ivan.petrenko@ukr.net" });

Console.WriteLine("\n=== Контакти ===");
foreach (var c in contacts.GetByAccount(account.Id)) Console.WriteLine(c);

// 3. Листи
var inbox = folders.GetByType(account.Id, FolderType.Inbox)!;
var sent = folders.GetByType(account.Id, FolderType.Sent)!;
var drafts = folders.GetByType(account.Id, FolderType.Drafts)!;
var spam = folders.GetByType(account.Id, FolderType.Spam)!;

messages.Add(new MailMessage
{
    FolderId = inbox.Id, From = "amons@kpi.ua", To = account.Email,
    Subject = "Лабораторна робота №2", Body = "Нагадую про здачу лабораторної роботи.",
    Date = new DateTime(2026, 12, 1, 10, 30, 0), Importance = Importance.High, Category = "Навчання"
});
messages.Add(new MailMessage
{
    FolderId = inbox.Id, From = "promo@shop.example", To = account.Email,
    Subject = "Знижки до -70%!", Body = "Тільки сьогодні...",
    Date = new DateTime(2026, 12, 2, 8, 0, 0), Importance = Importance.Low, Category = "Реклама"
});
var report = new MailMessage
{
    FolderId = sent.Id, From = account.Email, To = "amons@kpi.ua",
    Subject = "Звіт ЛР2 Горішній ІА-42", Body = "Добрий день! Надсилаю звіт.",
    Date = new DateTime(2026, 12, 2, 21, 0, 0), IsRead = true, Category = "Навчання",
    Attachments =
    {
        new Attachment { FileName = "lab2_report.docx", Size = 524288,
            MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            FilePath = "attachments/lab2_report.docx" },
        new Attachment { FileName = "use_case.png", Size = 81920, MimeType = "image/png",
            FilePath = "attachments/use_case.png" }
    }
};
messages.Add(report);
messages.Add(new MailMessage
{
    FolderId = drafts.Id, From = account.Email, To = "ivan.petrenko@ukr.net",
    Subject = "Командний проєкт", Body = "Привіт, коли зідзвонимось?", IsDraft = true, IsRead = true
});

PrintFolders();

// 4. Операції над листами
Console.WriteLine("\n>>> Позначаємо лист №1 прочитаним, рекламу (№2) переміщуємо в Спам");
messages.MarkAsRead(1);
messages.MoveToFolder(2, spam.Id);
PrintFolders();

Console.WriteLine("\n=== Пошук \"ЛР2\" ===");
foreach (var m in messages.Search("ЛР2")) Console.WriteLine(m);

Console.WriteLine($"\n=== Вкладення листа №{report.Id} ===");
foreach (var a in attachments.GetByMessage(report.Id)) Console.WriteLine(a);

Console.WriteLine("\n>>> Видаляємо чернетку №4");
messages.Delete(4);
Console.WriteLine($"Листів у базі: {messages.GetAll().Count()}");

void PrintFolders()
{
    foreach (var f in folders.GetByAccount(account.Id))
    {
        var list = messages.GetByFolder(f.Id).ToList();
        if (list.Count == 0) continue;
        Console.WriteLine($"\n--- {f.Name} ({list.Count}) ---");
        foreach (var m in list) Console.WriteLine(m);
    }
}
