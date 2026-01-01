using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.IO;
using System.Diagnostics.Tracing;
using static TouchClass_TimeMoneyCounter.Form1;


namespace TouchClass_TimeMoneyCounter
{
    public partial class Form1 : Form
    {
        private Stopwatch stopwatch = new Stopwatch();
        private TimeSpan elapsedTime = TimeSpan.Zero;
        private bool running = false;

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
            // اتصال رویدادها
            btnStartPause.Click += btnStartPause_Click;
            btnReset.Click += btnReset_Click;
            timer1.Tick += timer1_Tick;
            numRate.ValueChanged += numRate_ValueChanged;
            btnPin.Click += btnPin_Click;

            InitializeTitlePlaceholder();

            // تنظیم تایمر: هر 10 میلی‌ثانیه
            timer1.Interval = 10;
            timer1.Tick += timer1_Tick;

            // مقدار اولیه
            lblTime.Text = "00:00:00:00";
            lblAmount.Text = "0";

            // Placeholder برای نام استاد
            txtTitle.Text = TitlePlaceholder;
            txtTitle.ForeColor = Color.Gray;

            txtTitle.Enter += TxtTitle_Enter_Placeholder;
            txtTitle.Leave += TxtTitle_Leave;
            numRate.Minimum = 0;
            numRate.Maximum = decimal.MaxValue;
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

            // بعد از ریست امکان تغییر قیمت دوباره فعال میشه
            isRateLocked = false;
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
                txtTitle.ForeColor = Color.Black;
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
