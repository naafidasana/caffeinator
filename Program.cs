namespace Caffeinator;

internal static class Program
{
    private static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\Caffeinator.SingleInstance", out var isFirst);
        if (isFirst)
        {
            TrayApp.Run();
        }
    }
}
