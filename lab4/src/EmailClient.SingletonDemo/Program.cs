using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;
using EmailClient.Configuration;

// Консольна демонстрація шаблону Singleton (ЛР4)
Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("=== 1. Створення екземпляра ===");
Console.WriteLine($"Конструктор викликано разів (до першого звернення): {AppSettings.CreatedCount}");
var a = AppSettings.Instance;
var b = AppSettings.Instance;
Console.WriteLine($"Конструктор викликано разів (після двох звернень): {AppSettings.CreatedCount}");
Console.WriteLine($"ReferenceEquals(a, b) = {ReferenceEquals(a, b)}");
Console.WriteLine($"Хеш-код a = {RuntimeHelpers.GetHashCode(a)}, хеш-код b = {RuntimeHelpers.GetHashCode(b)}");
Console.WriteLine("Рядок «new AppSettings()» не компілюється: конструктор закритий (private).");

Console.WriteLine();
Console.WriteLine("=== 2. Одночасний доступ з 10 потоків ===");
var hashes = new ConcurrentBag<int>();
Parallel.For(0, 10, _ => hashes.Add(RuntimeHelpers.GetHashCode(AppSettings.Instance)));
Console.WriteLine($"Отримано посилань: {hashes.Count}, різних об'єктів: {hashes.Distinct().Count()}");
Console.WriteLine($"Конструктор викликано разів: {AppSettings.CreatedCount}");

Console.WriteLine();
Console.WriteLine("=== 3. Зміна в одному місці видна всюди ===");
var composeFormView = AppSettings.Instance;   // так налаштування бачить форма листа
var mailServiceView = AppSettings.Instance;   // а так - сервіс листів
var changedEvents = 0;
mailServiceView.Changed += (_, _) => changedEvents++;

var oldSignature = composeFormView.Signature;
var oldLimit = composeFormView.MaxAttachmentSizeMb;
composeFormView.Signature = "З повагою, Максим Горішній, ІА-42";
composeFormView.MaxAttachmentSizeMb = 10;
composeFormView.Save();
Console.WriteLine($"Підпис, який бачить MailService: «{mailServiceView.Signature}»");
Console.WriteLine($"Ліміт вкладення, який бачить MailService: {mailServiceView.MaxAttachmentSizeMb} МБ");
Console.WriteLine($"Подія Changed отримана підписником: {changedEvents} раз(и)");

Console.WriteLine();
Console.WriteLine("=== 4. Налаштування збережено у файл ===");
Console.WriteLine($"Файл: {AppSettings.Instance.FilePath}");
Console.WriteLine(File.ReadAllText(AppSettings.Instance.FilePath));

// повертаємо попередні значення, щоб демонстрація не змінювала налаштування користувача
composeFormView.Signature = oldSignature;
composeFormView.MaxAttachmentSizeMb = oldLimit;
composeFormView.Save();
