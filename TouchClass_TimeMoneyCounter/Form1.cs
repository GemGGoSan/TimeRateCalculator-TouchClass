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
        private TimeSpan elapsedTime = TimeSpan.Zero;
        private readonly PrivateFontCollection privateFonts = new PrivateFontCollection();
        private FontFamily? vazirmatnFamily;
        private Button btnRestore = null!;
        private ToolTip appToolTip = null!;
        private readonly List<CheckBox> categoryChecks = new List<CheckBox>();
        private string currentCategory = "";
        private bool updatingCategory = false;
        private readonly string recoveryFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TouchClass_TimeMoneyCounter", "recovery.json");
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
            timer1.Interval = 10;
            lblTime.Text = "۰۰:۰۰:۰۰:۰۰";
            lblAmount.Text = "۰";
            txtTitle.Text = TitlePlaceholder;
            numRate.Minimum = 0;
            numRate.Maximum = decimal.MaxValue;
            numRate.ValueChanged += numRate_ValueChanged_1;
            UpdatePersianDateTime();
            btnRestore.Enabled = File.Exists(recoveryFilePath);
        }

        // ---------------- COMPACT DARK THEME ----------------
        private void ApplyDarkTheme()
        {
            Color window = Color.FromArgb(14, 18, 26);
            Color panel = Color.FromArgb(23, 30, 42);
            Color panelAlt = Color.FromArgb(28, 38, 53);
            Color border = Color.FromArgb(48, 65, 84);
            Color text = Color.FromArgb(231, 239, 249);
            Color muted = Color.FromArgb(145, 164, 187);
            Color cyan = Color.FromArgb(52, 211, 245);
            Color green = Color.FromArgb(91, 239, 190);

            BackColor = window;
            ForeColor = text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(294, 478);

            lblPersianDateTime.BackColor = panel;
            lblPersianDateTime.ForeColor = muted;
            lblPersianDateTime.BorderStyle = BorderStyle.None;
            lblPersianDateTime.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblPersianDateTime.TextAlign = ContentAlignment.MiddleCenter;

            txtTitle.BackColor = panelAlt;
            txtTitle.ForeColor = txtTitle.Text == TitlePlaceholder ? muted : text;
            txtTitle.BorderStyle = BorderStyle.FixedSingle;
            txtTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            txtTitle.TextAlign = HorizontalAlignment.Center;

            numRate.BackColor = panelAlt;
            numRate.ForeColor = cyan;
            numRate.BorderStyle = BorderStyle.FixedSingle;
            numRate.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            numRate.TextAlign = HorizontalAlignment.Center;

            textBox5.BackColor = window;
            textBox5.ForeColor = muted;
            textBox5.BorderStyle = BorderStyle.None;
            textBox5.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            textBox5.TextAlign = HorizontalAlignment.Center;

            lblTime.BackColor = window;
            lblTime.ForeColor = text;
            lblTime.Font = new Font("Segoe UI", 31F, FontStyle.Bold);
            lblTime.AutoSize = false;
            lblTime.Size = new Size(266, 65);
            lblTime.TextAlign = ContentAlignment.MiddleCenter;

            textBox1.BackColor = window;
            textBox1.ForeColor = muted;
            textBox1.BorderStyle = BorderStyle.None;
            textBox1.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            textBox1.TextAlign = HorizontalAlignment.Center;

            textBox2.BackColor = panel;
            textBox2.ForeColor = text;
            textBox2.BorderStyle = BorderStyle.FixedSingle;
            textBox2.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            textBox2.TextAlign = HorizontalAlignment.Center;

            textBox3.BackColor = panelAlt;
            textBox3.ForeColor = green;
            textBox3.BorderStyle = BorderStyle.FixedSingle;
            textBox3.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            textBox3.TextAlign = HorizontalAlignment.Center;

            lblAmount.BackColor = Color.FromArgb(15, 43, 43);
            lblAmount.ForeColor = green;
            lblAmount.BorderStyle = BorderStyle.FixedSingle;
            lblAmount.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblAmount.TextAlign = ContentAlignment.MiddleCenter;

            StyleActionButton(btnStartPause, Color.FromArgb(24, 105, 154), Color.FromArgb(89, 218, 255), Color.White);
            StyleActionButton(btnReset, Color.FromArgb(47, 57, 73), Color.FromArgb(111, 143, 177), text);
            StyleActionButton(btnSave, Color.FromArgb(24, 74, 79), cyan, Color.FromArgb(211, 250, 255));
            StyleGlowButton(btnSave, border, cyan);
            StyleGlowButton(btnPin, border, cyan);

            btnPin.BackColor = panel;
            btnPin.FlatStyle = FlatStyle.Flat;
            btnPin.FlatAppearance.BorderSize = 1;
            btnPin.FlatAppearance.BorderColor = border;
            btnPin.FlatAppearance.MouseOverBackColor = panelAlt;
            btnPin.Cursor = Cursors.Hand;
            btnPin.TabStop = false;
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
            TimeSpan t = stopwatch.Elapsed;

            // نمایش تا صدم ثانیه
            lblTime.Text = t.ToString(@"hh\:mm\:ss\:ff");

            decimal ratePerMinute = numRate.Value;
            decimal totalMinutes = (decimal)t.TotalMinutes;
            decimal totalAmount = totalMinutes * ratePerMinute;

            lblAmount.Text = totalAmount.ToString("N0");

        }


        // ---------------- START / PAUSE ----------------
        private void btnStartPause_Click(object? sender, EventArgs e)
        {
            // بررسی نام استاد
            if (string.IsNullOrWhiteSpace(txtTitle.Text) || txtTitle.Text == TitlePlaceholder)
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
                if (stopwatch.Elapsed == TimeSpan.Zero)
                {
                    // شروع جلسه از صفر، امکان تغییر قیمت باز است تا قبل از شروع
                    isRateLocked = true;
                    totalRateBeforeChange = numRate.Value;

                    startTime = DateTime.Now;
                    sessionEvents.Add(new SessionEvent { Time = startTime.Value, Type = "شروع" });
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
            }
            else
            {
                pauseTime = DateTime.Now;
                sessionEvents.Add(new SessionEvent { Time = pauseTime.Value, Type = "وقفه" });

                stopwatch.Stop();
                timer1.Stop();
                running = false;
                btnStartPause.Text = "شروع";

                // حتی بعد از وقفه هم قیمت همچنان قفل باشه
                isRateLocked = true;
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

            lblTime.Text = "00:00:00:00";
            lblAmount.Text = "0";
            btnStartPause.Text = "شروع";

            // ریست کامل جلسه و نرخ برای شروع یک جلسه تازه
            sessionEvents.Clear();
            startTime = null;
            pauseTime = null;
            resumeTime = null;
            isRateLocked = false;
            totalRateBeforeChange = 0;
            numRate.Value = 0;
        }


        // ---------------- PLACEHOLDER ----------------

        private const string TitlePlaceholder = "نام استاد";

        private void InitializeTitlePlaceholder()
        {
            txtTitle.Text = TitlePlaceholder;
            txtTitle.ForeColor = Color.Gray;
            txtTitle.Font = new Font(txtTitle.Font, FontStyle.Bold);

            txtTitle.Enter += TxtTitle_Enter_Placeholder;
            txtTitle.Leave += TxtTitle_Leave_Placeholder;
        }

        private void TxtTitle_Enter_Placeholder(object? sender, EventArgs e)
        {
            if (txtTitle.Text == TitlePlaceholder)
            {
                txtTitle.Text = "";
                txtTitle.ForeColor = Color.FromArgb(231, 239, 249);
                txtTitle.Font = new Font(txtTitle.Font, FontStyle.Regular);
            }
        }

        private void TxtTitle_Leave_Placeholder(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                txtTitle.Text = TitlePlaceholder;
                txtTitle.ForeColor = Color.Gray;
                txtTitle.Font = new Font(txtTitle.Font, FontStyle.Bold);
            }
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

            lblPersianDateTime.Text = $"{date} | {now:HH:mm:ss}";
        }

        private void SaveReportToTxt(string filePath)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("==============================");
            sb.AppendLine("گزارش زمان و مبلغ");
            sb.AppendLine("==============================");
            sb.AppendLine();

            sb.AppendLine($"نام استاد: {txtTitle.Text}");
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
            sb.AppendLine(stopwatch.Elapsed.ToString(@"hh\:mm\:ss\:ff"));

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
        "Text File (*.txt)|*.txt|" +
        "PNG Image (*.png)|*.png|" +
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
            this.FormClosing += Form1_FormClosing;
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

        private void SaveScreenshot(string filePath, System.Drawing.Imaging.ImageFormat format)
        {
            Bitmap bmp = new Bitmap(this.Width, this.Height);
            this.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));

            bmp.Save(filePath, format);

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
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            SaveReportOrScreenshot();
        }

        private void numRate_ValueChanged_1(object? sender, EventArgs? e)
        {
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
                totalRateBeforeChange = numRate.Value; // ذخیره مقدار معتبر
            }
        }

    }
}
