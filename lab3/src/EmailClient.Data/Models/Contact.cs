namespace EmailClient.Models;

/// <summary>Контакт в адресній книзі облікового запису.</summary>
public class Contact
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    public override string ToString() => $"[{Id}] {Name} <{Email}>";
}
