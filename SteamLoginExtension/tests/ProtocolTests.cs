using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading.Tasks;
using SomniumSteamLogin;

internal static class ProtocolTests
{
    private static int checks;
    private static void Check(bool value, string description)
    {
        checks++;
        if (!value) throw new Exception("FAILED: " + description);
    }
    private static void Reject(Action action, string description)
    {
        bool rejected = false;
        try { action(); } catch (FormatException) { rejected = true; } catch (InvalidDataException) { rejected = true; }
        Check(rejected, description);
    }
    public static int Main()
    {
        try { return Run(); }
        catch (Exception error)
        {
            if (error is AggregateException) error = error.InnerException;
            Console.WriteLine("FAIL: " + error.GetType().Name + " " + error.Message);
            return 1;
        }
    }
    private static int Run()
    {
        Check(BridgeProtocol.IsSessionOrigin("https://somniumspace.com/ja/auth?token=example"), "official session origin");
        foreach (var source in new[] { "http://somniumspace.com", "https://somniumspace.com.evil.test", "https://somniumspace.com@evil.test", "https://evil@somniumspace.com", "https://somniumspace.com:444", "file:///somniumspace.com", "https://steamcommunity.com", "https://www.somniumspace.com" })
            Check(!BridgeProtocol.IsSessionOrigin(source), "reject session origin " + source);
        foreach (var source in new[] { "https://steamcommunity.com/openid/login", "https://login.steampowered.com", "https://identity.somniumspace.org/v3/identity/api/Steam/callbackLogin", BridgeProtocol.Website })
            Check(BridgeProtocol.IsAllowedNavigation(source), "allowed navigation");
        foreach (var source in new[] { "javascript:alert(1)", "steam://open", "https://steamcommunity.com.evil.test", "http://steamcommunity.com", "https://somniumspace.com:444", "https://user@steamcommunity.com" })
            Check(!BridgeProtocol.IsAllowedNavigation(source), "reject navigation");
        Check(BridgeProtocol.NormalizeToken(" Bearer abc.DEF-_.ghi_ ") == "abc.DEF-_.ghi_", "Bearer normalization");
        foreach (var token in new[] { "", "abc", "a.b.c.d", "a.b.\r\nc", "Bearer Bearer a.b.c", "a.b.c?", new string('a', 16385) + ".b.c" })
            Reject(() => BridgeProtocol.NormalizeToken(token), "reject malformed token");
        var secret = new string('a', 64);
        Check(BridgeProtocol.IsValidSecret(secret, secret), "nonce matches");
        Check(!BridgeProtocol.IsValidSecret(secret, new string('b', 64)), "wrong nonce");
        Check(!BridgeProtocol.IsValidSecret(secret, null), "missing nonce");
        Check(!BridgeProtocol.IsValidSecret("a", "a"), "short nonce");
        Check(BridgeProtocol.ReadMessage(new MemoryStream(Encoding.UTF8.GetBytes("日本語\n"))) == "日本語", "UTF8 IPC");
        Reject(() => BridgeProtocol.ReadMessage(new MemoryStream(Encoding.UTF8.GetBytes("incomplete"))), "truncated IPC");
        Reject(() => BridgeProtocol.ReadMessage(new MemoryStream(Encoding.UTF8.GetBytes(new string('a', BridgeProtocol.MaxMessageCharacters + 1) + "\n"))), "oversized IPC");
        var pipeName = "SomniumSteamLogin-test-" + Guid.NewGuid().ToString("N");
        using (var server = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous, 4096, 4096, WindowsPipeSecurity.CreateForCurrentUser()))
        {
            var read = Task.Run(() => { server.WaitForConnection(); return BridgeProtocol.ReadMessage(server); });
            using (var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out))
            {
                client.Connect(5000);
                var bytes = Encoding.UTF8.GetBytes("{\"secret\":\"example\"}\n");
                client.Write(bytes, 0, bytes.Length);
                Check(read.Wait(5000) && read.Result == "{\"secret\":\"example\"}", "real named pipe roundtrip");
            }
        }
        Console.WriteLine("PASS: " + checks + " protocol checks (including Windows named pipe transport)");
        return 0;
    }
}
