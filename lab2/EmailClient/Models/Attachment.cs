namespace EmailClient.Models;

/// <summary>Файл, прикріплений до листа.</summary>
public class Attachment
{
    public int Id { get; set; }
    public int MessageId { get; set; }
    public string FileName { get; set; } = "";
    public string MimeType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    public string FilePath { get; set; } = "";

    public override string ToString() => $"[{Id}] {FileName} ({MimeType}, {Size} байт)";
}
