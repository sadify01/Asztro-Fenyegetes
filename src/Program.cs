namespace AsztroFenyegetes;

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
