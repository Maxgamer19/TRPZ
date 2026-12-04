using EmailClient.Builders;
using EmailClient.Configuration;
using EmailClient.Desktop.Services;
using EmailClient.Models;

namespace EmailClient.Desktop.Forms;

/// <summary>Головне вікно: облікові записи, папки, список листів і перегляд листа.</summary>
public class MainForm : Form
{
    private readonly AccountService _accountService;
    private readonly MailService _mailService;

    private readonly ComboBox _accounts = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ListBox _folders = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListView _messages = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false
    };
    private readonly TextBox _preview = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = SystemColors.Window
    };
    private readonly ListBox _attachments = new() { Dock = DockStyle.Bottom, Height = 60 };
    private readonly ToolStripTextBox _search = new() { Width = 180, ToolTipText = "Пошук за темою, відправником або текстом" };
    private readonly ToolStripDropDownButton _moveTo = new("Перемістити в");
    private readonly ToolStripStatusLabel _status = new();

    private List<MailMessage> _current = new();

    private Account? SelectedAccount => _accounts.SelectedItem as Account;
    private FolderItem? SelectedFolder => _folders.SelectedItem as FolderItem;
    private MailMessage? SelectedMessage =>
        _messages.SelectedItems.Count > 0 ? (MailMessage)_messages.SelectedItems[0].Tag! : null;

    public MainForm(AccountService accountService, MailService mailService)
    {
        _accountService = accountService;
        _mailService = mailService;

        Text = "E-mail клієнт";
        Size = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterScreen;

        _messages.Columns.Add("Від / Кому", 210);
        _messages.Columns.Add("Тема", 330);
        _messages.Columns.Add("Дата", 120);
        _messages.Columns.Add("Важливість", 85);
        _messages.Columns.Add("Категорія", 100);
        _messages.Columns.Add("📎", 30);

        Controls.Add(BuildLayout());
        Controls.Add(BuildToolbar());
        Controls.Add(new StatusStrip { Items = { _status } });

        _accounts.SelectedIndexChanged += (_, _) => LoadFolders();
        _folders.SelectedIndexChanged += (_, _) => LoadMessages();
        _messages.SelectedIndexChanged += (_, _) => ShowSelectedMessage();
        _messages.DoubleClick += (_, _) => OpenDraft();

        Load += (_, _) =>
        {
            LoadAccounts();
            if (AppSettings.Instance.ReceiveMailOnStartup && SelectedAccount != null) ReceiveMail();
        };
    }

    // ---------- побудова інтерфейсу ----------

    private Control BuildLayout()
    {
        var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        left.Controls.Add(_folders);
        left.Controls.Add(new Label { Text = "Папки", Dock = DockStyle.Top, Height = 22, TextAlign = ContentAlignment.BottomLeft });
        left.Controls.Add(_accounts);
        left.Controls.Add(new Label { Text = "Обліковий запис", Dock = DockStyle.Top, Height = 20 });

        var bottom = new Panel { Dock = DockStyle.Fill };
        bottom.Controls.Add(_preview);
        bottom.Controls.Add(_attachments);

        var right = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        right.Panel1.Controls.Add(_messages);
        right.Panel2.Controls.Add(bottom);

        var main = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
        // розміри панелей задаються після того, як вікно отримає свій розмір
        Load += (_, _) =>
        {
            main.SplitterDistance = 260;
            right.SplitterDistance = right.Height / 2;
        };
        main.Panel1.Controls.Add(left);
        main.Panel2.Controls.Add(right);
        return main;
    }

    private ToolStrip BuildToolbar()
    {
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(4) };
        bar.Items.Add(new ToolStripButton("Додати обліковий запис", null, (_, _) => AddAccount()));
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Отримати пошту", null, (_, _) => ReceiveMail()));
        bar.Items.Add(new ToolStripButton("Написати лист", null, (_, _) => Compose()));
        bar.Items.Add(new ToolStripButton("Відповісти", null, (_, _) => Reply()));
        bar.Items.Add(new ToolStripButton("Переслати", null, (_, _) => Forward()));
        bar.Items.Add(new ToolStripButton("Експорт .eml", null, (_, _) => ExportEml()));
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(_moveTo);
        bar.Items.Add(new ToolStripButton("Непрочитаний", null, (_, _) => MarkUnread()));
        bar.Items.Add(new ToolStripButton("Видалити", null, (_, _) => DeleteMessage()));
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(_search);
        bar.Items.Add(new ToolStripButton("Знайти", null, (_, _) => Search()));
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Налаштування", null, (_, _) => OpenSettings()));
        _search.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { Search(); e.SuppressKeyPress = true; } };
        return bar;
    }

    // ---------- завантаження даних з БД на UI ----------

    private void LoadAccounts(int? selectId = null)
    {
        _accounts.Items.Clear();
        foreach (var a in _accountService.GetAccounts()) _accounts.Items.Add(a);
        _accounts.DisplayMember = nameof(Account.Email);

        if (_accounts.Items.Count == 0)
        {
            _folders.Items.Clear();
            _messages.Items.Clear();
            _status.Text = "Немає облікових записів. Натисніть «Додати обліковий запис».";
            return;
        }
        var index = selectId == null ? 0
            : _accounts.Items.Cast<Account>().ToList().FindIndex(a => a.Id == selectId);
        _accounts.SelectedIndex = Math.Max(index, 0);
    }

    private void LoadFolders(int? keepFolderId = null)
    {
        if (SelectedAccount == null) return;
        keepFolderId ??= SelectedFolder?.Folder.Id;

        _folders.Items.Clear();
        _moveTo.DropDownItems.Clear();
        foreach (var f in _mailService.GetFolders(SelectedAccount.Id))
        {
            _folders.Items.Add(new FolderItem(f, _mailService.CountUnread(f.Id)));
            _moveTo.DropDownItems.Add(f.Name, null, (_, _) => MoveSelected(f));
        }
        var index = _folders.Items.Cast<FolderItem>().ToList().FindIndex(i => i.Folder.Id == keepFolderId);
        _folders.SelectedIndex = Math.Max(index, 0);
    }

    private void LoadMessages()
    {
        if (SelectedFolder == null) return;
        ShowMessages(_mailService.GetMessages(SelectedFolder.Folder.Id),
            $"Папка «{SelectedFolder.Folder.Name}»");
    }

    private void ShowMessages(IEnumerable<MailMessage> messages, string caption)
    {
        _current = messages.ToList();

        _messages.BeginUpdate();
        _messages.Items.Clear();
        foreach (var m in _current)
        {
            // для власних листів показуємо адресата, для вхідних - відправника
            var outgoing = m.From.Equals(SelectedAccount?.Email, StringComparison.OrdinalIgnoreCase);
            var item = new ListViewItem(outgoing ? m.To : m.From) { Tag = m };
            item.SubItems.Add(m.Subject.Length > 0 ? m.Subject : "(без теми)");
            item.SubItems.Add(m.Date.ToString("dd.MM.yyyy HH:mm"));
            item.SubItems.Add(ImportanceText(m.Importance));
            item.SubItems.Add(m.Category);
            item.SubItems.Add(m.Attachments.Count > 0 ? m.Attachments.Count.ToString() : "");
            if (!m.IsRead) item.Font = new Font(_messages.Font, FontStyle.Bold);
            if (m.Importance == Importance.High) item.ForeColor = Color.Firebrick;
            _messages.Items.Add(item);
        }
        _messages.EndUpdate();

        _preview.Clear();
        _attachments.Items.Clear();
        _status.Text = $"{caption}: листів - {_current.Count}, непрочитаних - {_current.Count(m => !m.IsRead)}";
    }

    private void ShowSelectedMessage()
    {
        var m = SelectedMessage;
        if (m == null) return;

        _preview.Text =
            $"Від: {m.From}\r\nКому: {m.To}\r\n" +
            (m.Cc.Length > 0 ? $"Копія: {m.Cc}\r\n" : "") +
            $"Дата: {m.Date:dd.MM.yyyy HH:mm}\r\nТема: {m.Subject}\r\n" +
            $"Важливість: {ImportanceText(m.Importance)}" + (m.Category.Length > 0 ? $"   Категорія: {m.Category}" : "") +
            "\r\n" + new string('-', 60) + "\r\n" + m.Body;

        _attachments.Items.Clear();
        foreach (var a in m.Attachments) _attachments.Items.Add($"📎 {a.FileName} ({a.Size / 1024.0:0.#} КБ, {a.MimeType})");

        if (!m.IsRead)
        {
            _mailService.MarkAsRead(m);
            _messages.SelectedItems[0].Font = _messages.Font;
            RefreshFolderCounters();
        }
    }

    private void RefreshFolderCounters()
    {
        for (var i = 0; i < _folders.Items.Count; i++)
        {
            var item = (FolderItem)_folders.Items[i];
            _folders.Items[i] = item with { Unread = _mailService.CountUnread(item.Folder.Id) };
        }
    }

    // ---------- дії користувача ----------

    private void AddAccount()
    {
        using var form = new AccountForm(_accountService);
        if (form.ShowDialog(this) == DialogResult.OK && form.CreatedAccount != null)
            LoadAccounts(form.CreatedAccount.Id);
    }

    private void ReceiveMail()
    {
        if (!RequireAccount()) return;
        var count = _mailService.ReceiveMail(SelectedAccount!);
        LoadFolders();
        _status.Text = $"Отримано нових листів: {count}";
    }

    // ---------- побудова листів за шаблоном Builder ----------

    private void Compose()
    {
        if (!RequireAccount()) return;
        var builder = new MailMessageBuilder();
        new MessageDirector(builder).BuildNew(SelectedAccount!, AppSettings.Instance.Signature);
        OpenCompose(builder.GetResult(), "Новий лист");
    }

    private void Reply()
    {
        var original = RequireMessage();
        if (original == null) return;
        var builder = new MailMessageBuilder();
        new MessageDirector(builder).BuildReply(SelectedAccount!, original, AppSettings.Instance.Signature);
        OpenCompose(builder.GetResult(), "Відповідь");
    }

    private void Forward()
    {
        var original = RequireMessage();
        if (original == null) return;
        var builder = new MailMessageBuilder();
        new MessageDirector(builder).BuildForward(SelectedAccount!, original, AppSettings.Instance.Signature);
        OpenCompose(builder.GetResult(), "Пересилання листа");
    }

    private void ExportEml()
    {
        var m = RequireMessage();
        if (m == null) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Експорт листа",
            Filter = "Лист електронної пошти (*.eml)|*.eml",
            FileName = MakeFileName(m.Subject) + ".eml"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        EmlExporter.Export(SelectedAccount!, m, dialog.FileName);
        _status.Text = "Лист збережено у файл " + dialog.FileName;
    }

    private void OpenCompose(MailMessage message, string title)
    {
        using var form = new ComposeForm(_mailService, SelectedAccount!, message, title);
        if (form.ShowDialog(this) == DialogResult.OK) LoadFolders();
    }

    private void OpenDraft()
    {
        var m = SelectedMessage;
        if (m == null || SelectedFolder?.Folder.Type != FolderType.Drafts) return;
        using var form = new ComposeForm(_mailService, SelectedAccount!, m, "Редагування чернетки");
        form.ShowDialog(this);
        LoadFolders();
    }

    private MailMessage? RequireMessage()
    {
        if (SelectedAccount != null && SelectedMessage != null) return SelectedMessage;
        MessageBox.Show(this, "Спочатку оберіть лист у списку.", "E-mail клієнт", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return null;
    }

    private static string MakeFileName(string subject)
    {
        var name = string.Concat((subject.Length > 0 ? subject : "лист").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        return name.Length > 60 ? name[..60] : name;
    }

    private void MoveSelected(Folder target)
    {
        var m = SelectedMessage;
        if (m == null) return;
        _mailService.MoveToFolder(m, target);
        LoadFolders();
    }

    private void MarkUnread()
    {
        var m = SelectedMessage;
        if (m == null) return;
        _mailService.MarkAsRead(m, false);
        LoadFolders();
    }

    private void DeleteMessage()
    {
        var m = SelectedMessage;
        if (m == null) return;
        var inTrash = SelectedFolder?.Folder.Type == FolderType.Trash;
        if (inTrash && AppSettings.Instance.ConfirmPermanentDelete && MessageBox.Show(this, "Видалити лист остаточно?", "Видалення",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        _mailService.Delete(SelectedAccount!, m);
        LoadFolders();
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm();
        if (form.ShowDialog(this) == DialogResult.OK)
            _status.Text = "Налаштування збережено у " + AppSettings.Instance.FilePath;
    }

    private void Search()
    {
        if (!RequireAccount()) return;
        var text = _search.Text.Trim();
        if (text.Length == 0) { LoadMessages(); return; }
        ShowMessages(_mailService.Search(SelectedAccount!.Id, text), $"Пошук «{text}»");
    }

    private bool RequireAccount()
    {
        if (SelectedAccount != null) return true;
        MessageBox.Show(this, "Спочатку додайте обліковий запис.", "E-mail клієнт", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }

    private static string ImportanceText(Importance i) => i switch
    {
        Importance.High => "Висока",
        Importance.Low => "Низька",
        _ => "Звичайна"
    };

    /// <summary>Елемент списку папок з кількістю непрочитаних листів.</summary>
    private record FolderItem(Folder Folder, int Unread)
    {
        public override string ToString() => Unread > 0 ? $"{Folder.Name} ({Unread})" : Folder.Name;
    }
}
