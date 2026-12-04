using System.Net.Mail;
using EmailClient.Models;
using MailMessage = EmailClient.Models.MailMessage;

namespace EmailClient.Builders;

/// <summary>
/// Зберігає лист у стандартний файл .eml (його відкривають Outlook, Thunderbird тощо).
/// MIME-лист будується розпорядником MessageDirector за допомогою MimeMessageBuilder.
/// </summary>
public static class EmlExporter
{
    public static void Export(Account account, MailMessage message, string targetPath)
    {
        var builder = new MimeMessageBuilder();
        var director = new MessageDirector(builder);
        director.BuildCopy(account, message);
        using var mime = builder.GetResult();

        // SmtpClient у режимі SpecifiedPickupDirectory не надсилає лист у мережу,
        // а записує його MIME-представлення у файл у вказаній папці
        var tempDir = Path.Combine(Path.GetTempPath(), "EmailClient_eml_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            using (var client = new SmtpClient("localhost")
                   {
                       DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                       PickupDirectoryLocation = tempDir
                   })
            {
                client.Send(mime);
            }
            var written = Directory.GetFiles(tempDir, "*.eml").Single();
            File.Copy(written, targetPath, overwrite: true);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
