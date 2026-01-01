namespace TouchClass_TimeMoneyCounter
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // نمایش SplashForm به صورت modal
            using (SplashForm splash = new SplashForm())
            {
                splash.ShowDialog();
            }

            // بعد از بسته شدن SplashForm، فرم اصلی اجرا میشه
            Application.Run(new Form1());
        }
    }
}
