#if UNITY_EDITOR_WIN
using System;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using SomniumSteamLogin;
using UnityEditor;
using UnityEngine;

// Installed only into the generated SDK copy during verification; not in the add-on package.
public static class UnityIntegrationCheck
{
    public static void Run()
    {
        try
        {
            var urlGetter = typeof(SomniumSteamLoginWindow).GetMethod("SdkUrl", BindingFlags.NonPublic | BindingFlags.Static);
            var baseUrl = (string)urlGetter.Invoke(null, new object[] { "BaseIdentityAddress" });
            var path = (string)urlGetter.Invoke(null, new object[] { "LoginByToken" });
            var endpoint = new Uri(baseUrl + path);
            if (endpoint.Scheme != "https" || endpoint.Host != "identity.somniumspace.org") throw new Exception("SDK server mismatch");
            Debug.Log("STEAM_LOGIN_CHECK: SDK endpoint getter compatibility PASS: " + endpoint.AbsoluteUri);
            var security = WindowsPipeSecurity.CreateForCurrentUser();
            var pipeName = "SomniumSteamLogin-check-" + Guid.NewGuid().ToString("N");
            using (var pipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 4096, 4096, security))
            {
                var read = Task.Run(() => { pipe.WaitForConnection(); return BridgeProtocol.ReadMessage(pipe); });
                using (var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out))
                {
                    client.Connect(5000);
                    var bytes = Encoding.UTF8.GetBytes("unity-ipc-test\n");
                    client.Write(bytes, 0, bytes.Length);
                    if (!read.Wait(5000) || read.Result != "unity-ipc-test") throw new Exception("IPC round trip failed");
                }
            }
            Debug.Log("STEAM_LOGIN_CHECK: Unity Mono + Windows user ACL + named pipe transport PASS");
            foreach (var name in new[] { "SomniumSteamLogin.Helper.exe", "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll" })
            {
                if (!File.Exists("Assets/SomniumSteamLogin/Editor/Payload/" + name + ".bytes")) throw new Exception("Missing helper payload");
            }
            Debug.Log("STEAM_LOGIN_CHECK: All helper payload assets PASS");
            Debug.Log("STEAM_LOGIN_CHECK: ALL PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogError("STEAM_LOGIN_CHECK: FAIL " + error.GetType().Name + " " + error.Message + "\n" + error.StackTrace);
            EditorApplication.Exit(1);
        }
    }
}
#endif
