namespace WindowCloseBlocker;

static class Program
{
    [STAThread]
    static void Main()
    {
        // Only one blocker at a time; a second launch just exits.
        using var mutex = new Mutex(true, @"Local\WindowCloseBlocker.SingleInstance", out bool isFirstInstance);
        if (!isFirstInstance)
            return;

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayContext());
    }
}
