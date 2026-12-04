using System.Net.Mail;
using EmailClient.Data;
using EmailClient.Models;

namespace EmailClient.Desktop.Services;

/// <summary>Бізнес-логіка роботи з обліковими записами.</summary>
public class AccountService
{
    private readonly AccountRepository _accounts;
    private readonly FolderRepository _folders;

    public AccountService(AccountRepository accounts, FolderRepository folders)
    {
        _accounts = accounts;
        _folders = folders;
    }

    public IEnumerable<Account> GetAccounts() => _accounts.GetAll();

    public bool AutoConfigure(Account account) => ProviderPresets.TryApply(account);

    /// <summary>Перевіряє дані, зберігає обліковий запис і створює для нього стандартні папки.</summary>
    public Account AddAccount(Account account)
    {
        if (!IsValidEmail(account.Email))
            throw new ArgumentException("Некоректна адреса e-mail.");
        if (string.IsNullOrWhiteSpace(account.DisplayName))
            throw new ArgumentException("Вкажіть ім'я відправника.");
        if (string.IsNullOrWhiteSpace(account.IncomingServer) || string.IsNullOrWhiteSpace(account.SmtpServer))
            throw new ArgumentException("Вкажіть адреси вхідного та SMTP серверів.");
        if (_accounts.GetByEmail(account.Email) != null)
            throw new InvalidOperationException("Такий обліковий запис уже додано.");

        _accounts.Add(account);
        _folders.CreateDefaultFolders(account.Id);
        return account;
    }

    public static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email.Trim());
            return address.Address == email.Trim() && address.Host.Contains('.');
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
