using EmailClient.Desktop.Services;
using EmailClient.Models;

namespace EmailClient.Desktop.Forms;

/// <summary>Форма додавання облікового запису з автоналаштуванням провайдера.</summary>
public class AccountForm : Form
{
    private readonly AccountService _service;

    private readonly TextBox _email = new() { Width = 260 };
    private readonly TextBox _name = new() { Width = 260 };
    private readonly TextBox _password = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly ComboBox _protocol = new() { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _inServer = new() { Width = 260 };
    private readonly NumericUpDown _inPort = new() { Width = 80, Maximum = 65535 };
    private readonly TextBox _smtpServer = new() { Width = 260 };
    private readonly NumericUpDown _smtpPort = new() { Width = 80, Maximum = 65535 };
    private readonly CheckBox _ssl = new() { Text = "Використовувати SSL/TLS", Checked = true, AutoSize = true };
    private readonly Label _status = new() { AutoSize = true, ForeColor = Color.DimGray, MaximumSize = new Size(420, 0) };

    public Account? CreatedAccount { get; private set; }

    public AccountForm(AccountService service)
    {
        _service = service;

        Text = "Додавання облікового запису";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        _protocol.Items.AddRange(new object[] { IncomingProtocol.Imap, IncomingProtocol.Pop3 });
        _protocol.SelectedIndex = 0;
        _status.Text = "Відомі провайдери (" + string.Join(", ", ProviderPresets.KnownDomains) +
                       ") налаштовуються автоматично.";

        var autoButton = new Button { Text = "Автоналаштування", AutoSize = true };
        autoButton.Click += (_, _) => AutoConfigure();
        _email.Leave += (_, _) => { if (_inServer.Text.Length == 0) AutoConfigure(); };

        var save = new Button { Text = "Зберегти", AutoSize = true, DialogResult = DialogResult.None };
        var cancel = new Button { Text = "Скасувати", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => SaveAccount();
        AcceptButton = save;
        CancelButton = cancel;

        var grid = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        AddRow(grid, "E-mail:", Row(_email, autoButton));
        AddRow(grid, "Ім'я відправника:", _name);
        AddRow(grid, "Пароль:", _password);
        AddRow(grid, "Протокол отримання:", _protocol);
        AddRow(grid, "Вхідний сервер / порт:", Row(_inServer, _inPort));
        AddRow(grid, "SMTP сервер / порт:", Row(_smtpServer, _smtpPort));
        AddRow(grid, "", _ssl);
        AddRow(grid, "", _status);
        AddRow(grid, "", Row(save, cancel));
        Controls.Add(grid);
    }

    private void AutoConfigure()
    {
        var probe = new Account { Email = _email.Text.Trim() };
        if (_service.AutoConfigure(probe))
        {
            _protocol.SelectedItem = probe.IncomingProtocol;
            _inServer.Text = probe.IncomingServer;
            _inPort.Value = probe.IncomingPort;
            _smtpServer.Text = probe.SmtpServer;
            _smtpPort.Value = probe.SmtpPort;
            _ssl.Checked = probe.UseSsl;
            _status.ForeColor = Color.DarkGreen;
            _status.Text = "Налаштування провайдера підставлено автоматично.";
        }
        else
        {
            _status.ForeColor = Color.DarkOrange;
            _status.Text = "Провайдер невідомий - введіть налаштування серверів вручну.";
        }
    }

    private void SaveAccount()
    {
        var account = new Account
        {
            Email = _email.Text.Trim(),
            DisplayName = _name.Text.Trim(),
            Password = _password.Text,
            IncomingProtocol = (IncomingProtocol)_protocol.SelectedItem!,
            IncomingServer = _inServer.Text.Trim(),
            IncomingPort = (int)_inPort.Value,
            SmtpServer = _smtpServer.Text.Trim(),
            SmtpPort = (int)_smtpPort.Value,
            UseSsl = _ssl.Checked
        };
        try
        {
            CreatedAccount = _service.AddAccount(account);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        row.Controls.AddRange(controls);
        return row;
    }

    private static void AddRow(TableLayoutPanel grid, string label, Control control)
    {
        grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) });
        grid.Controls.Add(control);
    }
}
