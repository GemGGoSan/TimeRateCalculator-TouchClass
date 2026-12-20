using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.IO;
using System.Diagnostics.Tracing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text.Json;
using static TouchClass_TimeMoneyCounter.Form1;


namespace TouchClass_TimeMoneyCounter
{
    public partial class Form1 : Form
    {
        private Stopwatch stopwatch = new Stopwatch();
        private TimeSpan elapsedTime = TimeSpan.Zero;
        private bool running = false;
        private readonly PrivateFontCollection privateFonts = new PrivateFontCollection();
        private FontFamily? vazirmatnFamily;
        private Button btnRestore = null!;
        private Label lblSessionTimes = null!;
        private Label lblFinalCaption = null!;
        private Label lblCurrency = null!;
        private ToolTip appToolTip = null!;
        private readonly List<CheckBox> categoryChecks = new List<CheckBox>();
        private string currentCategory = "";
        private bool updatingCategory = false;
        private bool restoringRecovery = false;
        private bool initializingForm = true;
        private readonly string recoveryDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TouchClass_TimeMoneyCounter", "Recovery");
        private string recoverySessionId = Guid.NewGuid().ToString("N");
        private string RecoveryFilePath => Path.Combine(recoveryDirectory, recoverySessionId + ".json");
        private TimeSpan CurrentElapsed => elapsedTime + stopwatch.Elapsed;

        private readonly PersianCalendar persianCalendar = new PersianCalendar();

        private DateTime? startTime;
        private DateTime? pauseTime;
        private DateTime? resumeTime;
        private DateTime? resetTime;

        private List<SessionEvent> sessionEvents = new List<SessionEvent>();

        // ======= این دو متغیر برای قفل قیمت =======
        private bool isRateLocked = false; // کنترل دسترسی به تغییر قیمت
        private decimal totalRateBeforeChange = 0; // ذخیره مقدار قبل از تغییر
        // =========================================

        private readonly string[] persianDays =
        {
            "یکشنبه",
            "دوشنبه",
            "سه‌شنبه",
            "چهارشنبه",
            "پنجشنبه",
            "جمعه",
            "شنبه"
        };

        private string ToPersianDateTime(DateTime dateTime)
        {
            PersianCalendar pc = new PersianCalendar();

            string dayName = persianDays[(int)pc.GetDayOfWeek(dateTime)];

            return $"{dayName} | " +
                   $"{pc.GetYear(dateTime)}/{pc.GetMonth(dateTime):00}/{pc.GetDayOfMonth(dateTime):00} | " +
                   $"{dateTime:HH:mm:ss}";
        }

        public Form1()
        {
            InitializeComponent();
            LoadEmbeddedFonts();
            btnStartPause.Click += btnStartPause_Click;
            btnReset.Click += btnReset_Click;
            btnPin.Click += btnPin_Click;
            Load += Form1_Load;
            FormClosing += Form1_FormClosing;
            txtTitle.TextChanged += TxtTitle_TextChanged;
            InitializeTitlePlaceholder();
            ApplyDarkTheme();
            InitializeExtraControls();
            timer1.Interval = 1000;
            lblTime.Text = "۰۰:۰۰:۰۰";
            UpdateSessionTimes();
            lblAmount.Text = "۰";
            txtTitle.Text = TitlePlaceholder;
            numRate.Minimum = 0;
            numRate.Maximum = decimal.MaxValue;
            UpdatePersianDateTime();
            btnRestore.Enabled = false;
            initializingForm = false;
        }

        // ---------------- EMBEDDED FONT + DARK NEON UI ----------------
        private void LoadEmbeddedFonts()
        {
            AddEmbeddedFont("TouchClass_TimeMoneyCounter.Fonts.Vazirmatn-Regular.ttf");
            AddEmbeddedFont("TouchClass_TimeMoneyCounter.Fonts.Vazirmatn-Bold.ttf");
            vazirmatnFamily = privateFonts.Families.FirstOrDefault(x => x.Name == "Vazirmatn");
            if (vazirmatnFamily == null)
                throw new InvalidOperationException("فونت وزیرمتن داخل برنامه پیدا نشد.");
        }

        private void AddEmbeddedFont(string resourceName)
        {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException("Font resource not found: " + resourceName);
            byte[] fontBytes = new byte[stream.Length];
            stream.ReadExactly(fontBytes);
            IntPtr memory = Marshal.AllocCoTaskMem(fontBytes.Length);
            try
            {
                Marshal.Copy(fontBytes, 0, memory, fontBytes.Length);
                privateFonts.AddMemoryFont(memory, fontBytes.Length);
            }
            finally { Marshal.FreeCoTaskMem(memory); }
        }

        private Font VFont(float size, FontStyle style = FontStyle.Regular) =>
            new Font(vazirmatnFamily!, size, style, GraphicsUnit.Point);

        private void ApplyDarkTheme()
        {
            Color window = Color.FromArgb(12, 17, 26);
            Color panel = Color.FromArgb(20, 30, 43);
            Color panelAlt = Color.FromArgb(25, 39, 54);
            Color border = Color.FromArgb(48, 77, 94);
            Color text = Color.FromArgb(235, 244, 250);
            Color muted = Color.FromArgb(151, 174, 190);
            Color cyan = Color.FromArgb(69, 211, 245);
            Color green = Color.FromArgb(100, 235, 185);

            BackColor = window;
            ForeColor = text;
            Font = VFont(9F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(294, 478);
            DoubleBuffered = true;
            Paint += Form1_Paint;

            lblPersianDateTime.Location = new Point(4, 1);
            lblPersianDateTime.Size = new Size(286, 36);
            lblPersianDateTime.BackColor = Color.Transparent;
            lblPersianDateTime.ForeColor = Color.FromArgb(220, 245, 250);
            lblPersianDateTime.BorderStyle = BorderStyle.None;
            lblPersianDateTime.Font = VFont(10.2F, FontStyle.Bold);
            lblPersianDateTime.TextAlign = ContentAlignment.MiddleCenter;
            lblPersianDateTime.AutoEllipsis = true;
            lblPersianDateTime.RightToLeft = RightToLeft.Yes;

            txtTitle.Location = new Point(9, 112);
            txtTitle.Size = new Size(280, 34);
            txtTitle.BackColor = panelAlt;
            txtTitle.ForeColor = muted;
            txtTitle.BorderStyle = BorderStyle.FixedSingle;
            txtTitle.Font = VFont(12.5F, FontStyle.Bold);
            txtTitle.TextAlign = HorizontalAlignment.Center;
            txtTitle.RightToLeft = RightToLeft.Yes;

            numRate.Location = new Point(9, 150);
            numRate.Size = new Size(102, 36);
            numRate.BackColor = window;
            numRate.ForeColor = cyan;
            numRate.BorderStyle = BorderStyle.None;
            numRate.Font = VFont(15F, FontStyle.Bold);
            numRate.TextAlign = HorizontalAlignment.Center;

            textBox5.Location = new Point(117, 150);
            textBox5.Size = new Size(172, 36);
            textBox5.BackColor = window;
            textBox5.ForeColor = Color.FromArgb(190, 219, 228);
            textBox5.BorderStyle = BorderStyle.None;
            textBox5.Font = VFont(10.4F, FontStyle.Bold);
            textBox5.Text = "قیمت هر دقیقه";
            textBox5.TextAlign = HorizontalAlignment.Center;

            lblTime.Location = new Point(14, 236);
            lblTime.Size = new Size(266, 62);
            lblTime.BackColor = Color.Transparent;
            lblTime.ForeColor = text;
            lblTime.Font = VFont(30F, FontStyle.Bold);
            lblTime.AutoSize = false;
            lblTime.TextAlign = ContentAlignment.MiddleCenter;

            textBox1.Visible = false;

            textBox2.Visible = false;
            textBox2.Location = new Point(177, 386);
            textBox2.Size = new Size(108, 40);
            textBox2.BackColor = window;
            textBox2.ForeColor = text;
            textBox2.BorderStyle = BorderStyle.None;
            textBox2.Font = VFont(11F, FontStyle.Bold);
            textBox2.Text = "مبلغ نهایی :";
            textBox2.TextAlign = HorizontalAlignment.Center;
            textBox2.RightToLeft = RightToLeft.Yes;

            textBox3.Visible = false;
            textBox3.Location = new Point(8, 386);
            textBox3.Size = new Size(56, 40);
            textBox3.BackColor = window;
            textBox3.ForeColor = muted;
            textBox3.BorderStyle = BorderStyle.None;
            textBox3.Font = VFont(11F, FontStyle.Bold);
            textBox3.Text = "تومان";
            textBox3.TextAlign = HorizontalAlignment.Center;

            lblAmount.Location = new Point(65, 386);
            lblAmount.Size = new Size(110, 40);
            lblAmount.BackColor = Color.Transparent;
            lblAmount.ForeColor = green;
            lblAmount.BorderStyle = BorderStyle.None;
            lblAmount.Font = VFont(17F, FontStyle.Bold);
            lblAmount.TextAlign = ContentAlignment.MiddleCenter;

            StyleActionButton(btnStartPause, Color.FromArgb(18, 105, 145), Color.FromArgb(75, 218, 250), Color.White);
            StyleActionButton(btnReset, Color.FromArgb(39, 54, 69), Color.FromArgb(104, 151, 174), text);
            StyleActionButton(btnSave, Color.FromArgb(18, 76, 78), cyan, Color.FromArgb(218, 255, 249));
            btnStartPause.Font = VFont(12F, FontStyle.Bold);
            btnReset.Font = VFont(11.5F, FontStyle.Bold);
            btnSave.Font = VFont(11.5F, FontStyle.Bold);
            StyleGlowButton(btnSave, border, cyan);

            btnStartPause.Location = new Point(9, 192);
            btnReset.Location = new Point(99, 192);
            btnSave.Location = new Point(168, 192);

            btnPin.Location = new Point(266, 451);
            btnPin.Size = new Size(25, 25);
            btnPin.Text = "";
            btnPin.Image = null;
            btnPin.UseVisualStyleBackColor = false;
            btnPin.FlatStyle = FlatStyle.Flat;
            btnPin.FlatAppearance.BorderSize = 0;
            btnPin.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnPin.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnPin.BackColor = Color.Transparent;
            btnPin.Paint += DrawWhitePinIcon;
            btnPin.Cursor = Cursors.Hand;
            btnPin.TabStop = false;
        }

        private void InitializeExtraControls()
        {
            appToolTip = new ToolTip();
            string[] labels = { "استریم", "ادیت", "ضبط" };
            for (int i = 0; i < labels.Length; i++)
            {
                string category = labels[i];
                CheckBox check = new CheckBox
                {
                    Text = category,
                    Tag = category,
                    Location = new Point(12 + i * 94, 84),
                    Size = new Size(84, 26),
                    AutoSize = false,
                    RightToLeft = RightToLeft.Yes,
                    TextAlign = ContentAlignment.MiddleCenter,
                    CheckAlign = ContentAlignment.MiddleRight,
                    ForeColor = Color.White,
                    BackColor = Color.Transparent,
                    Font = VFont(11.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false
                };
                check.CheckedChanged += (_, _) =>
                {
                    if (updatingCategory) return;
                    if (check.Checked)
                    {
                        updatingCategory = true;
                        foreach (CheckBox other in categoryChecks)
                            if (other != check) other.Checked = false;
                        updatingCategory = false;
                        currentCategory = category;
                    }
                    else if (!categoryChecks.Any(x => x.Checked)) currentCategory = "";
                    ApplyTitlePrefix();
                    SaveRecoverySnapshot();
                };
                categoryChecks.Add(check);
                Controls.Add(check);
            }

            lblSessionTimes = new Label
            {
                Location = new Point(4, 38),
                Size = new Size(286, 44),
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(20, 30, 43),
                ForeColor = Color.FromArgb(245, 250, 255),
                Font = VFont(9.5F, FontStyle.Bold),
                RightToLeft = RightToLeft.Yes
            };
            Controls.Add(lblSessionTimes);
            UpdateSessionTimes();

            lblFinalCaption = new Label
            {
                Text = "مبلغ نهایی :",
                Location = new Point(177, 386),
                Size = new Size(108, 40),
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.Yes,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(235, 244, 250),
                Font = VFont(11F, FontStyle.Bold)
            };
            lblCurrency = new Label
            {
                Text = "تومان",
                Location = new Point(8, 386),
                Size = new Size(56, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(151, 174, 190),
                Font = VFont(11F, FontStyle.Bold)
            };
            Controls.Add(lblFinalCaption);
            Controls.Add(lblCurrency);

            btnRestore = new Button
            {
                Text = "",
                Location = new Point(232, 451),
                Size = new Size(25, 25),
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnRestore.FlatAppearance.BorderSize = 0;
            btnRestore.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnRestore.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnRestore.Paint += DrawRestoreIcon;
            btnRestore.Click += (_, _) => RestoreRecoverySnapshot();
            Controls.Add(btnRestore);
            appToolTip.SetToolTip(btnRestore, "بازیابی اطلاعات ذخیره‌شده");
            AddTimeUnitLabels();
        }

        private void DrawWhitePinIcon(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.White, 2.0F)
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
                LineJoin = System.Drawing.Drawing2D.LineJoin.Round
            };
            float cx = btnPin.ClientSize.Width / 2F;
            using var head = new System.Drawing.Drawing2D.GraphicsPath();
            head.AddArc(cx - 5.8F, 3.2F, 11.6F, 8.0F, 180F, 180F);
            head.AddLine(cx + 5.8F, 7.2F, cx + 3.5F, 13.0F);
            head.AddLine(cx + 3.5F, 13.0F, cx - 3.5F, 13.0F);
            head.AddLine(cx - 3.5F, 13.0F, cx - 5.8F, 7.2F);
            g.DrawPath(pen, head);
            g.DrawLine(pen, cx, 13.0F, cx, 21.4F);
            g.DrawLine(pen, cx, 21.4F, cx - 2.4F, 18.9F);
            g.DrawLine(pen, cx, 21.4F, cx + 2.4F, 18.9F);
        }

        private void DrawRestoreIcon(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.White, 2.0F)
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round
            };

            // Two opposing curved arrows forming a circular refresh/recovery symbol.
            g.DrawArc(pen, 4.5F, 4.5F, 15.5F, 15.5F, 205F, 145F);
            g.DrawLine(pen, 4.2F, 5.2F, 4.5F, 10.1F);
            g.DrawLine(pen, 4.2F, 5.2F, 9.0F, 5.7F);
            g.DrawArc(pen, 5.0F, 5.0F, 15.5F, 15.5F, 25F, 145F);
            g.DrawLine(pen, 20.8F, 19.8F, 20.5F, 14.9F);
            g.DrawLine(pen, 20.8F, 19.8F, 16.0F, 19.3F);
        }

        private void Form1_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            DrawGlow(e.Graphics, new Rectangle(-150, -120, 330, 300), Color.FromArgb(80, 31, 170, 230));
            DrawGlow(e.Graphics, new Rectangle(165, 115, 270, 285), Color.FromArgb(76, 27, 207, 151));
            DrawGlow(e.Graphics, new Rectangle(-105, 315, 255, 230), Color.FromArgb(55, 20, 140, 180));
        }

        private static void DrawGlow(Graphics graphics, Rectangle bounds, Color centerColor)
        {
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddEllipse(bounds);
            using var brush = new System.Drawing.Drawing2D.PathGradientBrush(path)
            {
                CenterColor = centerColor,
                SurroundColors = new[] { Color.FromArgb(0, centerColor) }
            };
            graphics.FillEllipse(brush, bounds);
        }

                private static void StyleActionButton(Button button, Color fill, Color accent, Color foreground)
        {
            button.UseVisualStyleBackColor = false;
            button.BackColor = fill;
            button.ForeColor = foreground;
            button.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = accent;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(
                Math.Min(255, fill.R + 15),
                Math.Min(255, fill.G + 18),
                Math.Min(255, fill.B + 20));
            button.FlatAppearance.MouseDownBackColor = accent;
            button.Cursor = Cursors.Hand;
        }

        private static void StyleGlowButton(Button button, Color normalBorder, Color glow)
        {
            button.MouseEnter += (_, _) =>
            {
                button.FlatAppearance.BorderSize = 2;
                button.FlatAppearance.BorderColor = glow;
                button.Invalidate();
            };
            button.MouseLeave += (_, _) =>
            {
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor = normalBorder;
                button.Invalidate();
            };
        }

        // ---------------- TIMER ----------------
        private void timer1_Tick(object? sender, EventArgs e)
        {
            TimeSpan t = CurrentElapsed;
            lblTime.Text = ToPersianDigits(t.ToString(@"hh\:mm\:ss"));
            decimal totalAmount = (decimal)t.TotalMinutes * numRate.Value;
            lblAmount.Text = ToPersianDigits(totalAmount.ToString("N0"));

        }


        // ---------------- START / PAUSE ----------------
        private void btnStartPause_Click(object? sender, EventArgs e)
        {
            // بررسی نام استاد
            if (string.IsNullOrWhiteSpace(GetTeacherName()))
            {
                MessageBox.Show(
                    "لطفاً نام استاد را وارد کنید!",
                    "خطای ورود",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // بررسی قیمت دقیقه
            if (numRate.Value <= 0)
            {
                MessageBox.Show(
                    "لطفاً قیمت را وارد کنید!",
                    "خطای ورود",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            if (!running)
            {
                if (CurrentElapsed == TimeSpan.Zero)
                {
                    // شروع جلسه از صفر، امکان تغییر قیمت باز است تا قبل از شروع
                    isRateLocked = true;
                    totalRateBeforeChange = numRate.Value;

                    startTime = DateTime.Now;
                    sessionEvents.Add(new SessionEvent { Time = startTime.Value, Type = "شروع" });
                    UpdateSessionTimes();
                }
                else
                {
                    resumeTime = DateTime.Now;
                    sessionEvents.Add(new SessionEvent { Time = resumeTime.Value, Type = "شروع" });

                    isRateLocked = true; // در زمان اجرا قفل باشه
                }

                stopwatch.Start();
                timer1.Start();
                running = true;
                btnStartPause.Text = "وقفه";
                SetInputLock(true);
                SaveRecoverySnapshot();
            }
            else
            {
                pauseTime = DateTime.Now;
                sessionEvents.Add(new SessionEvent { Time = pauseTime.Value, Type = "وقفه" });
                UpdateSessionTimes();

                stopwatch.Stop();
                elapsedTime += stopwatch.Elapsed;
                stopwatch.Reset();
                timer1.Stop();
                running = false;
                btnStartPause.Text = "شروع";
                isRateLocked = true;
                SetInputLock(true);
                SaveRecoverySnapshot();
            }
        }



        // ---------------- RESET ----------------
        private void btnReset_Click(object? sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "آیا می‌خواهید گزارش نهایی ذخیره شود؟",
                "ذخیره گزارش",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                SaveReportOrScreenshot();// فقط یک بار ذخیره انجام میشه
            }
            else if (result == DialogResult.Cancel)
            {
                return; // لغو ریست
            }

            resetTime = DateTime.Now; // پایان جلسه

            stopwatch.Reset();
            timer1.Stop();
            running = false;

            lblTime.Text = "۰۰:۰۰:۰۰";
            lblAmount.Text = "۰";
            btnStartPause.Text = "شروع";
            sessionEvents.Clear();
            startTime = null;
            pauseTime = null;
            resumeTime = null;
            elapsedTime = TimeSpan.Zero;
            UpdateSessionTimes();
            stopwatch.Reset();
            isRateLocked = false;
            totalRateBeforeChange = 0;
            numRate.Value = 0;
            SetInputLock(false);
            updatingCategory = true;
            foreach (CheckBox check in categoryChecks) check.Checked = false;
            updatingCategory = false;
            currentCategory = "";
            txtTitle.Text = TitlePlaceholder;
            txtTitle.ForeColor = Color.FromArgb(151, 174, 190);
            DeleteRecoverySnapshot();
        }


        // ---------------- PLACEHOLDER ----------------

        private const string TitlePlaceholder = "نام استاد";

        private void InitializeTitlePlaceholder()
        {
            txtTitle.Text = TitlePlaceholder;
            txtTitle.ForeColor = Color.FromArgb(151, 174, 190);
            txtTitle.Enter += TxtTitle_Enter_Placeholder;
            txtTitle.Leave += TxtTitle_Leave_Placeholder;
        }

        private void TxtTitle_Enter_Placeholder(object? sender, EventArgs e)
        {
            if (txtTitle.Text == TitlePlaceholder)
                txtTitle.Text = currentCategory.Length == 0 ? "" : currentCategory + " استاد : ";
            txtTitle.SelectionStart = txtTitle.TextLength;
            txtTitle.ForeColor = Color.FromArgb(235, 244, 250);
        }

        private void TxtTitle_Leave_Placeholder(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                txtTitle.Text = currentCategory.Length == 0 ? TitlePlaceholder : currentCategory + " استاد : ";
                txtTitle.ForeColor = currentCategory.Length == 0
                    ? Color.FromArgb(151, 174, 190)
                    : Color.FromArgb(235, 244, 250);
            }
            SaveRecoverySnapshot();
        }


        // ---------------- PERSIAN DATE ----------------
        private void UpdatePersianDateTime()
        {
            DateTime now = DateTime.Now;

            string date =
                $"{persianDays[(int)persianCalendar.GetDayOfWeek(now)]}  " +
                $"{persianCalendar.GetYear(now)}/" +
                $"{persianCalendar.GetMonth(now):00}/" +
                $"{persianCalendar.GetDayOfMonth(now):00}";

            lblPersianDateTime.Text = ToPersianDigits($"{date} | {now:HH:mm:ss}");
        }

        private void SaveReportToTxt(string filePath)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("==============================");
            sb.AppendLine("گزارش زمان و مبلغ");
            sb.AppendLine("==============================");
            sb.AppendLine();

            sb.AppendLine($"نام استاد: {GetTeacherName()}");
            sb.AppendLine($"نوع فعالیت: {(currentCategory.Length == 0 ? "—" : currentCategory)}");
            sb.AppendLine();

            sb.AppendLine("------------------------------");
            sb.AppendLine("رویدادها");
            sb.AppendLine("------------------------------");

            for (int i = 0; i < sessionEvents.Count; i++)
            {
                var ev = sessionEvents[i];
                sb.AppendLine($"{ev.Type}: {ToPersianDateTime(ev.Time)}");

                if (ev.Type == "شروع" &&
                    i + 1 < sessionEvents.Count &&
                    sessionEvents[i + 1].Type == "وقفه")
                {
                    var next = sessionEvents[i + 1];
                    TimeSpan diff = next.Time - ev.Time;
                    sb.AppendLine($"اختلاف زمانی بین این دو: {diff:hh\\:mm\\:ss}");
                }

                sb.AppendLine("------------------------------");
            }

            sb.AppendLine();
            sb.AppendLine("------------------------------");
            sb.AppendLine("مدت زمان نهایی");
            sb.AppendLine("------------------------------");
            sb.AppendLine(ToPersianDigits(CurrentElapsed.ToString(@"hh\:mm\:ss")));

            sb.AppendLine();
            sb.AppendLine("------------------------------");
            sb.AppendLine("مبلغ نهایی");
            sb.AppendLine("------------------------------");
            sb.AppendLine($"{lblAmount.Text} تومان");

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

            MessageBox.Show(
                "گزارش با موفقیت ذخیره شد ✅",
                "ذخیره شد",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        private void SaveReportOrScreenshot()
{
    using SaveFileDialog sfd = new SaveFileDialog();

    sfd.Filter =
        "PNG Image (*.png)|*.png|" +
        "Text File (*.txt)|*.txt|" +
        "JPG Image (*.jpg)|*.jpg";

    sfd.FilterIndex = 1;

    sfd.FileName = $"Report_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";

    if (sfd.ShowDialog() != DialogResult.OK)
        return;

    string ext = Path.GetExtension(sfd.FileName).ToLower();

    switch (ext)
    {
        case ".txt":
            SaveReportToTxt(sfd.FileName);
            break;

        case ".png":
            SaveScreenshot(sfd.FileName, System.Drawing.Imaging.ImageFormat.Png);
            break;

        case ".jpg":
        case ".jpeg":
            SaveScreenshot(sfd.FileName, System.Drawing.Imaging.ImageFormat.Jpeg);
            break;

        default:
            MessageBox.Show("فرمت انتخاب‌شده پشتیبانی نمی‌شود ❌");
            break;
    }
}




        // 1. کلاس SessionEvent: فقط تعریفش
        public class SessionEvent
        {
            public DateTime Time { get; set; }
            public string? Type { get; set; } // "شروع" یا "وقفه"
        }

        // 2. داخل Form1
        public partial class Form2 : Form
        {
            private List<SessionEvent> sessionEvents = new List<SessionEvent>();

            // سپس بقیه کدهای Form1 مثل start/pause/reset و ...
        }


        private void TxtTitle_Leave(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                txtTitle.Text = TitlePlaceholder;
                txtTitle.ForeColor = Color.Gray;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            UpdatePersianDateTime();
            // Recovery is opened only when the operator clicks the recovery icon.
            RefreshRecoveryAvailability();
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            var result = MessageBox.Show(
                "آیا می‌خواهید گزارش نهایی ذخیره شود؟",
                "ذخیره گزارش",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                SaveReportOrScreenshot();// فقط یک بار SaveFileDialog باز میشه
            }
            else if (result == DialogResult.Cancel)
            {
                e.Cancel = true; // لغو بستن فرم
                return;
            }

            SaveRecoverySnapshot();
            resetTime = DateTime.Now; // پایان جلسه قبل از بستن
        }

        private void SaveDataToTxt()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Text Files|*.txt";
                sfd.FileName = "Report.txt";
                if (sfd.ShowDialog() == DialogResult.OK)
                {

                    SaveReportOrScreenshot();
                }

            }

        }

        private const uint PW_RENDERFULLCONTENT = 0x00000002;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        private void SaveScreenshot(string filePath, System.Drawing.Imaging.ImageFormat format)
        {
            // Capture the application window directly, not the desktop. This prevents
            // an overlapping Save As dialog or another window from entering the image.
            using Bitmap fullWindow = new Bitmap(Width, Height,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(fullWindow))
            {
                IntPtr hdc = graphics.GetHdc();
                try
                {
                    if (!PrintWindow(Handle, hdc, PW_RENDERFULLCONTENT))
                        throw new InvalidOperationException("ثبت تصویر پنجره برنامه انجام نشد.");
                }
                finally { graphics.ReleaseHdc(hdc); }
            }

            Point clientOffset = PointToScreen(ClientRectangle.Location);
            clientOffset.Offset(-Location.X, -Location.Y);
            using Bitmap bmp = new Bitmap(ClientSize.Width, ClientSize.Height,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bmp))
            {
                graphics.DrawImage(fullWindow,
                    new Rectangle(Point.Empty, ClientSize),
                    new Rectangle(clientOffset, ClientSize), GraphicsUnit.Pixel);
            }

            if (format.Guid == System.Drawing.Imaging.ImageFormat.Jpeg.Guid)
            {
                var encoder = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders()
                    .First(x => x.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid);
                using var parameters = new System.Drawing.Imaging.EncoderParameters(1);
                parameters.Param[0] = new System.Drawing.Imaging.EncoderParameter(
                    System.Drawing.Imaging.Encoder.Quality, 95L);
                bmp.Save(filePath, encoder, parameters);
            }
            else
            {
                bmp.Save(filePath, System.Drawing.Imaging.ImageFormat.Png);
            }

            MessageBox.Show(
                "اسکرین‌شات با موفقیت ذخیره شد 📸",
                "ذخیره شد",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }








        private void btnPin_Click(object? sender, EventArgs e)
        {
            this.TopMost = !this.TopMost;
        }


        private void numRate_ValueChanged(object? sender, EventArgs e)
        {


        }

        private void lblTime_Click(object? sender, EventArgs e)
        {
        }

        private void textBox3_TextChanged(object? sender, EventArgs e)
        {
        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {

        }

        private void lblTime_Click_1(object sender, EventArgs e)
        {

        }

        private void timerClock_Tick_1(object sender, EventArgs e)
        {
            UpdatePersianDateTime();
            UpdateSessionTimes();
            SaveRecoverySnapshot();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            SaveReportOrScreenshot();
        }

        private void numRate_ValueChanged_1(object? sender, EventArgs? e)
        {
            if (restoringRecovery)
            {
                totalRateBeforeChange = numRate.Value;
                return;
            }

            if (isRateLocked)
            {
                MessageBox.Show(
                    "در حین اجرای زمان‌سنج امکان تغییر قیمت نمی‌باشد.",
                    "خطای تغییر",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );

                // برگرداندن به مقدار قبل از تغییر
                numRate.ValueChanged -= numRate_ValueChanged_1;
                numRate.Value = totalRateBeforeChange;
                numRate.ValueChanged += numRate_ValueChanged_1;
            }
            else
            {
                totalRateBeforeChange = numRate.Value;
                SaveRecoverySnapshot();
            }
        }



        private void SetInputLock(bool locked)
        {
            txtTitle.ReadOnly = locked;
            numRate.Enabled = !locked;
            // Keep the checked state visibly blue while preventing changes during a session.
            foreach (CheckBox check in categoryChecks)
            {
                check.Enabled = true;
                check.AutoCheck = !locked;
                check.Cursor = locked ? Cursors.Default : Cursors.Hand;
            }
            txtTitle.BackColor = locked
                ? Color.FromArgb(19, 28, 39)
                : Color.FromArgb(25, 39, 54);
        }

        private string GetTeacherName()
        {
            string value = txtTitle.Text.Trim();
            foreach (string prefix in new[] { "ضبط استاد :", "ادیت استاد :", "استریم استاد :" })
                if (value.StartsWith(prefix, StringComparison.Ordinal))
                    return value.Substring(prefix.Length).Trim();
            return value == TitlePlaceholder ? "" : value;
        }

        private void ApplyTitlePrefix()
        {
            string name = GetTeacherName();
            txtTitle.Text = currentCategory.Length == 0
                ? (name.Length == 0 ? TitlePlaceholder : name)
                : currentCategory + " استاد : " + name;
            txtTitle.SelectionStart = txtTitle.TextLength;
            txtTitle.ForeColor = name.Length == 0 && currentCategory.Length == 0
                ? Color.FromArgb(151, 174, 190)
                : Color.FromArgb(235, 244, 250);
        }

        private void TxtTitle_TextChanged(object? sender, EventArgs e)
        {
            if (!restoringRecovery && !IsDisposed) SaveRecoverySnapshot();
        }

        private static string ToPersianDigits(string value)
        {
            return value
                .Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
                .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
                .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸')
                .Replace('9', '۹');
        }

        private void SaveRecoverySnapshot()
        {
            if (initializingForm || restoringRecovery || IsDisposed) return;
            try
            {
                string teacher = GetTeacherName();
                if (teacher.Length == 0 && numRate.Value == 0 &&
                    CurrentElapsed == TimeSpan.Zero && sessionEvents.Count == 0)
                {
                    DeleteRecoverySnapshot();
                    return;
                }

                Directory.CreateDirectory(recoveryDirectory);
                var state = new SessionRecoveryData
                {
                    SessionId = recoverySessionId,
                    Title = txtTitle.Text,
                    TeacherName = teacher,
                    Category = currentCategory,
                    Rate = numRate.Value,
                    ElapsedTicks = CurrentElapsed.Ticks,
                    Events = sessionEvents.ToList(),
                    SavedAt = DateTime.Now,
                    ProcessId = Environment.ProcessId,
                    ProcessStartUtcTicks = GetCurrentProcessStartTicks(),
                    IsTopMost = TopMost
                };

                string tempPath = RecoveryFilePath + ".tmp";
                File.WriteAllText(tempPath, JsonSerializer.Serialize(state));
                File.Move(tempPath, RecoveryFilePath, true);
                if (btnRestore != null) RefreshRecoveryAvailability();
            }
            catch { /* Recovery must never interrupt the timer. */ }
        }

        private long GetCurrentProcessStartTicks()
        {
            try { return Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks; }
            catch { return 0; }
        }

        private void DeleteRecoverySnapshot()
        {
            try
            {
                if (File.Exists(RecoveryFilePath)) File.Delete(RecoveryFilePath);
                if (btnRestore != null) RefreshRecoveryAvailability();
            }
            catch { }
        }

        private void RefreshRecoveryAvailability()
        {
            if (btnRestore == null || btnRestore.IsDisposed) return;
            btnRestore.Enabled = GetRecoverableSnapshots().Count > 0;
        }

        private void MigrateLegacyRecoveryFile()
        {
            string legacyPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TouchClass_TimeMoneyCounter", "recovery.json");
            if (!File.Exists(legacyPath)) return;

            try
            {
                SessionRecoveryData? legacy = JsonSerializer.Deserialize<SessionRecoveryData>(
                    File.ReadAllText(legacyPath));
                if (legacy != null)
                {
                    legacy.SessionId = Guid.NewGuid().ToString("N");
                    legacy.SavedAt = File.GetLastWriteTime(legacyPath);
                    legacy.ProcessId = 0;
                    Directory.CreateDirectory(recoveryDirectory);
                    string target = Path.Combine(recoveryDirectory, legacy.SessionId + ".json");
                    File.WriteAllText(target, JsonSerializer.Serialize(legacy));
                }
                File.Delete(legacyPath);
            }
            catch { }
        }

        private List<SessionRecoveryData> GetRecoverableSnapshots()
        {
            MigrateLegacyRecoveryFile();
            var snapshots = new List<SessionRecoveryData>();
            if (!Directory.Exists(recoveryDirectory)) return snapshots;

            foreach (string file in Directory.GetFiles(recoveryDirectory, "*.json"))
            {
                try
                {
                    SessionRecoveryData? state = JsonSerializer.Deserialize<SessionRecoveryData>(File.ReadAllText(file));
                    if (state == null) continue;
                    if (IsSnapshotProcessAlive(state)) continue;
                    if (string.IsNullOrWhiteSpace(state.SessionId))
                        state.SessionId = Path.GetFileNameWithoutExtension(file);
                    snapshots.Add(state);
                }
                catch { /* Ignore damaged snapshots and keep scanning other sessions. */ }
            }

            return snapshots.OrderByDescending(x => x.SavedAt).ToList();
        }

        private static bool IsSnapshotProcessAlive(SessionRecoveryData state)
        {
            if (state.ProcessId <= 0) return false;
            try
            {
                using Process process = Process.GetProcessById(state.ProcessId);
                if (process.HasExited) return false;
                long currentStartTicks = process.StartTime.ToUniversalTime().Ticks;
                return state.ProcessStartUtcTicks > 0 && currentStartTicks == state.ProcessStartUtcTicks;
            }
            catch { return false; }
        }

        private void RestoreRecoverySnapshot()
        {
            ShowRecoveryPicker(false);
        }

        private void ShowRecoveryPicker(bool startupPrompt)
        {
            try
            {
                List<SessionRecoveryData> snapshots = GetRecoverableSnapshots();
                RefreshRecoveryAvailability();
                if (snapshots.Count == 0)
                {
                    if (!startupPrompt)
                        MessageBox.Show("هیچ جلسهٔ ذخیره‌شده‌ای برای بازیابی پیدا نشد.",
                            "بازیابی اطلاعات", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using RecoveryPickerForm picker = new RecoveryPickerForm(snapshots, VFont(9.5F));
                if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedSnapshot == null) return;
                ApplyRecoverySnapshot(picker.SelectedSnapshot);
            }
            catch (Exception ex)
            {
                MessageBox.Show("خواندن فهرست بازیابی انجام نشد.\n" + ex.Message,
                    "خطا در بازیابی", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyRecoverySnapshot(SessionRecoveryData state)
        {
            try
            {
                if (MessageBox.Show(
                    $"اطلاعات فعلی با جلسهٔ «{(string.IsNullOrWhiteSpace(state.Title) ? state.TeacherName : state.Title)}» جایگزین شود؟",
                    "تأیید بازیابی", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                restoringRecovery = true;
                recoverySessionId = state.SessionId;
                currentCategory = state.Category ?? "";
                updatingCategory = true;
                foreach (CheckBox check in categoryChecks)
                    check.Checked = string.Equals(check.Tag?.ToString(), currentCategory, StringComparison.Ordinal);
                updatingCategory = false;

                string prefix = currentCategory.Length == 0 ? "" : currentCategory + " استاد : ";
                txtTitle.Text = !string.IsNullOrWhiteSpace(state.Title)
                    ? state.Title
                    : (state.TeacherName.Length == 0
                        ? (prefix.Length == 0 ? TitlePlaceholder : prefix)
                        : prefix + state.TeacherName);
                numRate.Value = Math.Max(numRate.Minimum, Math.Min(numRate.Maximum, state.Rate));
                elapsedTime = TimeSpan.FromTicks(Math.Max(0, state.ElapsedTicks));
                stopwatch.Reset();
                sessionEvents.Clear();
                if (state.Events != null) sessionEvents.AddRange(state.Events);
                startTime = sessionEvents.FirstOrDefault(x => x.Type == "شروع")?.Time;
                SessionEvent? lastEvent = sessionEvents.LastOrDefault();
                pauseTime = lastEvent?.Type == "وقفه" ? lastEvent.Time :
                    (lastEvent != null ? DateTime.Now : null);
                resumeTime = lastEvent?.Type == "شروع" ? lastEvent.Time : null;

                running = false;
                timer1.Stop();
                btnStartPause.Text = "شروع";
                isRateLocked = elapsedTime > TimeSpan.Zero || sessionEvents.Count > 0;
                SetInputLock(isRateLocked);
                TopMost = state.IsTopMost;
                lblTime.Text = ToPersianDigits(CurrentElapsed.ToString(@"hh\:mm\:ss"));
                lblAmount.Text = ToPersianDigits(((decimal)CurrentElapsed.TotalMinutes * numRate.Value).ToString("N0"));
                UpdateSessionTimes();
                restoringRecovery = false;
                SaveRecoverySnapshot(); // Claim the selected snapshot for this running application instance.
                MessageBox.Show("اطلاعات جلسه با موفقیت بازیابی شد. زمان‌سنج در حالت توقف قرار دارد.",
                    "بازیابی انجام شد", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                restoringRecovery = false;
                MessageBox.Show("بازیابی اطلاعات انجام نشد.\n" + ex.Message,
                    "خطا در بازیابی", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class SessionRecoveryData
        {
            public string SessionId { get; set; } = "";
            public string Title { get; set; } = "";
            public string TeacherName { get; set; } = "";
            public string Category { get; set; } = "";
            public decimal Rate { get; set; }
            public long ElapsedTicks { get; set; }
            public List<SessionEvent>? Events { get; set; } = new List<SessionEvent>();
            public DateTime SavedAt { get; set; } = DateTime.Now;
            public int ProcessId { get; set; }
            public long ProcessStartUtcTicks { get; set; }
            public bool IsTopMost { get; set; }
        }

        private sealed class RecoveryPickerForm : Form
        {
            private readonly ListBox list = new ListBox();
            private readonly List<SessionRecoveryData> snapshots;

            public SessionRecoveryData? SelectedSnapshot { get; private set; }

            public RecoveryPickerForm(List<SessionRecoveryData> items, Font font)
            {
                snapshots = items;
                Text = "بازیابی اطلاعات";
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MinimizeBox = false;
                MaximizeBox = false;
                ShowInTaskbar = false;
                RightToLeft = RightToLeft.Yes;
                RightToLeftLayout = true;
                ClientSize = new Size(430, 300);
                BackColor = Color.FromArgb(12, 17, 26);
                ForeColor = Color.White;
                Font = font;

                var heading = new Label
                {
                    Text = "جلسه‌ای را که می‌خواهید بازیابی کنید انتخاب کنید:",
                    Dock = DockStyle.Top,
                    Height = 42,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.White,
                    BackColor = Color.Transparent
                };
                list.Dock = DockStyle.Fill;
                list.Font = font;
                list.BackColor = Color.FromArgb(20, 30, 43);
                list.ForeColor = Color.White;
                list.BorderStyle = BorderStyle.FixedSingle;
                list.DisplayMember = nameof(RecoveryListItem.DisplayText);
                foreach (SessionRecoveryData item in snapshots)
                {
                    string title = string.IsNullOrWhiteSpace(item.Title) ? "بدون عنوان" : item.Title;
                    string duration = TimeSpan.FromTicks(Math.Max(0, item.ElapsedTicks)).ToString(@"hh\:mm\:ss");
                    list.Items.Add(new RecoveryListItem(item,
                        $"{title}   |   {duration}   |   {item.Rate:N0} تومان   |   {item.SavedAt:yyyy/MM/dd HH:mm}"));
                }
                if (list.Items.Count > 0) list.SelectedIndex = 0;

                var buttons = new FlowLayoutPanel
                {
                    Dock = DockStyle.Bottom,
                    Height = 48,
                    FlowDirection = FlowDirection.LeftToRight,
                    Padding = new Padding(8),
                    BackColor = Color.Transparent
                };
                var restore = new Button
                {
                    Text = "بازیابی",
                    Width = 100,
                    Height = 30,
                    DialogResult = DialogResult.OK,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.Transparent,
                    ForeColor = Color.White,
                    UseVisualStyleBackColor = false
                };
                restore.FlatAppearance.BorderColor = Color.White;
                restore.FlatAppearance.BorderSize = 1;
                restore.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 48, 64);
                restore.FlatAppearance.MouseDownBackColor = Color.FromArgb(48, 62, 80);

                var cancel = new Button
                {
                    Text = "انصراف",
                    Width = 100,
                    Height = 30,
                    DialogResult = DialogResult.Cancel,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.Transparent,
                    ForeColor = Color.White,
                    UseVisualStyleBackColor = false
                };
                cancel.FlatAppearance.BorderColor = Color.White;
                cancel.FlatAppearance.BorderSize = 1;
                cancel.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 48, 64);
                cancel.FlatAppearance.MouseDownBackColor = Color.FromArgb(48, 62, 80);
                restore.Click += (_, _) =>
                {
                    if (list.SelectedItem is RecoveryListItem selected)
                        SelectedSnapshot = selected.Data;
                    else
                        DialogResult = DialogResult.None;
                };
                buttons.Controls.Add(restore);
                buttons.Controls.Add(cancel);
                Controls.Add(list);
                Controls.Add(heading);
                Controls.Add(buttons);
                AcceptButton = restore;
                CancelButton = cancel;
            }

            private sealed class RecoveryListItem
            {
                public SessionRecoveryData Data { get; }
                public string DisplayText { get; }
                public RecoveryListItem(SessionRecoveryData data, string displayText)
                {
                    Data = data;
                    DisplayText = displayText;
                }
                public override string ToString() => DisplayText;
            }
        }

        private string FormatSessionStamp(DateTime value) =>
            ToPersianDigits(value.ToString("HH:mm:ss"));

        private void UpdateSessionTimes()
        {
            if (lblSessionTimes == null) return;
            DateTime? endTime = running ? DateTime.Now : pauseTime;
            string startStamp = startTime.HasValue ? FormatSessionStamp(startTime.Value) : "--:--:--";
            string endStamp = endTime.HasValue ? FormatSessionStamp(endTime.Value) : "--:--:--";
            lblSessionTimes.Text = $"ساعت شروع : {startStamp}{Environment.NewLine}ساعت پایان : {endStamp}";
        }

        private void AddTimeUnitLabels()
        {
            var units = new[]
            {
                (Text: "ساعت", X: 45),
                (Text: "دقیقه", X: 112),
                (Text: "ثانیه", X: 179)
            };
            foreach (var unit in units)
            {
                Controls.Add(new Label
                {
                    Text = unit.Text,
                    Location = new Point(unit.X, 298),
                    Size = new Size(70, 25),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(156, 190, 205),
                    Font = VFont(10F, FontStyle.Bold)
                });
            }
        }
    }
}
