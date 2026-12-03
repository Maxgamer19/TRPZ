namespace EmailClient.Models;

/// <summary>Папка з листами (Вхідні, Надіслані, Чернетки, Спам, Кошик або власна).</summary>
public class Folder
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string Name { get; set; } = "";
    public FolderType Type { get; set; } = FolderType.Custom;

    public List<MailMessage> Messages { get; set; } = new();

    public override string ToString() => $"[{Id}] {Name} ({Type})";
}
