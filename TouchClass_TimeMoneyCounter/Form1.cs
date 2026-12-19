using System.Diagnostics;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text;

namespace TouchClass_TimeMoneyCounter;

public partial class Form1 : Form
{
    private readonly Stopwatch stopwatch = new();
    private readonly System.Windows.Forms.Timer timer1 = new() { Interval = 10 };
    private readonly System.Windows.Forms.Timer clockTimer = new() { Interval = 1000 };
    private readonly PersianCalendar persianCalendar = new();
    private readonly List<SessionEvent> sessionEvents = new();

    private NumericUpDown numRate = null!;
    private TextBox txtTitle = null!;
    private Label lblTime = null!;
    private Label lblAmount = null!;
    private Label lblPersianDateTime = null!;
    private Label lblRunState = null!;
    private Button btnStartPause = null!;
    private Button btnReset = null!;
    private Button btnSave = null!;
    private Button btnPin = null!;

    private bool running;
    private bool isRateLocked;
    private bool changingRateInternally;
    private decimal totalRateBeforeChange;
    private const string TitlePlaceholder = "نام استاد";
    private static readonly Color BackgroundColor = Color.FromArgb(12, 16, 25);
    private static readonly Color SurfaceColor = Color.FromArgb(21, 28, 41);
    private static readonly Color SurfaceLightColor = Color.FromArgb(28, 38, 55);
    private static readonly Color AccentColor = Color.FromArgb(45, 154, 255);
    private static readonly Color TextColor = Color.FromArgb(235, 242, 252);
    private static readonly Color MutedColor = Color.FromArgb(139, 158, 183);

    private static readonly string[] PersianDays =
    {
        "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه"
    };

    public Form1()
    {
        InitializeComponent();
        BuildInterface();

        timer1.Tick += Timer1_Tick;
        clockTimer.Tick += (_, _) => UpdatePersianDateTime();
        clockTimer.Start();
        UpdatePersianDateTime();
        UpdateAmount();
    }

    private void BuildInterface()
    {
        Text = "زمان‌سنج تاچ کلاس";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(520, 650);
        Size = new Size(600, 760);
        BackColor = BackgroundColor;
        ForeColor = TextColor;
        Font = new Font("Segoe UI", 10F);
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(22),
            BackColor = BackgroundColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = BackgroundColor };
        var brand = MakeLabel("TOUCH CLASS  /  TIME TRACKER", 10, FontStyle.Bold, MutedColor);
        brand.Location = new Point(2, 4);
        brand.Size = new Size(400, 22);
        brand.RightToLeft = RightToLeft.No;
        var heading = MakeLabel("زمان‌سنج تاچ کلاس", 19, FontStyle.Bold, TextColor);
        heading.Location = new Point(0, 27);
        heading.Size = new Size(400, 36);
        lblPersianDateTime = MakeLabel("", 9, FontStyle.Regular, MutedColor);
        lblPersianDateTime.Location = new Point(0, 62);
        lblPersianDateTime.Size = new Size(500, 20);
        header.Controls.AddRange(new Control[] { brand, heading, lblPersianDateTime });
        root.Controls.Add(header, 0, 0);

        var inputCard = CreateCard();
        var nameCaption = MakeLabel("نام استاد / عنوان جلسه", 9, FontStyle.Bold, MutedColor);
        nameCaption.Location = new Point(18, 12);
        nameCaption.Size = new Size(500, 22);
        txtTitle = new TextBox
        {
            Text = TitlePlaceholder,
            Font = new Font("Segoe UI", 12F),
            ForeColor = MutedColor,
            BackColor = SurfaceLightColor,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Right,
            Location = new Point(18, 39),
            Size = new Size(500, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        txtTitle.Enter += (_, _) =>
        {
            if (txtTitle.Text == TitlePlaceholder)
            {
                txtTitle.Clear();
                txtTitle.ForeColor = TextColor;
            }
        };
        txtTitle.Leave += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                txtTitle.Text = TitlePlaceholder;
                txtTitle.ForeColor = MutedColor;
            }
        };

        var rateCaption = MakeLabel("هزینه هر دقیقه (تومان)", 9, FontStyle.Bold, MutedColor);
        rateCaption.Location = new Point(18, 82);
        rateCaption.Size = new Size(220, 20);
        numRate = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 1000000000000M,
            ThousandsSeparator = true,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = TextColor,
            BackColor = SurfaceLightColor,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(250, 78),
            Size = new Size(266, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        numRate.ValueChanged += NumRate_ValueChanged;
        inputCard.Controls.AddRange(new Control[] { nameCaption, txtTitle, rateCaption, numRate });
        root.Controls.Add(inputCard, 0, 1);

        var timeCard = CreateCard();
        var timeCaption = MakeLabel("مدت زمان جلسه", 10, FontStyle.Bold, MutedColor);
        timeCaption.Location = new Point(20, 15);
        timeCaption.Size = new Size(300, 22);
        lblRunState = MakeLabel("آماده شروع", 9, FontStyle.Bold, AccentColor);
        lblRunState.Location = new Point(20, 42);
        lblRunState.Size = new Size(200, 20);
        lblTime = MakeLabel("00:00:00:00", 34, FontStyle.Bold, TextColor);
        lblTime.RightToLeft = RightToLeft.No;
        lblTime.TextAlign = ContentAlignment.MiddleCenter;
        lblTime.Location = new Point(15, 65);
        lblTime.Size = new Size(510, 72);
        timeCard.Controls.AddRange(new Control[] { timeCaption, lblRunState, lblTime });
        root.Controls.Add(timeCard, 0, 2);

        var amountCard = CreateCard();
        var amountCaption = MakeLabel("مبلغ قابل پرداخت", 10, FontStyle.Bold, MutedColor);
        amountCaption.Location = new Point(20, 14);
        amountCaption.Size = new Size(300, 22);
        lblAmount = MakeLabel("۰ تومان", 27, FontStyle.Bold, Color.FromArgb(89, 190, 255));
        lblAmount.Location = new Point(18, 40);
        lblAmount.Size = new Size(500, 62);
        lblAmount.TextAlign = ContentAlignment.MiddleCenter;
        amountCard.Controls.AddRange(new Control[] { amountCaption, lblAmount });
        root.Controls.Add(amountCard, 0, 3);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = BackgroundColor,
            Padding = new Padding(0, 8, 0, 0)
        };
        btnStartPause = MakeButton("شروع", AccentColor, Color.White);
        btnStartPause.Click += BtnStartPause_Click;
        btnReset = MakeButton("مجدد", Color.FromArgb(174, 76, 91), Color.White);
        btnReset.Click += BtnReset_Click;
        btnSave = MakeButton("ذخیره گزارش", SurfaceLightColor, TextColor);
        btnSave.Click += (_, _) => SaveReportOrScreenshot();
        btnPin = MakeButton("سنجاق", SurfaceLightColor, TextColor);
        btnPin.Click += (_, _) =>
        {
            TopMost = !TopMost;
            btnPin.Text = TopMost ? "لغو سنجاق" : "سنجاق";
            btnPin.ForeColor = TopMost ? Color.FromArgb(89, 190, 255) : TextColor;
        };
        actions.Controls.AddRange(new Control[] { btnPin, btnSave, btnReset, btnStartPause });
        root.Controls.Add(actions, 0, 4);

        var footer = MakeLabel("هر پنجره یک جلسه و زمان‌سنج مستقل دارد.", 8, FontStyle.Regular, MutedColor);
        footer.TextAlign = ContentAlignment.MiddleCenter;
        footer.Dock = DockStyle.Fill;
        root.Controls.Add(footer, 0, 5);

        Resize += (_, _) =>
        {
            lblTime.Font = new Font("Segoe UI", Math.Max(24F, Math.Min(38F, Width / 16F)), FontStyle.Bold);
        };
    }

    private static Panel CreateCard() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = SurfaceColor,
        Margin = new Padding(0, 5, 0, 8),
        Padding = new Padding(14)
    };

    private static Label MakeLabel(string text, float size, FontStyle style, Color color) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", size, style),
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoEllipsis = true
    };

    private static Button MakeButton(string text, Color backColor, Color foreColor) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 10F, FontStyle.Bold),
        BackColor = backColor,
        ForeColor = foreColor,
        FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderSize = 1, BorderColor = Color.FromArgb(55, 75, 101) },
        Size = new Size(118, 48),
        Margin = new Padding(5, 0, 5, 0),
        Cursor = Cursors.Hand,
        UseVisualStyleBackColor = false
    };

    private void Timer1_Tick(object? sender, EventArgs e)
    {
        lblTime.Text = stopwatch.Elapsed.ToString(@"hh\:mm\:ss\:ff");
        UpdateAmount();
    }

    private void UpdateAmount()
    {
        decimal total = (decimal)stopwatch.Elapsed.TotalMinutes * numRate.Value;
        lblAmount.Text = $"{total:N0} تومان";
    }

    private void BtnStartPause_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtTitle.Text) || txtTitle.Text == TitlePlaceholder)
        {
            MessageBox.Show("لطفاً نام استاد یا عنوان جلسه را وارد کنید.", "اطلاعات ناقص",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtTitle.Focus();
            return;
        }

        if (numRate.Value <= 0)
        {
            MessageBox.Show("لطفاً هزینه هر دقیقه را وارد کنید.", "اطلاعات ناقص",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            numRate.Focus();
            return;
        }

        if (!running)
        {
            var now = DateTime.Now;
            if (stopwatch.Elapsed == TimeSpan.Zero)
                sessionEvents.Add(new SessionEvent(now, "شروع"));
            else
                sessionEvents.Add(new SessionEvent(now, "ادامه"));

            totalRateBeforeChange = numRate.Value;
            isRateLocked = true;
            stopwatch.Start();
            timer1.Start();
            running = true;
            btnStartPause.Text = "وقفه";
            lblRunState.Text = "در حال محاسبه";
            lblRunState.ForeColor = Color.FromArgb(80, 210, 155);
        }
        else
        {
            sessionEvents.Add(new SessionEvent(DateTime.Now, "وقفه"));
            stopwatch.Stop();
            timer1.Stop();
            running = false;
            btnStartPause.Text = "ادامه";
            lblRunState.Text = "جلسه متوقف است";
            lblRunState.ForeColor = Color.FromArgb(255, 190, 90);
        }
    }

    private void NumRate_ValueChanged(object? sender, EventArgs e)
    {
        if (changingRateInternally) return;
        if (isRateLocked)
        {
            changingRateInternally = true;
            numRate.Value = totalRateBeforeChange;
            changingRateInternally = false;
            System.Media.SystemSounds.Beep.Play();
            return;
        }

        totalRateBeforeChange = numRate.Value;
        UpdateAmount();
    }

    private void BtnReset_Click(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(
            "آیا می‌خواهید گزارش این جلسه ذخیره شود؟",
            "پایان و بازنشانی جلسه",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);

        if (result == DialogResult.Cancel) return;
        if (result == DialogResult.Yes) SaveReportOrScreenshot();

        ResetSession();
    }

    private void ResetSession()
    {
        timer1.Stop();
        stopwatch.Reset();
        running = false;
        isRateLocked = false;
        totalRateBeforeChange = 0;
        sessionEvents.Clear();

        changingRateInternally = true;
        numRate.Value = 0;
        changingRateInternally = false;

        lblTime.Text = "00:00:00:00";
        lblAmount.Text = "۰ تومان";
        btnStartPause.Text = "شروع";
        lblRunState.Text = "آماده شروع";
        lblRunState.ForeColor = AccentColor;
        UpdateAmount();
    }

    private void UpdatePersianDateTime()
    {
        var now = DateTime.Now;
        var day = PersianDays[(int)persianCalendar.GetDayOfWeek(now)];
        lblPersianDateTime.Text =
            $"{day}  |  {persianCalendar.GetYear(now):0000}/{persianCalendar.GetMonth(now):00}/{persianCalendar.GetDayOfMonth(now):00}  |  {now:HH:mm:ss}";
    }

    private string BuildReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("================================");
        sb.AppendLine("گزارش زمان و مبلغ - تاچ کلاس");
        sb.AppendLine("================================");
        sb.AppendLine($"عنوان جلسه: {txtTitle.Text}");
        sb.AppendLine($"هزینه هر دقیقه: {totalRateBeforeChange:N0} تومان");
        sb.AppendLine();

        foreach (var item in sessionEvents)
            sb.AppendLine($"{item.Type}: {ToPersianDateTime(item.Time)}");

        sb.AppendLine();
        sb.AppendLine($"مدت زمان نهایی: {stopwatch.Elapsed:hh\\:mm\\:ss}");
        sb.AppendLine($"مبلغ نهایی: {lblAmount.Text}");
        return sb.ToString();
    }

    private static string ToPersianDateTime(DateTime value)
    {
        var pc = new PersianCalendar();
        var day = PersianDays[(int)pc.GetDayOfWeek(value)];
        return $"{day} | {pc.GetYear(value):0000}/{pc.GetMonth(value):00}/{pc.GetDayOfMonth(value):00} | {value:HH:mm:ss}";
    }

    private void SaveReportOrScreenshot()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "گزارش متنی (*.txt)|*.txt|تصویر PNG (*.png)|*.png|تصویر JPG (*.jpg)|*.jpg",
            FilterIndex = 1,
            FileName = $"TouchClass_Report_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
        if (extension == ".txt")
        {
            File.WriteAllText(dialog.FileName, BuildReport(), Encoding.UTF8);
        }
        else if (extension is ".png" or ".jpg" or ".jpeg")
        {
            using var bitmap = new Bitmap(ClientSize.Width, ClientSize.Height);
            DrawToBitmap(bitmap, new Rectangle(Point.Empty, ClientSize));
            bitmap.Save(dialog.FileName, extension == ".png" ? ImageFormat.Png : ImageFormat.Jpeg);
        }
        else
        {
            MessageBox.Show("فرمت فایل پشتیبانی نمی‌شود.", "خطا",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        MessageBox.Show("گزارش با موفقیت ذخیره شد.", "ذخیره گزارش",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing &&
            (stopwatch.Elapsed > TimeSpan.Zero || sessionEvents.Count > 0))
        {
            var result = MessageBox.Show(
                "آیا می‌خواهید پیش از بستن برنامه، گزارش جلسه ذخیره شود؟",
                "بستن زمان‌سنج",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }

            if (result == DialogResult.Yes)
                SaveReportOrScreenshot();
        }

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer1.Stop();
        clockTimer.Stop();
        timer1.Dispose();
        clockTimer.Dispose();
        base.OnFormClosed(e);
    }

    private sealed record SessionEvent(DateTime Time, string Type);
}
