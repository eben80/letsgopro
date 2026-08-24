using System;
using Microsoft.UI.Xaml;

namespace GoProMediaManager.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        Application.Start((p) => new App());
    }
}
