using OchiqAlifbo.Core;
using static OchiqAlifbo.App.Native;

namespace OchiqAlifbo.App;

internal sealed class MainForm : Form
{
    const int HotkeyId = 1;
    readonly Settings _s;
    readonly KeyboardWatcher _watcher;
    readonly NotifyIcon _tray = new();
    readonly CheckBox _enabled = new() { Text = "Yozganda avtomatik almashtirish", AutoSize = true };
    readonly ComboBox _target = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    readonly TextBox _input = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11) };
    readonly TextBox _output = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11), ReadOnly = true };
    readonly CheckBox _startup = new() { Text = "Windows bilan birga ishga tushsin", AutoSize = true };
    readonly CheckBox _selButtons = new() { Text = "Matn belgilanganda yonida tugmalar chiqsin (Yangi alifbo · Lotin · Kirill)", AutoSize = true };
    readonly SelectionPopup _popup = new();
    SelectionWatcher? _selWatcher;
    readonly CheckBox _keepTutuq = new() { Text = "ö dan keyingi tutuqni saqlash (möʼtabar)", AutoSize = true };
    readonly CheckBox _hashtags = new() { Text = "#heshteglarni ham o'girish", AutoSize = true };
    readonly TextBox _excluded = new() { Multiline = true, Height = 70, Dock = DockStyle.Top, ScrollBars = ScrollBars.Vertical };
    readonly TextBox _ignoredWords = new() { Multiline = true, Height = 90, Width = 420, ScrollBars = ScrollBars.Vertical };
    readonly Label _status = new() { AutoSize = true, ForeColor = Color.DimGray };
    bool _quit, _loading = true;

    static readonly (string Name, Script Value)[] Targets =
    {
        ("Yangi alifbo (ö, ğ, ş, ç)", Script.NewLatin),
        ("Eski lotin (oʻ, gʻ, sh, ch)", Script.OldLatin),
        ("Kirill", Script.Cyrillic),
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
                if (name != hotkeys[0].Name) _status.Text = $"Ctrl+Shift+Y band edi — belgilangan matnni o'girish: {name}";
                SetHotkeyName(name);
                return;
            }
        }
        _status.Text = "Ctrl+Shift+Y boshqa dastur tomonidan band. Trey menyusidagi “Belgilangan matnni o'girish” dan foydalaning.";
        SetHotkeyName("trey menyusi → “Belgilangan matnni o'girish”");
    }

    void SetHotkeyName(string name)
    {
        _hotkeyName = name;
        _hint.Text = "Istalgan dasturda yozing: so'z tugashi bilan (probel yoki tinish belgisi) almashadi. Almashgandan keyin darhol Backspace bossangiz — asl holiga qaytadi (ikki marta qaytarilgan so'z eslab qolinadi). " +
                     $"Belgilangan matnni o'girish: {name}. Yozganingiz hech qayerga yuborilmaydi va saqlanmaydi.";
        UpdateFeaturesText();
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

    void BuildUi()
    {
        ClientSize = new Size(780, 640);
        MinimumSize = new Size(620, 480);
        StartPosition = FormStartPosition.CenterScreen;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 10, 10, 0), WrapContents = true };
        top.Controls.Add(_enabled);
        top.Controls.Add(new Label { Text = "O'girish:", AutoSize = true, Margin = new Padding(20, 4, 4, 0) });
        foreach (var t in Targets) _target.Items.Add(t.Name);
        top.Controls.Add(_target);

        var hint = _hint;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var tabAbout = BuildAboutTab();
        var tabConv = new TabPage("O'girgich");
        var tabSet = new TabPage("Sozlamalar");

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        split.Panel1.Controls.Add(_input);
        split.Panel2.Controls.Add(_output);
        var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(4) };
        var bConvert = new Button { Text = "O'girish", AutoSize = true };
        var bCopy = new Button { Text = "Natijani nusxalash", AutoSize = true };
        var bSwap = new Button { Text = "Natijani yuqoriga olish", AutoSize = true };
        bConvert.Click += (_, _) => DoConvert();
        bCopy.Click += (_, _) => { if (_output.Text.Length > 0) Clipboard.SetText(_output.Text); };
        bSwap.Click += (_, _) => { _input.Text = _output.Text; _output.Clear(); };
        btns.Controls.AddRange(new Control[] { bConvert, bCopy, bSwap });
        _input.TextChanged += (_, _) => DoConvert();
        tabConv.Controls.Add(split);
        tabConv.Controls.Add(btns);

        var setFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12), AutoScroll = true };
        setFlow.Controls.Add(_selButtons);
        setFlow.Controls.Add(_startup);
        setFlow.Controls.Add(_keepTutuq);
        setFlow.Controls.Add(_hashtags);
        setFlow.Controls.Add(new Label { Text = "\nBu dasturlarda yozganda almashtirish o'chiq (har qatorga bittasi, masalan code.exe):", AutoSize = true });
        _excluded.Dock = DockStyle.None; _excluded.Width = 420;
        setFlow.Controls.Add(_excluded);
        setFlow.Controls.Add(new Label { Text = "\nHech qachon o'girilmaydigan so'zlar (har qatorga bittasi). Almashgandan keyin bir so'zni ikki marta Backspace bilan qaytarsangiz, u shu yerga o'zi qo'shiladi:", AutoSize = true });
        setFlow.Controls.Add(_ignoredWords);
        var bReport2 = new Button { Text = "Xato haqida xabar berish", AutoSize = true, Margin = new Padding(3, 10, 3, 3) };
        bReport2.Click += (_, _) => CopyReport();
        setFlow.Controls.Add(bReport2);
        var about = new LinkLabel { Text = "\nOchiq Alifbo — ochiq kodli, obunasiz va to'lovsiz. MIT litsenziyasi.", AutoSize = true };
        setFlow.Controls.Add(about);
        tabSet.Controls.Add(setFlow);

        tabs.TabPages.Add(tabAbout);
        tabs.TabPages.Add(tabConv);
        tabs.TabPages.Add(tabSet);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(10, 4, 10, 0) };
        bottom.Controls.Add(_status);

        Controls.Add(tabs);
        Controls.Add(hint);
        Controls.Add(top);
        Controls.Add(bottom);

        _enabled.CheckedChanged += (_, _) => Apply();
        _target.SelectedIndexChanged += (_, _) => { Apply(); DoConvert(); };
        _startup.CheckedChanged += (_, _) => Apply();
        _selButtons.CheckedChanged += (_, _) => { Apply(); if (!_selButtons.Checked) _popup.HideNow(); };
        _keepTutuq.CheckedChanged += (_, _) => { Apply(); DoConvert(); };
        _hashtags.CheckedChanged += (_, _) => { Apply(); DoConvert(); };
        _excluded.Leave += (_, _) => Apply();
        _ignoredWords.Leave += (_, _) => { Apply(); DoConvert(); };
        FormClosing += OnClosing;
        Shown += (_, _) => { _features.Select(0, 0); _features.ScrollToCaret(); };
    }

    // ---- "Imkoniyatlar" sahifasi ----

    readonly RichTextBox _features = new() { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = SystemColors.Window, Font = new Font("Segoe UI", 10.5f), DetectUrls = false };
    readonly Label _hint = new()
    {
        Dock = DockStyle.Top, AutoSize = false, Height = 66, Padding = new Padding(12, 6, 12, 0), ForeColor = Color.DimGray,
        Text = "Istalgan dasturda yozing: so'z tugashi bilan (probel yoki tinish belgisi) almashadi. Almashgandan keyin darhol Backspace bossangiz — asl holiga qaytadi (ikki marta qaytarilgan so'z eslab qolinadi).",
    };
    bool _learnBalloonShown;
    readonly TextBox _addWord = new() { Width = 200, PlaceholderText = "masalan: shop" };
    string _hotkeyName = "Ctrl+Shift+Y";

    TabPage BuildAboutTab()
    {
        var tab = new TabPage("Imkoniyatlar");
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6), WrapContents = true };
        var bAdd = new Button { Text = "O'girilmasin", AutoSize = true };
        var bReport = new Button { Text = "Xato haqida xabar berish", AutoSize = true };
        bAdd.Click += (_, _) => AddIgnoredWordFromBox();
        _addWord.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AddIgnoredWordFromBox(); } };
        bReport.Click += (_, _) => CopyReport();
        bar.Controls.Add(new Label { Text = "Noto'g'ri o'giriladigan so'z:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) });
        bar.Controls.Add(_addWord);
        bar.Controls.Add(bAdd);
        bar.Controls.Add(new Label { Width = 20 });
        bar.Controls.Add(bReport);
        tab.Controls.Add(_features);
        tab.Controls.Add(bar);
        UpdateFeaturesText();
        return tab;
    }

    void UpdateFeaturesText()
    {
        _features.Text =
            "Ochiq Alifbo nima qila oladi?\n\n" +
            "•  Istalgan dasturda yozganda avtomatik o'giradi — Telegram, brauzer (Google qidiruvi), Word, Claude va boshqalar. So'z tugashi bilan (probel, tinish belgisi, Enter) yangi alifboga o'tadi: shahar → şahar, o'zbek → özbek.\n" +
            "•  Xato almashsa — darhol Backspace bosing: so'z asliga qaytadi. Bir so'zni ikki marta shunday qaytarsangiz, dastur uni eslab qoladi va keyin hech qachon o'girmaydi (bir martalik Backspace — oddiy xato tuzatish deb hisoblanadi).\n" +
            $"•  Belgilangan matnni o'girish: {_hotkeyName} (hech narsa belgilanmagan bo'lsa — kursordan oldingi so'z). Word/HTML formatlari saqlanadi.\n" +
            "•  Istalgan dasturda matnni sichqoncha bilan belgilang (yoki so'zni ikki marta bosing) — yonida “Yangi alifbo · Lotin · Kirill” tugmalari chiqadi. Birini bossangiz, belgilangan matn o'sha alifboga o'girilib, o'rniga yoziladi. O'chirish: Sozlamalar.\n" +
            "•  Uch yo'nalish: yangi lotin (ö, ğ, ş, ç), eski lotin (oʻ, gʻ, sh, ch) va kirill.\n" +
            "•  Inglizcha so'z va gaplarga tegmaydi: shop, shopping, check, chat…\n" +
            "•  Havola, e-pochta, @username, #teg, `kod`, iPhone kabi so'zlar o'zgarmaydi. Ruscha matnga tegmaydi.\n" +
            "•  Parol maydonlarida va istisno dasturlarda (Bloknot, VS Code, terminal…) ishlamaydi.\n" +
            "•  Yozganingiz hech qayerga yuborilmaydi va saqlanmaydi. Internet kerak emas. Obunasiz va to'lovsiz, ochiq kodli (MIT).\n\n" +
            "Qanday ishlatiladi?\n\n" +
            "Dasturni bir marta oching — u soat yonidagi treyda turadi. Oynani yopsangiz ham ishlayveradi. Odatdagidek yozavering. " +
            "O'chirish/yoqish va chiqish — trey belgisida o'ng tugma. Kompyuter yonganda o'zi ishga tushishi uchun: Sozlamalar → \"Windows bilan birga ishga tushsin\".\n\n" +
            "Xato topdingizmi? Noto'g'ri o'giriladigan so'zni pastdagi maydonga yozib \"O'girilmasin\" bosing. " +
            "Dasturchiga xabar berish uchun \"Xato haqida xabar berish\" ni bosing — matn nusxalanadi, uni Telegram'da yuborasiz.";
        _features.SelectAll();
        _features.SelectionIndent = 8;
        foreach (var h in new[] { "Ochiq Alifbo nima qila oladi?", "Qanday ishlatiladi?" })
        {
            int i = _features.Text.IndexOf(h, StringComparison.Ordinal);
            if (i < 0) continue;
            _features.Select(i, h.Length);
            _features.SelectionFont = new Font(_features.Font.FontFamily, 12f, FontStyle.Bold);
        }
        _features.Select(0, 0);
        _features.ScrollToCaret();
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
        foreach (var t in Targets)
        {
            var (name, value) = t;
            menu.Items.Add(name, null, (_, _) => _target.SelectedIndex = Array.FindIndex(Targets, x => x.Value == value));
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

    void LoadSettings()
    {
        _loading = true;
        _enabled.Checked = _s.Enabled;
        _target.SelectedIndex = Math.Max(0, Array.FindIndex(Targets, t => t.Value == _s.Target));
        _startup.Checked = _s.RunAtStartup;
        _selButtons.Checked = _s.ShowSelectionButtons;
        _keepTutuq.Checked = _s.KeepTutuqAfterO;
        _hashtags.Checked = _s.ConvertHashtags;
        _excluded.Text = string.Join(Environment.NewLine, _s.ExcludedApps);
        _ignoredWords.Text = string.Join(Environment.NewLine, _s.IgnoredWords);
        _loading = false;
    }

    void Apply()
    {
        if (_loading) return;
        _s.Enabled = _enabled.Checked;
        _s.Target = Targets[Math.Max(0, _target.SelectedIndex)].Value;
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
            _status.Text = $"“{w}” endi o'girilmaydi (Sozlamalar'dan o'chirsa bo'ladi).";
            if (!_learnBalloonShown)
            {
                _learnBalloonShown = true; // sessiyada faqat bir marta
                _tray.ShowBalloonTip(3000, "Ochiq Alifbo", $"'{w}' eslab qolindi, endi o'girilmaydi. Sozlamalar'dan o'chirsa bo'ladi.", ToolTipIcon.Info);
            }
        });
    }

    void DoConvert()
    {
        if (_loading) return;
        _output.Text = Converter.Convert(_input.Text, Targets[Math.Max(0, _target.SelectedIndex)].Value, _s.ToOptions()).Text;
    }
}
