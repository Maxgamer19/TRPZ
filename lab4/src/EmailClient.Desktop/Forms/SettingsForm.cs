using EmailClient.Configuration;

namespace EmailClient.Desktop.Forms;

/// <summary>Форма налаштувань. Редагує єдиний екземпляр AppSettings.</summary>
public class SettingsForm : Form
{
    private readonly AppSettings _settings = AppSettings.Instance;

    private readonly CheckBox _smtp = new() { Text = "Надсилати листи через SMTP-сервер за замовчуванням", AutoSize = true };
    private readonly CheckBox _receive = new() { Text = "Отримувати пошту під час запуску програми", AutoSize = true };
    private readonly CheckBox _confirm = new() { Text = "Питати підтвердження перед остаточним видаленням", AutoSize = true };
    private readonly NumericUpDown _maxSize = new() { Minimum = 1, Maximum = 100, Width = 70 };
    private readonly TextBox _signature = new() { Multiline = true, Width = 380, Height = 70, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    private readonly TextBox _dbPath = new() { Width = 380, ReadOnly = true };
    private readonly TextBox _filePath = new() { Width = 380, ReadOnly = true };

    public SettingsForm()
    {
        Text = "Налаштування";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        _smtp.Checked = _settings.SendViaSmtpByDefault;
        _receive.Checked = _settings.ReceiveMailOnStartup;
        _confirm.Checked = _settings.ConfirmPermanentDelete;
        _maxSize.Value = Math.Clamp(_settings.MaxAttachmentSizeMb, 1, 100);
        _signature.Text = _settings.Signature;
        _dbPath.Text = _settings.DatabasePath;
        _filePath.Text = _settings.FilePath;

        var save = new Button { Text = "Зберегти", AutoSize = true };
        var cancel = new Button { Text = "Скасувати", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => SaveSettings();
        AcceptButton = save;
        CancelButton = cancel;

        var grid = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        AddRow(grid, "", _smtp);
        AddRow(grid, "", _receive);
        AddRow(grid, "", _confirm);
        AddRow(grid, "Макс. розмір вкладення, МБ:", _maxSize);
        AddRow(grid, "Підпис листа:", _signature);
        AddRow(grid, "Файл бази даних:", _dbPath);
        AddRow(grid, "Файл налаштувань:", _filePath);
        AddRow(grid, "", Row(save, cancel));
        Controls.Add(grid);
    }

    private void SaveSettings()
    {
        _settings.SendViaSmtpByDefault = _smtp.Checked;
        _settings.ReceiveMailOnStartup = _receive.Checked;
        _settings.ConfirmPermanentDelete = _confirm.Checked;
        _settings.MaxAttachmentSizeMb = (int)_maxSize.Value;
        _settings.Signature = _signature.Text.Trim();
        _settings.Save();
        DialogResult = DialogResult.OK;
    }

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        row.Controls.AddRange(controls);
        return row;
    }

    private static void AddRow(TableLayoutPanel grid, string label, Control control)
    {
        grid.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 6, 3, 3) });
        grid.Controls.Add(control);
    }
}
