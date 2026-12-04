using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmailClient.Configuration;

/// <summary>
/// Singleton (Одинак): налаштування поштового клієнта.
/// Файл налаштувань у програми один, тому й об'єкт, який його читає і записує, має бути один:
/// усі форми та сервіси працюють з тим самим екземпляром через AppSettings.Instance.
/// </summary>
public sealed class AppSettings
{
    // Lazy<T> створює екземпляр лише при першому зверненні і гарантує,
    // що навіть при одночасному доступі з кількох потоків конструктор виконається один раз.
    private static readonly Lazy<AppSettings> _instance =
        new(() => new AppSettings(), LazyThreadSafetyMode.ExecutionAndPublication);

    private static int _createdCount;
    private readonly object _fileLock = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // кирилиця у файлі без \uXXXX
    };

    /// <summary>Глобальна точка доступу до єдиного екземпляра.</summary>
    public static AppSettings Instance => _instance.Value;

    /// <summary>Скільки разів викликався конструктор (для демонстрації: завжди 1).</summary>
    public static int CreatedCount => _createdCount;

    // ---------- налаштування ----------

    /// <summary>Шлях до файлу бази даних SQLite.</summary>
    public string DatabasePath { get; set; } = "";

    /// <summary>Чи ставити за замовчуванням галочку «Надіслати через SMTP-сервер».</summary>
    public bool SendViaSmtpByDefault { get; set; }

    /// <summary>Підпис, який автоматично додається в кінець нового листа.</summary>
    public string Signature { get; set; } = "";

    /// <summary>Максимальний розмір одного вкладення, МБ.</summary>
    public int MaxAttachmentSizeMb { get; set; } = 25;

    /// <summary>Чи отримувати пошту автоматично під час запуску програми.</summary>
    public bool ReceiveMailOnStartup { get; set; }

    /// <summary>Чи питати підтвердження перед остаточним видаленням листа з «Кошика».</summary>
    public bool ConfirmPermanentDelete { get; set; } = true;

    [JsonIgnore] public long MaxAttachmentSizeBytes => MaxAttachmentSizeMb * 1024L * 1024L;

    [JsonIgnore] public string FilePath { get; }

    /// <summary>Подія, яка повідомляє всі частини програми про зміну налаштувань.</summary>
    public event EventHandler? Changed;

    /// <summary>Закритий конструктор: створити об'єкт ззовні через new неможливо.</summary>
    private AppSettings()
    {
        Interlocked.Increment(ref _createdCount);

        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EmailClient");
        Directory.CreateDirectory(dir);
        FilePath = Path.Combine(dir, "settings.json");
        DatabasePath = Path.Combine(dir, "email_client.db");

        Load();
    }

    /// <summary>Зчитує налаштування з файлу; якщо файлу немає - створює його зі значеннями за замовчуванням.</summary>
    public void Load()
    {
        lock (_fileLock)
        {
            if (!File.Exists(FilePath))
            {
                SaveInternal();
                return;
            }
            try
            {
                var data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(FilePath));
                if (data != null) Apply(data);
            }
            catch (JsonException)
            {
                SaveInternal(); // пошкоджений файл перезаписуємо значеннями за замовчуванням
            }
        }
    }

    /// <summary>Записує поточні налаштування у файл і повідомляє підписників.</summary>
    public void Save()
    {
        if (MaxAttachmentSizeMb < 1) MaxAttachmentSizeMb = 1;
        lock (_fileLock) SaveInternal();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SaveInternal()
    {
        var data = new SettingsData(DatabasePath, SendViaSmtpByDefault, Signature,
            MaxAttachmentSizeMb, ReceiveMailOnStartup, ConfirmPermanentDelete);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(data, JsonOptions));
    }

    private void Apply(SettingsData d)
    {
        if (!string.IsNullOrWhiteSpace(d.DatabasePath)) DatabasePath = d.DatabasePath;
        SendViaSmtpByDefault = d.SendViaSmtpByDefault;
        Signature = d.Signature ?? "";
        MaxAttachmentSizeMb = d.MaxAttachmentSizeMb > 0 ? d.MaxAttachmentSizeMb : 25;
        ReceiveMailOnStartup = d.ReceiveMailOnStartup;
        ConfirmPermanentDelete = d.ConfirmPermanentDelete;
    }

    /// <summary>Структура файлу settings.json.</summary>
    private record SettingsData(string DatabasePath, bool SendViaSmtpByDefault, string? Signature,
        int MaxAttachmentSizeMb, bool ReceiveMailOnStartup, bool ConfirmPermanentDelete);
}
