using System.Text;
using EmailClient.Builders;
using EmailClient.Models;

// Консольна демонстрація шаблону Builder (ЛР5)
Console.OutputEncoding = Encoding.UTF8;

var account = new Account { Email = "horishnii.maksym@gmail.com", DisplayName = "Maksym Horishnii" };
const string signature = "З повагою, Максим Горішній, ІА-42";

var attachmentPath = Path.Combine(Path.GetTempPath(), "report_lab5.txt");
File.WriteAllText(attachmentPath, "Звіт до лабораторної роботи №5");

var incoming = new MailMessage
{
    From = "dekanat@kpi.ua",
    To = account.Email,
    Subject = "Розклад сесії",
    Body = "Доброго дня!\nРозклад екзаменаційної сесії опубліковано на сайті факультету.",
    Date = new DateTime(2026, 12, 3, 12, 54, 0),
    Importance = Importance.High,
    Category = "Навчання",
    Attachments = { new Attachment { FileName = "report_lab5.txt", MimeType = "text/plain",
                                     Size = new FileInfo(attachmentPath).Length, FilePath = attachmentPath } }
};

// ---------- 1. Один розпорядник, будівельник MailMessageBuilder ----------
var mailBuilder = new MailMessageBuilder();
var director = new MessageDirector(mailBuilder);

director.BuildReply(account, incoming, signature);
Print("=== 1. BuildReply + MailMessageBuilder -> MailMessage (для форми і БД) ===", mailBuilder.GetResult());

director.BuildForward(account, incoming, signature);
Print("=== 2. BuildForward + MailMessageBuilder -> MailMessage ===", mailBuilder.GetResult());

// ---------- 2. Той самий процес, інший будівельник ----------
var mimeBuilder = new MimeMessageBuilder();
director.Builder = mimeBuilder;               // заміна будівельника
director.BuildReply(account, incoming, signature);
using (var mime = mimeBuilder.GetResult())
{
    Console.WriteLine("=== 3. BuildReply + MimeMessageBuilder -> System.Net.Mail.MailMessage (для SMTP) ===");
    Console.WriteLine($"Тип продукту: {mime.GetType().FullName}");
    Console.WriteLine($"From: {mime.From}");
    Console.WriteLine($"To: {mime.To}");
    Console.WriteLine($"Subject: {mime.Subject}");
    Console.WriteLine($"Priority: {mime.Priority}");
    Console.WriteLine($"X-Category: {mime.Headers["X-Category"]}");
    Console.WriteLine();
}

// ---------- 3. Готовий MIME-лист у файлі .eml ----------
var emlPath = Path.Combine(Path.GetTempPath(), "forward_demo.eml");
var forward = new MailMessageBuilder();
new MessageDirector(forward).BuildForward(account, incoming, signature);
var forwardMessage = forward.GetResult();
forwardMessage.To = "ivan.petrenko@ukr.net";
EmlExporter.Export(account, forwardMessage, emlPath);
Console.WriteLine("=== 4. Пересланий лист, збережений у .eml (заголовки) ===");
foreach (var line in File.ReadLines(emlPath).TakeWhile(l => l.Length > 0))
    Console.WriteLine(line);
Console.WriteLine($"... файл: {emlPath}, розмір {new FileInfo(emlPath).Length} байт");

static void Print(string title, MailMessage m)
{
    Console.WriteLine(title);
    Console.WriteLine($"Від: {m.From}");
    Console.WriteLine($"Кому: {m.To}");
    Console.WriteLine($"Тема: {m.Subject}");
    Console.WriteLine($"Важливість: {m.Importance}, категорія: {m.Category}, вкладень: {m.Attachments.Count}");
    Console.WriteLine("Текст:");
    foreach (var line in m.Body.Replace("\r\n", "\n").Split('\n'))
        Console.WriteLine("  | " + line);
    Console.WriteLine();
}
