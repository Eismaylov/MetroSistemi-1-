using System.Drawing;

namespace MetroSistemi;

public class MainForm : Form
{
    readonly MetroNetwork net = new();
    readonly AppData data = AppData.Load();

    ComboBox cbFrom, cbTo;
    MapPanel map;
    Label lblRoute, lblClock, lblTotal, lblBalance, lblRevenue;
    ComboBox cbType, cbPay, cbSchLine, cbSchStation;
    NumericUpDown nudQty, nudTopUp;
    TextBox txtPayCard, txtCardNo, txtOwner;
    DataGridView dgSales, dgCards;
    ListBox lstTrains;
    RouteResult current;

    const decimal PriceAdult = 0.40m, PriceStudent = 0.20m, PriceChild = 0.00m;

    public MainForm()
    {
        Text = "Metro İdarəetmə Sistemi";
        Size = new Size(1220, 780);
        MinimumSize = new Size(1000, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(240, 243, 248);

        BuildTop();
        BuildTabs();

        var names = net.Stations.Keys.OrderBy(x => x).ToArray();
        cbFrom.Items.AddRange(names);
        cbTo.Items.AddRange(names);
        cbSchStation.Items.AddRange(names);
        cbSchLine.Items.AddRange(net.Lines.Keys.ToArray());
        cbSchLine.SelectedIndex = 0;
        cbSchStation.SelectedIndex = 0;

        RefreshSales();
        RefreshCards();

        var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (s, e) => lblClock.Text = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");
        timer.Start();
    }

    // ------------------------------------------------ Üst panel
    void BuildTop()
    {
        var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(0, 90, 170) };
        Controls.Add(top);

        top.Controls.Add(Lbl("Haradan:", 12, 16, Color.White));
        cbFrom = new ComboBox { Left = 88, Top = 12, Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        top.Controls.Add(cbFrom);

        var btnSwap = new Button { Text = "⇄", Left = 286, Top = 11, Width = 40, Height = 30, BackColor = Color.White };
        btnSwap.Click += (s, e) =>
        {
            int a = cbFrom.SelectedIndex; cbFrom.SelectedIndex = cbTo.SelectedIndex; cbTo.SelectedIndex = a;
        };
        top.Controls.Add(btnSwap);

        top.Controls.Add(Lbl("Hara:", 340, 16, Color.White));
        cbTo = new ComboBox { Left = 390, Top = 12, Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        top.Controls.Add(cbTo);

        var btnBg = new Button { Text = "Fon şəkli yüklə", Left = 600, Top = 10, Width = 140, Height = 32, BackColor = Color.White };
        btnBg.Click += (s, e) =>
        {
            using var dlg = new OpenFileDialog { Filter = "Şəkillər|*.jpg;*.jpeg;*.png;*.bmp" };
            if (dlg.ShowDialog() == DialogResult.OK) { map.Bg = Image.FromFile(dlg.FileName); map.Invalidate(); }
        };
        top.Controls.Add(btnBg);

        var btnClr = new Button { Text = "Fonu təmizlə", Left = 748, Top = 10, Width = 120, Height = 32, BackColor = Color.White };
        btnClr.Click += (s, e) => { map.Bg = null; map.Invalidate(); };
        top.Controls.Add(btnClr);

        lblClock = new Label { AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right, Top = 16, Left = 940 };
        top.Controls.Add(lblClock);

        cbFrom.SelectedIndexChanged += (s, e) => UpdateRoute();
        cbTo.SelectedIndexChanged += (s, e) => UpdateRoute();
    }

    // ------------------------------------------------ Tablar
    void BuildTabs()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        Controls.Add(tabs);
        tabs.BringToFront();

        var tMap = new TabPage("🗺 Metro xəritəsi");
        var tTicket = new TabPage("🎫 Bilet satışı");
        var tCard = new TabPage("💳 BakıKart");
        var tSch = new TabPage("🚇 Qatar cədvəli");
        var tHist = new TabPage("📋 Satış tarixçəsi");
        tabs.TabPages.AddRange(new[] { tMap, tTicket, tCard, tSch, tHist });

        // --- Xəritə
        map = new MapPanel { Dock = DockStyle.Fill, Net = net };
        map.StationClicked += (st, btn) =>
        {
            if (btn == MouseButtons.Left) cbFrom.SelectedItem = st.Name;
            else if (btn == MouseButtons.Right) cbTo.SelectedItem = st.Name;
        };
        lblRoute = new Label
        {
            Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(10),
            BackColor = Color.White, Text = "Xəritədən stansiya seçin və ya yuxarıdakı siyahılardan istifadə edin."
        };
        tMap.Controls.Add(map);
        tMap.Controls.Add(lblRoute);

        BuildTicketTab(tTicket);
        BuildCardTab(tCard);
        BuildScheduleTab(tSch);

        // --- Tarixçə
        dgSales = NewGrid();
        lblRevenue = new Label { Dock = DockStyle.Bottom, Height = 36, Font = new Font("Segoe UI", 11, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        tHist.Controls.Add(dgSales);
        tHist.Controls.Add(lblRevenue);
    }

    void BuildTicketTab(TabPage t)
    {
        t.BackColor = Color.White;
        t.Controls.Add(Lbl("Bilet növü:", 30, 30));
        cbType = new ComboBox { Left = 160, Top = 26, Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        cbType.Items.AddRange(new object[] { "Tam bilet (0.40 AZN)", "Tələbə (0.20 AZN)", "Uşaq (pulsuz)" });
        cbType.SelectedIndex = 0;
        t.Controls.Add(cbType);

        t.Controls.Add(Lbl("Say:", 30, 76));
        nudQty = new NumericUpDown { Left = 160, Top = 72, Width = 80, Minimum = 1, Maximum = 20, Value = 1 };
        t.Controls.Add(nudQty);

        t.Controls.Add(Lbl("Ödəniş:", 30, 122));
        cbPay = new ComboBox { Left = 160, Top = 118, Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        cbPay.Items.AddRange(new object[] { "Nağd", "BakıKart" });
        cbPay.SelectedIndex = 0;
        t.Controls.Add(cbPay);

        t.Controls.Add(Lbl("Kart nömrəsi:", 30, 168));
        txtPayCard = new TextBox { Left = 160, Top = 164, Width = 240, Enabled = false };
        t.Controls.Add(txtPayCard);

        lblTotal = new Label { Left = 30, Top = 220, AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.FromArgb(0, 90, 170) };
        t.Controls.Add(lblTotal);

        var btn = new Button { Text = "Bilet sat", Left = 30, Top = 280, Width = 370, Height = 48, BackColor = Color.FromArgb(0, 120, 60), ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold) };
        btn.Click += (s, e) => SellTicket();
        t.Controls.Add(btn);

        cbPay.SelectedIndexChanged += (s, e) => txtPayCard.Enabled = cbPay.Text == "BakıKart";
        cbType.SelectedIndexChanged += (s, e) => UpdateTotal();
        nudQty.ValueChanged += (s, e) => UpdateTotal();
        UpdateTotal();
    }

    void BuildCardTab(TabPage t)
    {
        t.BackColor = Color.White;
        t.Controls.Add(Lbl("Sahibi:", 30, 30));
        txtOwner = new TextBox { Left = 160, Top = 26, Width = 220 };
        t.Controls.Add(txtOwner);

        var btnNew = new Button { Text = "Yeni kart yarat", Left = 400, Top = 24, Width = 160, Height = 32 };
        btnNew.Click += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(txtOwner.Text)) { MessageBox.Show("Sahibinin adını yazın."); return; }
            var c = new Card { Id = new Random().Next(10000000, 99999999).ToString(), Owner = txtOwner.Text.Trim(), Balance = 0 };
            data.Cards.Add(c); data.Save(); RefreshCards();
            txtCardNo.Text = c.Id; txtOwner.Clear();
            MessageBox.Show("Kart yaradıldı. Nömrə: " + c.Id);
        };
        t.Controls.Add(btnNew);

        t.Controls.Add(Lbl("Kart nömrəsi:", 30, 82));
        txtCardNo = new TextBox { Left = 160, Top = 78, Width = 220 };
        t.Controls.Add(txtCardNo);

        t.Controls.Add(Lbl("Məbləğ (AZN):", 30, 128));
        nudTopUp = new NumericUpDown { Left = 160, Top = 124, Width = 120, Minimum = 0.5m, Maximum = 200, DecimalPlaces = 2, Increment = 0.5m, Value = 5 };
        t.Controls.Add(nudTopUp);

        var btnTop = new Button { Text = "Balansı artır", Left = 400, Top = 120, Width = 160, Height = 32 };
        btnTop.Click += (s, e) =>
        {
            var c = data.Cards.FirstOrDefault(x => x.Id == txtCardNo.Text.Trim());
            if (c == null) { MessageBox.Show("Kart tapılmadı."); return; }
            c.Balance += nudTopUp.Value; data.Save(); RefreshCards();
            lblBalance.Text = $"Balans: {c.Balance:0.00} AZN";
        };
        t.Controls.Add(btnTop);

        var btnChk = new Button { Text = "Balansı yoxla", Left = 570, Top = 120, Width = 160, Height = 32 };
        btnChk.Click += (s, e) =>
        {
            var c = data.Cards.FirstOrDefault(x => x.Id == txtCardNo.Text.Trim());
            lblBalance.Text = c == null ? "Kart tapılmadı." : $"{c.Owner}: {c.Balance:0.00} AZN";
        };
        t.Controls.Add(btnChk);

        lblBalance = new Label { Left = 30, Top = 170, AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.FromArgb(0, 90, 170) };
        t.Controls.Add(lblBalance);

        dgCards = NewGrid();
        dgCards.Dock = DockStyle.None;
        dgCards.Left = 30; dgCards.Top = 215; dgCards.Width = 700; dgCards.Height = 360;
        t.Controls.Add(dgCards);
    }

    void BuildScheduleTab(TabPage t)
    {
        t.BackColor = Color.White;
        t.Controls.Add(Lbl("Xətt:", 30, 30));
        cbSchLine = new ComboBox { Left = 120, Top = 26, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        t.Controls.Add(cbSchLine);
        t.Controls.Add(Lbl("Stansiya:", 340, 30));
        cbSchStation = new ComboBox { Left = 430, Top = 26, Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
        t.Controls.Add(cbSchStation);

        var btn = new Button { Text = "Növbəti qatarlar", Left = 670, Top = 24, Width = 170, Height = 32 };
        btn.Click += (s, e) => ShowTrains();
        t.Controls.Add(btn);

        lstTrains = new ListBox { Left = 30, Top = 80, Width = 810, Height = 450, Font = new Font("Consolas", 12) };
        t.Controls.Add(lstTrains);
        t.Controls.Add(new Label { Left = 30, Top = 540, AutoSize = true, ForeColor = Color.Gray, Text = "İntervallar: 07:00-10:00 və 17:00-20:00 arası 4 dəq, digər vaxtlarda 8 dəq. Hərəkət 06:00-24:00." });
    }

    // ------------------------------------------------ Məntiq
    void UpdateRoute()
    {
        current = null;
        map.From = cbFrom.SelectedItem == null ? null : net.Stations[(string)cbFrom.SelectedItem];
        map.To = cbTo.SelectedItem == null ? null : net.Stations[(string)cbTo.SelectedItem];
        map.Route = null;

        if (map.From != null && map.To != null && map.From != map.To)
        {
            current = net.FindRoute(map.From, map.To);
            if (current != null)
            {
                map.Route = current.Path;
                lblRoute.Text = $"Marşrut: {map.From.Name} → {map.To.Name}   |   Stansiya: {current.Stops}   |   Xətt dəyişmə: {current.Transfers}   |   Təxmini vaxt: {current.Minutes} dəq\n" +
                                string.Join(" → ", current.Path.Select(p => p.Name));
            }
        }
        else lblRoute.Text = "Başlanğıc və təyinat stansiyasını seçin.";
        map.Invalidate();
    }

    decimal UnitPrice() => cbType.SelectedIndex switch { 0 => PriceAdult, 1 => PriceStudent, _ => PriceChild };

    void UpdateTotal() => lblTotal.Text = $"Cəmi: {UnitPrice() * nudQty.Value:0.00} AZN";

    void SellTicket()
    {
        if (cbFrom.SelectedItem == null || cbTo.SelectedItem == null || cbFrom.Text == cbTo.Text)
        {
            MessageBox.Show("Yuxarıdan fərqli başlanğıc və təyinat stansiyası seçin.");
            return;
        }
        decimal total = UnitPrice() * nudQty.Value;
        if (cbPay.Text == "BakıKart")
        {
            var c = data.Cards.FirstOrDefault(x => x.Id == txtPayCard.Text.Trim());
            if (c == null) { MessageBox.Show("Kart tapılmadı."); return; }
            if (c.Balance < total) { MessageBox.Show($"Balans kifayət deyil. Mövcud: {c.Balance:0.00} AZN"); return; }
            c.Balance -= total;
            RefreshCards();
        }
        var sale = new Sale
        {
            Date = DateTime.Now, From = cbFrom.Text, To = cbTo.Text,
            Type = cbType.Text, Qty = (int)nudQty.Value, Total = total, Payment = cbPay.Text
        };
        data.Sales.Add(sale);
        data.Save();
        RefreshSales();
        MessageBox.Show($"Bilet satıldı!\n\n{sale.From} → {sale.To}\nSay: {sale.Qty}\nÖdəniş: {sale.Payment}\nCəmi: {sale.Total:0.00} AZN" +
                        (current != null ? $"\nTəxmini yol: {current.Minutes} dəq" : ""), "Çek");
    }

    void ShowTrains()
    {
        lstTrains.Items.Clear();
        string line = cbSchLine.Text;
        var st = net.Stations[cbSchStation.Text];
        var list = net.Lines[line];
        int idx = list.IndexOf(st);
        if (idx < 0) { lstTrains.Items.Add("Bu stansiya seçilmiş xəttdə yoxdur."); return; }

        var now = DateTime.Now; var day = now.Date;
        var res = new List<(DateTime t, string dir)>();
        for (int d = 0; d < 2; d++)
        {
            int off = (d == 0 ? idx : list.Count - 1 - idx) * 2;
            string dest = d == 0 ? list[^1].Name : list[0].Name;
            var t = day.AddHours(6);
            while (t < day.AddHours(24))
            {
                var arr = t.AddMinutes(off);
                if (arr >= now) res.Add((arr, dest));
                int h = t.Hour;
                t = t.AddMinutes((h >= 7 && h < 10) || (h >= 17 && h < 20) ? 4 : 8);
            }
        }
        var next = res.OrderBy(x => x.t).Take(12).ToList();
        if (next.Count == 0) { lstTrains.Items.Add("Bu gün üçün qatar qalmayıb."); return; }
        foreach (var n in next)
        {
            int mins = (int)Math.Ceiling((n.t - now).TotalMinutes);
            lstTrains.Items.Add($"{n.t:HH:mm}   →  {n.dir,-22}  ({mins} dəq sonra)");
        }
    }

    void RefreshSales()
    {
        dgSales.DataSource = null;
        dgSales.DataSource = data.Sales.OrderByDescending(x => x.Date).ToList();
        lblRevenue.Text = $"  Satılan bilet: {data.Sales.Sum(x => x.Qty)}     Ümumi gəlir: {data.Sales.Sum(x => x.Total):0.00} AZN";
    }

    void RefreshCards()
    {
        dgCards.DataSource = null;
        dgCards.DataSource = data.Cards.ToList();
    }

    // ------------------------------------------------ Köməkçi
    static Label Lbl(string text, int x, int y, Color? color = null) =>
        new Label { Text = text, Left = x, Top = y, AutoSize = true, ForeColor = color ?? Color.Black };

    static DataGridView NewGrid() => new DataGridView
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
}
