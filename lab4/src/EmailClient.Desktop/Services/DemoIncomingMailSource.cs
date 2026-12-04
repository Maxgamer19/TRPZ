using EmailClient.Models;

namespace EmailClient.Desktop.Services;

/// <summary>
/// Джерело вхідних листів. Поки що імітує відповідь поштового сервера тестовими листами;
/// у наступних роботах буде замінене реальною роботою з протоколами IMAP / POP3.
/// </summary>
public class DemoIncomingMailSource
{
    private static readonly (string From, string Subject, string Body, Importance Imp, string Category)[] Samples =
    {
        ("dekanat@kpi.ua", "Розклад сесії", "Доброго дня! Розклад екзаменаційної сесії опубліковано на сайті факультету.", Importance.High, "Навчання"),
        ("noreply@github.com", "[GitHub] New sign-in to your account", "We noticed a new sign-in to your GitHub account.", Importance.Normal, "Сповіщення"),
        ("promo@shop.example", "Знижки до -70% тільки сьогодні!", "Встигніть купити за найкращою ціною...", Importance.Low, "Реклама"),
        ("ivan.petrenko@ukr.net", "Командний проєкт", "Привіт! Скинь, будь ласка, свою частину до п'ятниці.", Importance.Normal, "Навчання")
    };

    private int _next;

    public IEnumerable<MailMessage> FetchNew(Account account)
    {
        var result = new List<MailMessage>();
        for (var i = 0; i < 2; i++)
        {
            var s = Samples[_next++ % Samples.Length];
            result.Add(new MailMessage
            {
                From = s.From,
                To = account.Email,
                Subject = s.Subject,
                Body = s.Body,
                Importance = s.Imp,
                Category = s.Category,
                Date = DateTime.Now.AddMinutes(-i)
            });
        }
        return result;
    }
}
