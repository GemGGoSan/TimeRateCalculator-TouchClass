namespace TouchClass_TimeMoneyCounter;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // No single-instance mutex or shared process shutdown:
        // every launch owns its own Form1, timers and session state.
        Application.Run(new Form1());
    }
}
