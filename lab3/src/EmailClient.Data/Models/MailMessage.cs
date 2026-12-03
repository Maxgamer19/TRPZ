namespace EmailClient.Models;

/// <summary>Електронний лист.</summary>
public class MailMessage
{
    public int Id { get; set; }
    public int FolderId { get; set; }
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string Cc { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }
    public bool IsDraft { get; set; }
    public Importance Importance { get; set; } = Importance.Normal;
    public string Category { get; set; } = "";

    public List<Attachment> Attachments { get; set; } = new();

    public override string ToString()
    {
        var read = IsRead ? " " : "*";
        var clip = Attachments.Count > 0 ? $" [вкладень: {Attachments.Count}]" : "";
        return $"{read}[{Id}] {Date:dd.MM.yyyy HH:mm} | {From} -> {To} | {Subject} | {Importance}{clip}";
    }
}
