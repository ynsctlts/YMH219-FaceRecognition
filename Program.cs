namespace FaceRecognition;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test")) return SelfTest.Run();
        Application.Run(new MainForm(args.Contains("--screenshots")));
        return Environment.ExitCode;
    }
}
