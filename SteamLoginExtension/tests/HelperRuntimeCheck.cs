using System;
using Microsoft.Web.WebView2.Core;

public static class HelperRuntimeCheck
{
    public static int Main()
    {
        try
        {
            Console.WriteLine("PASS: WebView2 native loader and Runtime " + CoreWebView2Environment.GetAvailableBrowserVersionString());
            return 0;
        }
        catch (Exception error)
        {
            Console.WriteLine("FAIL: WebView2 runtime " + error.GetType().Name + " " + error.Message);
            return 1;
        }
    }
}
