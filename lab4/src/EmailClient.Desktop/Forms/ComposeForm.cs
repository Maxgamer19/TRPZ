using EmailClient.Configuration;
using EmailClient.Desktop.Services;
using EmailClient.Models;

namespace EmailClient.Desktop.Forms;

/// <summary>Форма написання нового листа або редагування чернетки.</summary>
public class ComposeForm : Form
{
    private readonly MailService _service;
    private readonly Account _account;
    private readonly MailMessage _message;
    private bool _saved;
    private string _initialBody = "";

    private readonly TextBox _to = new() { Dock = DockStyle.Fill };
    private readonly TextBox _cc = new() { Dock = DockStyle.Fill };
    private readonly TextBox _subject = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _importance = new() { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _category = new() { Width = 160 };
    private readonly TextBox _body = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
    private readonly ListBox _attachments = new() { Dock = DockStyle.Fill, Height = 70 };
    private readonly CheckBox _useServer = new() { Text = "Надіслати через SMTP-сервер (інакше - офлайн-режим)", AutoSize = true };

    public ComposeForm(MailService service, Account account, MailMessage? draft = null)
    {
        _service = service;
        _account = account;
        _message = draft ?? new MailMessage();

        Text = draft == null ? "Новий лист" : "Редагування чернетки";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(720, 600);
        MinimumSize = new Size(560, 480);

        _importance.Items.AddRange(new object[] { Importance.Low, Importance.Normal, Importance.High });
        _category.Items.AddRange(new object[] { "", "Навчання", "Робота", "Особисте" });

        var contacts = new AutoCompleteStringCollection();
        contacts.AddRange(_service.GetContacts(account.Id).Select(c => c.Email).ToArray());
        _to.AutoCompleteCustomSource = contacts;
        _to.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        _to.AutoCompleteSource = AutoCompleteSource.CustomSource;

        FillFromMessage();

        // значення за замовчуванням беруться з єдиного екземпляра налаштувань
        var settings = AppSettings.Instance;
        _useServer.Checked = settings.SendViaSmtpByDefault;
        if (draft == null && settings.Signature.Length > 0)
            _body.Text = "\r\n\r\n-- \r\n" + settings.Signature.Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
        _initialBody = _body.Text;

        var attach = new Button { Text = "Прикріпити файл...", AutoSize = true };
        var removeAttach = new Button { Text = "Прибрати вкладення", AutoSize = true };
        var send = new Button { Text = "Надіслати", AutoSize = true };
        var saveDraft = new Button { Text = "Зберегти чернетку", AutoSize = true };
        var cancel = new Button { Text = "Скасувати", AutoSize = true };
        attach.Click += (_, _) => AttachFile();
        removeAttach.Click += (_, _) => RemoveAttachment();
        send.Click += (_, _) => SendMessage();
        saveDraft.Click += (_, _) => SaveDraft();
        cancel.Click += (_, _) => Close();

        const int bodyRow = 5;
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 10, Padding = new Padding(10) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < grid.RowCount; i++)
            grid.RowStyles.Add(i == bodyRow ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));

        AddRow(grid, "Від:", new Label { Text = $"{account.DisplayName} <{account.Email}>", AutoSize = true, Margin = new Padding(3, 6, 3, 3) });
        AddRow(grid, "Кому:", _to);
        AddRow(grid, "Копія:", _cc);
        AddRow(grid, "Тема:", _subject);
        AddRow(grid, "Важливість / категорія:", Flow(_importance, _category));
        AddRow(grid, "Текст:", _body);
        AddRow(grid, "Вкладення:", _attachments);
        AddRow(grid, "", Flow(attach, removeAttach));
        AddRow(grid, "", _useServer);
        AddRow(grid, "", Flow(send, saveDraft, cancel));
        Controls.Add(grid);

        FormClosing += OnFormClosing;
    }

    private void FillFromMessage()
    {
        _to.Text = _message.To;
        _cc.Text = _message.Cc;
        _subject.Text = _message.Subject;
        _body.Text = _message.Body;
        _importance.SelectedItem = _message.Importance;
        _category.Text = _message.Category;
        RefreshAttachments();
    }

    private void ReadToMessage()
    {
        _message.To = _to.Text.Trim();
        _message.Cc = _cc.Text.Trim();
        _message.Subject = _subject.Text.Trim();
        _message.Body = _body.Text;
        _message.Importance = (Importance)(_importance.SelectedItem ?? Importance.Normal);
        _message.Category = _category.Text.Trim();
    }

    private void AttachFile()
    {
        using var dialog = new OpenFileDialog { Title = "Оберіть файл", Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        foreach (var file in dialog.FileNames)
        {
            try
            {
                _message.Attachments.Add(_service.CreateAttachment(file));
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "Завеликий файл", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        RefreshAttachments();
    }

    private void RemoveAttachment()
    {
        if (_attachments.SelectedIndex < 0) return;
        _message.Attachments.RemoveAt(_attachments.SelectedIndex);
        RefreshAttachments();
    }

    private void RefreshAttachments()
    {
        _attachments.Items.Clear();
        foreach (var a in _message.Attachments)
            _attachments.Items.Add($"{a.FileName} ({a.Size / 1024.0:0.#} КБ)");
    }

    private void SendMessage()
    {
        ReadToMessage();
        try
        {
            var result = _service.Send(_account, _message, _useServer.Checked);
            _saved = true;
            MessageBox.Show(this, result.Message, result.Sent ? "Готово" : "Помилка надсилання",
                MessageBoxButtons.OK, result.Sent ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "Перевірте адреси", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _to.Focus();
        }
    }

    private void SaveDraft()
    {
        ReadToMessage();
        _service.SaveDraft(_account, _message);
        _saved = true;
        DialogResult = DialogResult.OK;
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_saved) return;
        ReadToMessage();
        var empty = _message.To.Length == 0 && _message.Subject.Length == 0 && _body.Text == _initialBody;
        if (empty) return;

        var answer = MessageBox.Show(this, "Зберегти лист як чернетку?", "Лист не надіслано",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel) e.Cancel = true;
        else if (answer == DialogResult.Yes)
        {
            _service.SaveDraft(_account, _message);
            DialogResult = DialogResult.OK;
        }
    }

    private static FlowLayoutPanel Flow(params Control[] controls)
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
