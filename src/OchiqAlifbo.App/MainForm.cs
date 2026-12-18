using OchiqAlifbo.Core;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

internal sealed class MainForm : Form
{
    const int HotkeyId = 1;
    readonly Settings _s;
    readonly KeyboardWatcher _watcher;
    readonly NotifyIcon _tray = new();
    readonly SelectionPopup _popup = new();
    SelectionWatcher? _selWatcher;
    bool _quit, _loading = true, _learnBalloonShown;
    string _hotkeyName = "Ctrl+Shift+Y";

    // ---- Holat (model) ----
    // _enabled va _target ko'rinmaydi: ularni katta tugma va alifbo kartalari boshqaradi (trey menyusi ham).
    readonly CheckBox _enabled = new();
    readonly ComboBox _target = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    // ---- Asosiy oyna ----
    readonly StatusPill _pill = new();
    readonly RoundButton _power = new() { Primary = true };
    readonly ChoiceButton[] _choices = new ChoiceButton[3];
    readonly Switch _typing = new() { Text = "Yozganda avtomatik o'girish" };
    readonly Switch _selButtons = new() { Text = "Matn belgilanganda tugmalar chiqsin" };
    readonly Switch _startup = new() { Text = "Windows bilan birga ishga tushsin" };
    readonly Step _step3 = new() { Number = 3, Title = "Alifboni tanlang" };
    readonly Label _status = new() { AutoSize = false, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };

    // ---- Qo'shimcha oynalar (bir marta yaratiladi, yopilsa yashiriladi) ----
    Form? _moreForm, _converterForm;
    readonly CheckBox _keepTutuq = new() { Text = "ö dan keyingi tutuqni saqlash (möʼtabar)", AutoSize = true };
    readonly CheckBox _hashtags = new() { Text = "#heshteglarni ham o'girish", AutoSize = true };
    readonly TextBox _excluded = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    readonly TextBox _ignoredWords = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    readonly TextBox _addWord = new() { PlaceholderText = "masalan: shop" };
    readonly TextBox _input = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Font = Theme.F(11) };
    readonly TextBox _output = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Font = Theme.F(11), ReadOnly = true, BackColor = Color.White };

    static readonly (string Title, string Sample, Script Value)[] Targets =
    {
        ("Yangi alifbo", "ö, ğ, ş, ç — şahar", Script.NewLatin),
        ("Lotin", "oʻ, gʻ, sh, ch — shahar", Script.OldLatin),
        ("Kirill", "ў, ғ, ш, ч — шаҳар", Script.Cyrillic),
    };

    public MainForm(Settings s, bool startInTray)
    {
        _s = s;
        Text = "Ochiq Alifbo";
        Icon = LoadIcon();
        BuildUi();
        BuildTray();
        LoadSettings();

        _watcher = new KeyboardWatcher(_s);
        _watcher.WordRejected += RememberWord;
        if (!_watcher.Start()) _status.Text = "Klaviaturani kuzatib bo'lmadi. Dasturni qayta ishga tushiring.";

        _popup.Picked += t => _ = ConvertFromPopupAsync(t);
        _watcher.UserKeyDown += () => { if (_popup.Visible) _popup.BeginInvoke(_popup.HideNow); };
        _selWatcher = new SelectionWatcher(_s, _popup);
        if (!_selWatcher.Start()) _status.Text = "Sichqonchani kuzatib bo'lmadi — belgilash tugmalari ishlamaydi.";

        if (startInTray) { WindowState = FormWindowState.Minimized; ShowInTaskbar = false; }
    }

    static Icon? LoadIcon()
    {
        try { return Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { return null; }
    }

    protected override void SetVisibleCore(bool value)
    {
        // --tray bilan ishga tushganda oyna ko'rinmaydi
        if (!IsHandleCreated && (_s.StartMinimized || Environment.GetCommandLineArgs().Contains("--tray"))) { CreateHandle(); value = false; }
        base.SetVisibleCore(value);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Ctrl+Shift+Y band bo'lsa, zaxira birikmalarni sinaymiz.
        var hotkeys = new (uint Mods, uint Key, string Name)[]
        {
            (MOD_CONTROL | MOD_SHIFT, 'Y', "Ctrl+Shift+Y"),
            (MOD_CONTROL | MOD_ALT, 'Y', "Ctrl+Alt+Y"),
            (MOD_ALT | MOD_SHIFT, 'Y', "Alt+Shift+Y"),
        };
        foreach (var (mods, key, name) in hotkeys)
        {
            if (RegisterHotKey(Handle, HotkeyId, mods | MOD_NOREPEAT, key))
            {
                SetHotkeyName(name);
                return;
            }
        }
        SetHotkeyName("");
    }

    void SetHotkeyName(string name)
    {
        _hotkeyName = name;
        _step3.Body = "Yangi alifbo, Lotin yoki Kirillni bosing — matn o'rniga yoziladi." +
                      (name.Length > 0 ? $" Tezkor tugma: {name}." : "");
        _step3.Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && (int)m.WParam == HotkeyId) _ = ConvertSelectionAsync();
        base.WndProc(ref m);
    }

    async Task ConvertSelectionAsync()
    {
        try { await SelectionConverter.ConvertSelectionAsync(_s.Target, _s.ToOptions()); }
        catch (Exception ex) { _status.Text = "Xato: " + ex.Message; }
    }

    async Task ConvertFromPopupAsync(Script target)
    {
        try
        {
            var r = await SelectionConverter.ConvertSelectionAsync(target, _s.ToOptions(), selectWordIfEmpty: false, checkPasted: true);
            if (r == SelectionConverter.Result.CopiedOnly)
                _popup.ShowNote("Nusxalandi — Ctrl+V bilan qo'ying:  " + Preview(SelectionConverter.LastConverted));
            else if (r == SelectionConverter.Result.Unchanged)
                _popup.ShowNote("Matn allaqachon shu alifboda.");
            else if (r == SelectionConverter.Result.Nothing)
                _popup.ShowNote("Belgilangan matnni olib bo'lmadi.");
        }
        catch (Exception ex) { _status.Text = "Xato: " + ex.Message; }
    }

    static string Preview(string s)
    {
        s = string.Join(" ", s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length > 40 ? s[..40] + "…" : s;
    }

    // ================= Asosiy oyna =================

    void BuildUi()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = Theme.F(10f);
        BackColor = Theme.Back;
        ForeColor = Theme.Text;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(820, 612);

        // --- Sarlavha ---
        var logo = new Label
        {
            Text = "Ö", Font = Theme.F(20f, FontStyle.Bold), ForeColor = Color.White, BackColor = Theme.Accent,
            TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(24, 22, 52, 52),
        };
        var title = new Label { Text = "Ochiq Alifbo", Font = Theme.F(19f, FontStyle.Bold), AutoSize = true, Location = new Point(88, 16) };
        var subtitle = new Label
        {
            Text = $"Kirill · Lotin · Yangi alifbo — bepul va ochiq kodli · v{Application.ProductVersion.Split('+')[0]}", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(91, 54),
        };
        _pill.Bounds = new Rectangle(510, 30, 140, 36);
        _power.Bounds = new Rectangle(662, 26, 134, 44);
        _power.Click += (_, _) => _enabled.Checked = !_enabled.Checked;

        // --- Alifbo tanlash ---
        var cardTarget = new Card { Bounds = new Rectangle(24, 92, 772, 150) };
        cardTarget.Controls.Add(CardTitle("Qaysi alifboda yozasiz?", 22, 16));
        cardTarget.Controls.Add(CardHint("Yozgan so'zlaringiz shu alifboga o'tadi.", 22, 44));
        for (int i = 0; i < Targets.Length; i++)
        {
            int idx = i;
            var b = new ChoiceButton
            {
                Title = Targets[i].Title, Sample = Targets[i].Sample,
                Bounds = new Rectangle(22 + i * 246, 74, 234, 58),
            };
            b.Click += (_, _) => _target.SelectedIndex = idx;
            _choices[i] = b;
            cardTarget.Controls.Add(b);
        }

        // --- Qanday ishlatiladi ---
        var cardHow = new Card { Bounds = new Rectangle(24, 258, 440, 284) };
        cardHow.Controls.Add(CardTitle("Qanday ishlatiladi?", 22, 16));
        var step1 = new Step { Number = 1, Title = "Odatdagidek yozing", Body = "So'z tugashi bilan o'zi almashadi. Xato bo'lsa — darhol Backspace.", Bounds = new Rectangle(22, 54, 400, 70) };
        var step2 = new Step { Number = 2, Title = "Matnni belgilang", Body = "Sichqoncha bilan belgilang yoki so'zni ikki marta bosing — yonida tugmalar chiqadi.", Bounds = new Rectangle(22, 128, 400, 70) };
        _step3.Bounds = new Rectangle(22, 202, 400, 72);
        SetHotkeyName(_hotkeyName);
        cardHow.Controls.AddRange(new Control[] { step1, step2, _step3 });

        // --- Sozlamalar ---
        var cardSet = new Card { Bounds = new Rectangle(480, 258, 316, 284) };
        cardSet.Controls.Add(CardTitle("Sozlamalar", 22, 16));
        _typing.Bounds = new Rectangle(22, 58, 276, 44);
        _selButtons.Bounds = new Rectangle(22, 112, 276, 44);
        _startup.Bounds = new Rectangle(22, 166, 276, 44);
        var more = new LinkLabel
        {
            Text = "Qo'shimcha sozlamalar  ›", AutoSize = true, Location = new Point(20, 232), LinkColor = Theme.Accent,
            ActiveLinkColor = Theme.AccentDark, LinkBehavior = LinkBehavior.HoverUnderline, Font = Theme.Semi(10f),
        };
        more.Click += (_, _) => ShowMoreSettings();
        cardSet.Controls.AddRange(new Control[] { _typing, _selButtons, _startup, more });

        // --- Pastki qator ---
        var bConverter = new RoundButton { Text = "Matnni o'girish oynasi", Bounds = new Rectangle(24, 556, 200, 40) };
        bConverter.Click += (_, _) => ShowConverter();
        var bReport = new RoundButton { Text = "Xato haqida xabar", Bounds = new Rectangle(234, 556, 160, 40) };
        bReport.Click += (_, _) => CopyReport();
        _status.Bounds = new Rectangle(408, 556, 388, 40);
        _status.Text = "Yozganingiz hech qayerga yuborilmaydi. Internet kerak emas.";

        Controls.AddRange(new Control[] { logo, title, subtitle, _pill, _power, cardTarget, cardHow, cardSet, bConverter, bReport, _status });

        foreach (var t in Targets) _target.Items.Add(t.Title);
        _enabled.CheckedChanged += (_, _) => { Apply(); UpdatePower(); };
        _target.SelectedIndexChanged += (_, _) => { Apply(); UpdateChoices(); DoConvert(); };
        _typing.CheckedChanged += (_, _) => Apply();
        _selButtons.CheckedChanged += (_, _) => { Apply(); if (!_selButtons.Checked) _popup.HideNow(); };
        _startup.CheckedChanged += (_, _) => Apply();
        _keepTutuq.CheckedChanged += (_, _) => { Apply(); DoConvert(); };
        _hashtags.CheckedChanged += (_, _) => { Apply(); DoConvert(); };
        _excluded.Leave += (_, _) => Apply();
        _ignoredWords.Leave += (_, _) => { Apply(); DoConvert(); };
        _input.TextChanged += (_, _) => DoConvert();
        FormClosing += OnClosing;
        ResumeLayout(false);
    }

    static Label CardTitle(string text, int x, int y) =>
        new() { Text = text, Font = Theme.Semi(12.5f), AutoSize = true, Location = new Point(x, y), BackColor = Theme.Card };

    static Label CardHint(string text, int x, int y) =>
        new() { Text = text, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(x, y), BackColor = Theme.Card };

    void UpdatePower()
    {
        _pill.On = _enabled.Checked;
        _power.Text = _enabled.Checked ? "O'chirish" : "Yoqish";
        _power.Primary = !_enabled.Checked;
        _power.Invalidate();
    }

    void UpdateChoices()
    {
        for (int i = 0; i < _choices.Length; i++) _choices[i].Selected = i == _target.SelectedIndex;
    }

    // ================= Qo'shimcha sozlamalar =================

    static Form Dialog(string title, Size size) => new()
    {
        Text = title, AutoScaleDimensions = new SizeF(96F, 96F), AutoScaleMode = AutoScaleMode.Dpi, Font = Theme.F(10f),
        BackColor = Theme.Back, ForeColor = Theme.Text, ClientSize = size, StartPosition = FormStartPosition.CenterParent,
        FormBorderStyle = FormBorderStyle.FixedSingle, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
    };

    static void HideOnClose(Form f) => f.FormClosing += (_, e) =>
    {
        if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; f.Hide(); }
    };

    void ShowMoreSettings()
    {
        if (_moreForm == null)
        {
            var f = Dialog("Qo'shimcha sozlamalar", new Size(560, 560));
            f.SuspendLayout();
            var card = new Card { Bounds = new Rectangle(20, 20, 520, 520) };
            _keepTutuq.Location = new Point(22, 20); _keepTutuq.BackColor = Theme.Card;
            _hashtags.Location = new Point(22, 50); _hashtags.BackColor = Theme.Card;

            var l1 = new Label { Text = "Bu dasturlarda ishlamaydi (har qatorga bittasi, masalan code.exe):", AutoSize = true, Location = new Point(22, 96), BackColor = Theme.Card };
            _excluded.Bounds = new Rectangle(22, 122, 476, 110);

            var l2 = new Label { Text = "Hech qachon o'girilmaydigan so'zlar (har qatorga bittasi):", AutoSize = true, Location = new Point(22, 252), BackColor = Theme.Card };
            var l3 = new Label
            {
                Text = "Almashgan so'zni ikki marta Backspace bilan qaytarsangiz, u bu yerga o'zi qo'shiladi.",
                ForeColor = Theme.Muted, AutoSize = false, Bounds = new Rectangle(22, 274, 476, 22), BackColor = Theme.Card,
            };
            _ignoredWords.Bounds = new Rectangle(22, 300, 476, 120);
            _addWord.Bounds = new Rectangle(22, 436, 250, 30);
            var bAdd = new RoundButton { Text = "O'girilmasin", Bounds = new Rectangle(282, 432, 130, 36) };
            bAdd.Click += (_, _) => AddIgnoredWordFromBox();
            _addWord.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AddIgnoredWordFromBox(); } };
            var bOk = new RoundButton { Text = "Tayyor", Primary = true, Bounds = new Rectangle(378, 470, 120, 38) };
            bOk.Click += (_, _) => { Apply(); f.Hide(); };

            card.Controls.AddRange(new Control[] { _keepTutuq, _hashtags, l1, _excluded, l2, l3, _ignoredWords, _addWord, bAdd, bOk });
            f.Controls.Add(card);
            f.ResumeLayout(false);
            HideOnClose(f);
            f.VisibleChanged += (_, _) => { if (!f.Visible) Apply(); };
            _moreForm = f;
        }
        _moreForm.ShowDialog(this);
    }

    void ShowConverter()
    {
        if (_converterForm == null)
        {
            var f = Dialog("Matnni o'girish", new Size(640, 520));
            f.FormBorderStyle = FormBorderStyle.Sizable;
            f.MinimumSize = new Size(480, 400);
            f.MaximizeBox = true;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 5 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _input.Dock = DockStyle.Fill;
            _output.Dock = DockStyle.Fill;
            layout.Controls.Add(new Label { Text = "Matnni shu yerga yozing yoki qo'ying:", AutoSize = true, Margin = new Padding(0, 0, 0, 6) });
            layout.Controls.Add(_input);
            layout.Controls.Add(new Label { Text = "Natija (yuqorida tanlangan alifboda):", AutoSize = true, Margin = new Padding(0, 12, 0, 6) });
            layout.Controls.Add(_output);
            var bar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
            var bCopy = new RoundButton { Text = "Natijani nusxalash", Primary = true, Size = new Size(170, 38) };
            bCopy.Click += (_, _) => { if (_output.Text.Length > 0) Clipboard.SetText(_output.Text); };
            var bClear = new RoundButton { Text = "Tozalash", Size = new Size(110, 38), Margin = new Padding(10, 3, 3, 3) };
            bClear.Click += (_, _) => { _input.Clear(); _output.Clear(); };
            bar.Controls.AddRange(new Control[] { bCopy, bClear });
            layout.Controls.Add(bar);
            f.Controls.Add(layout);
            HideOnClose(f);
            _converterForm = f;
        }
        if (!_converterForm.Visible) _converterForm.Show(this);
        _converterForm.Activate();
    }

    void AddIgnoredWordFromBox()
    {
        var w = _addWord.Text.Trim();
        if (w.Length == 0) return;
        if (!_s.IgnoredWords.Contains(w, StringComparer.OrdinalIgnoreCase))
        {
            _s.IgnoredWords.Add(w);
            _s.Save();
            _loading = true;
            _ignoredWords.Text = string.Join(Environment.NewLine, _s.IgnoredWords);
            _loading = false;
        }
        _addWord.Clear();
        _status.Text = $"“{w}” endi o'girilmaydi.";
        DoConvert();
    }

    /// <summary>Hisobot matnini faqat buferga nusxalaydi — hech narsa avtomatik yuborilmaydi.</summary>
    void CopyReport()
    {
        var version = Application.ProductVersion.Split('+')[0];
        var words = _s.IgnoredWords.Count == 0 ? "(yo'q)" : string.Join(", ", _s.IgnoredWords);
        var text =
            "Ochiq Alifbo — xato haqida xabar\n" +
            $"Versiya: {version}\n" +
            $"O'girilmasin ro'yxatidagi so'zlarim: {words}\n" +
            "Muammo (shu yerga yozing — qaysi so'z qanday o'girildi, qanday bo'lishi kerak edi): \n";
        try { Clipboard.SetText(text); }
        catch { MessageBox.Show("Buferga nusxalab bo'lmadi, qayta urinib ko'ring.", "Ochiq Alifbo"); return; }
        MessageBox.Show("Nusxalandi. Shuni dasturchiga yuboring (Telegram'da Ctrl+V), muammoni bir-ikki so'z bilan yozib qo'ying.\n\n" +
                        "Faqat versiya va o'girilmasin ro'yxatingiz qo'shildi — yozgan matnlaringiz emas.", "Ochiq Alifbo", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ================= Trey =================

    void BuildTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Ochish", null, (_, _) => ShowMain());
        var toggle = new ToolStripMenuItem("Yoqilgan") { CheckOnClick = true };
        toggle.CheckedChanged += (_, _) => _enabled.Checked = toggle.Checked;
        _enabled.CheckedChanged += (_, _) => toggle.Checked = _enabled.Checked;
        menu.Items.Add(toggle);
        menu.Items.Add("Belgilangan matnni o'girish", null, (_, _) => _ = ConvertSelectionAsync());
        menu.Items.Add(new ToolStripSeparator());
        for (int i = 0; i < Targets.Length; i++)
        {
            int idx = i;
            menu.Items.Add(Targets[i].Title, null, (_, _) => _target.SelectedIndex = idx);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Xato haqida xabar berish", null, (_, _) => CopyReport());
        menu.Items.Add("Chiqish", null, (_, _) => { _quit = true; Close(); });

        _tray.Icon = Icon;
        _tray.Text = "Ochiq Alifbo";
        _tray.ContextMenuStrip = menu;
        _tray.Visible = true;
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };
    }

    void ShowMain()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    void OnClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_quit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true; // yopish = trey'ga yashirish
            Hide();
            _tray.ShowBalloonTip(2000, "Ochiq Alifbo", "Dastur fonda ishlayapti.", ToolTipIcon.Info);
            return;
        }
        UnregisterHotKey(Handle, HotkeyId);
        _watcher.Dispose();
        _selWatcher?.Dispose();
        _popup.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
    }

    // ================= Sozlamalarni yuklash/saqlash =================

    void LoadSettings()
    {
        _loading = true;
        _enabled.Checked = _s.Enabled;
        _target.SelectedIndex = Math.Max(0, Array.FindIndex(Targets, t => t.Value == _s.Target));
        _typing.Checked = _s.ReplaceWhileTyping;
        _startup.Checked = _s.RunAtStartup;
        _selButtons.Checked = _s.ShowSelectionButtons;
        _keepTutuq.Checked = _s.KeepTutuqAfterO;
        _hashtags.Checked = _s.ConvertHashtags;
        _excluded.Text = string.Join(Environment.NewLine, _s.ExcludedApps);
        _ignoredWords.Text = string.Join(Environment.NewLine, _s.IgnoredWords);
        _loading = false;
        UpdatePower();
        UpdateChoices();
    }

    void Apply()
    {
        if (_loading) return;
        _s.Enabled = _enabled.Checked;
        _s.Target = Targets[Math.Max(0, _target.SelectedIndex)].Value;
        _s.ReplaceWhileTyping = _typing.Checked;
        _s.ShowSelectionButtons = _selButtons.Checked;
        _s.KeepTutuqAfterO = _keepTutuq.Checked;
        _s.ConvertHashtags = _hashtags.Checked;
        _s.ExcludedApps = _excluded.Lines.Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        _s.IgnoredWords = _ignoredWords.Lines.Select(l => l.Trim()).Where(l => l.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (_s.RunAtStartup != _startup.Checked) { _s.RunAtStartup = _startup.Checked; try { Startup.Set(_s.RunAtStartup); } catch { } }
        _s.Save();
    }

    /// <summary>Backspace bilan bekor qilingan so'zni doimiy istisnolarga qo'shadi.</summary>
    void RememberWord(string word)
    {
        var w = word.Trim();
        if (w.Length == 0 || _s.IgnoredWords.Contains(w, StringComparer.OrdinalIgnoreCase)) return;
        // Hook chaqiruvini to'xtatmaslik uchun keyinroq bajaramiz.
        BeginInvoke(() =>
        {
            _s.IgnoredWords.Add(w);
            _s.Save();
            _loading = true;
            _ignoredWords.Text = string.Join(Environment.NewLine, _s.IgnoredWords);
            _loading = false;
            _status.Text = $"“{w}” endi o'girilmaydi (Qo'shimcha sozlamalardan o'chirsa bo'ladi).";
            if (!_learnBalloonShown)
            {
                _learnBalloonShown = true; // sessiyada faqat bir marta
                _tray.ShowBalloonTip(3000, "Ochiq Alifbo", $"'{w}' eslab qolindi, endi o'girilmaydi. Qo'shimcha sozlamalardan o'chirsa bo'ladi.", ToolTipIcon.Info);
            }
        });
    }

    void DoConvert()
    {
        if (_loading) return;
        _output.Text = Converter.Convert(_input.Text, Targets[Math.Max(0, _target.SelectedIndex)].Value, _s.ToOptions()).Text;
    }
}
