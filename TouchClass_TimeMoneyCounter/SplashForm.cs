using System;
using System.Windows.Forms;

namespace TouchClass_TimeMoneyCounter
{
    public partial class SplashForm : Form
    {
        private System.Windows.Forms.Timer timer1;

        public SplashForm()
        {
            InitializeComponent();

            timer1 = new System.Windows.Forms.Timer();
            timer1.Interval = 4000; // 4 ثانیه
            timer1.Tick += Timer1_Tick;
            timer1.Start();
        }

        private void Timer1_Tick(object? sender, EventArgs e)
        {
            timer1.Stop();
            this.Close(); // ← فرم Splash بسته می‌شود و ShowDialog() تمام می‌شود
        }
    }
}
