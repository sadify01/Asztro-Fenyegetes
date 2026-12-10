namespace AsztroFenyegetes;

internal static class AppPaths
{
    public static string Root { get; } = FindRoot();

    static string FindRoot()
    {
        string? exe = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(exe))
        {
            string? dir = Path.GetDirectoryName(exe);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(Path.Combine(dir, "assets")))
                return dir;
        }

        return AppContext.BaseDirectory;
    }
}

internal static class Program
{
    [STAThread]
    public static int Main()
    {
        try
        {
            new Game().Run();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
