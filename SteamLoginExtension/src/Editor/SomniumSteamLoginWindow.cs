#if UNITY_EDITOR_WIN
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using SomniumSpace.Common.Response;
using SomniumSpace.SDK.Controllers;
using SomniumSpace.SDK.Editor.Controllers;
using SomniumSpace.SDK.Managers;
using SomniumSpace.User;
using UnityEditor;
using UnityEngine;

namespace SomniumSteamLogin
{
    public sealed class SomniumSteamLoginWindow : EditorWindow
    {
        // SDK 3.2.1 exposes LoginController publicly, but its URL provider is internal.
        // Read only these existing getters; the original assemblies are never patched.
        private static string SdkUrl(string property)
        {
            var type = typeof(LoginController).Assembly.GetType("SomniumSpace.SDK.Editor.Helpers.UrlHelper", true);
            var getter = type.GetProperty(property, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (getter == null) throw new InvalidOperationException("この SDK バージョンの認証 API に対応していません。");
            return (string)getter.GetValue(null);
        }
        private readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();
        private NamedPipeServerStream pipe;
        private Process helper;
        private int generation;
        private bool busy;
        private bool verifying;
        private double helperExitedAt;
        private double deadline;
        private string status = "Steam アカウントで公式サイトにログインし、認証を SDK に引き継ぎます。";
        private MessageType messageType = MessageType.Info;
        private bool remember;
        private string verificationEndpoint;

        [MenuItem("Somnium SDK/Steam Login", false, 101)]
        public static void Open()
        {
            var window = GetWindow<SomniumSteamLoginWindow>("Steam Login");
            window.minSize = new Vector2(480, 280);
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.update += Tick;
            AssemblyReloadEvents.beforeAssemblyReload += Cancel;
            EditorApplication.quitting += Cancel;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            AssemblyReloadEvents.beforeAssemblyReload -= Cancel;
            EditorApplication.quitting -= Cancel;
            Cancel();
        }

        private void OnGUI()
        {
            GUILayout.Space(12);
            GUILayout.Label("Somnium SDK — Steam ログイン", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(status, messageType);
            if (LoginController.IsLoggedIn)
            {
                GUILayout.Label("ログイン中: " + DataController.GetNickName);
                GUILayout.Label("ユーザー ID: " + DataController.GetUserID);
                EditorGUILayout.HelpBox("アバターを選択し、既存の Build & Upload からアップロードできます。", MessageType.Info);
            }
            using (new EditorGUI.DisabledScope(busy))
            {
                remember = EditorGUILayout.ToggleLeft("次回もログインを維持する（SDK 標準の保存設定）", remember);
                if (GUILayout.Button("Steam でログイン", GUILayout.Height(34))) BeginLogin();
                if (LoginController.IsLoggedIn && GUILayout.Button("SDK からログアウト"))
                {
                    LoginController.LogOut();
                    status = "SDK からログアウトしました。";
                    messageType = MessageType.Info;
                }
            }
            if (busy && GUILayout.Button("キャンセル"))
            {
                Cancel();
                status = "ログインをキャンセルしました。";
                messageType = MessageType.Info;
            }
            GUILayout.Space(8);
            GUILayout.Label("Windows 64-bit / Microsoft Edge WebView2 Runtime が必要です。", EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("WebView2 Runtime の公式ダウンロードページ"))
                Application.OpenURL("https://developer.microsoft.com/microsoft-edge/webview2/");
        }

        private void BeginLogin()
        {
            if (busy) return;
            try
            {
                // A production website token must never be sent to a different SDK server.
                Uri endpoint;
                if (!Uri.TryCreate(SdkUrl("BaseIdentityAddress"), UriKind.Absolute, out endpoint) ||
                    endpoint.Scheme != "https" || endpoint.Host != "identity.somniumspace.org" || !endpoint.IsDefaultPort || !string.IsNullOrEmpty(endpoint.UserInfo))
                    throw new InvalidOperationException("SDK を本番サーバーに切り替えてからログインしてください。");
                verificationEndpoint = SdkUrl("BaseIdentityAddress") + SdkUrl("LoginByToken");
                var verificationUri = new Uri(verificationEndpoint);
                if (verificationUri.GetLeftPart(UriPartial.Authority) != BridgeProtocol.IdentityOrigin)
                    throw new InvalidOperationException("SDK の認証先を確認できません。");
                var executable = PrepareHelper();
                var pipeName = "SomniumSteamLogin-" + Guid.NewGuid().ToString("N");
                var secretBytes = new byte[32];
                using (var random = RandomNumberGenerator.Create()) random.GetBytes(secretBytes);
                var secret = BitConverter.ToString(secretBytes).Replace("-", "").ToLowerInvariant();
                var security = WindowsPipeSecurity.CreateForCurrentUser();
                pipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous, 4096, 4096, security);
                var currentPipe = pipe;
                int currentGeneration = ++generation;
                busy = true;
                verifying = false;
                helperExitedAt = 0;
                deadline = EditorApplication.timeSinceStartup + BridgeProtocol.LoginTimeoutSeconds;
                status = "専用ログイン画面で Steam 認証を完了し、「このアカウントで SDK にログイン」を押してください。";
                messageType = MessageType.Info;
                // Pipe name and random nonce are the only arguments; tokens never appear in a command line or file.
                helper = Process.Start(new ProcessStartInfo(executable, pipeName + " " + secret)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(executable),
                    CreateNoWindow = true
                });
                Task.Run(() =>
                {
                    try
                    {
                        currentPipe.WaitForConnection();
                        var message = BridgeProtocol.ReadMessage(currentPipe);
                        mainThread.Enqueue(() => Receive(currentGeneration, secret, message));
                    }
                    catch
                    {
                        mainThread.Enqueue(() => Fail(currentGeneration, "ログイン画面との接続が終了しました。もう一度お試しください。"));
                    }
                });
            }
            catch (Exception error)
            {
                Cancel();
                status = error is InvalidOperationException || error is FileNotFoundException ? error.Message :
                    "ログイン画面を起動できませんでした。生成物を再インポートし、Windows の実行制限を確認してください。";
                messageType = MessageType.Error;
            }
        }

        private string PrepareHelper()
        {
            var script = MonoScript.FromScriptableObject(this);
            var source = Path.Combine(Path.GetDirectoryName(AssetDatabase.GetAssetPath(script)), "Payload");
            var target = Path.GetFullPath(Path.Combine("Library", "SomniumSteamLogin", "Helper"));
            Directory.CreateDirectory(target);
            foreach (var name in new[] { "SomniumSteamLogin.Helper.exe", "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll" })
            {
                var asset = Path.Combine(source, name + ".bytes");
                if (!File.Exists(asset)) throw new FileNotFoundException("ログイン用ファイルが不足しています。配布パッケージを再インポートしてください。");
                File.Copy(asset, Path.Combine(target, name), true);
            }
            return Path.Combine(target, "SomniumSteamLogin.Helper.exe");
        }

        private void Receive(int operation, string secret, string text)
        {
            if (!busy || generation != operation) return;
            try
            {
                var message = JsonUtility.FromJson<BridgeMessage>(text);
                if (message == null || !BridgeProtocol.IsValidSecret(secret, message.secret)) throw new InvalidDataException();
                if (!string.IsNullOrEmpty(message.error)) { Fail(operation, "WebView2 Runtime またはログイン画面の初期化に失敗しました。"); return; }
                var token = BridgeProtocol.NormalizeToken(message.token);
                message.token = null;
                verifying = true;
                status = "Somnium の公式サーバーで SDK 用の認証を検証しています…";
                deadline = EditorApplication.timeSinceStartup + 45;
                // The SDK sends this string verbatim as the Authorization header.
                NetworkManager.TryLoginByToken(verificationEndpoint,
                    response => mainThread.Enqueue(() => CompleteVerification(operation, response)), "Bearer " + token);
            }
            catch { Fail(operation, "ログイン情報を受け取れませんでした。再度 Steam ログインを行ってください。"); }
        }

        private void CompleteVerification(int operation, ResponseObject response)
        {
            if (!busy || generation != operation) return;
            try
            {
                if (SdkUrl("BaseIdentityAddress") + SdkUrl("LoginByToken") != verificationEndpoint) throw new InvalidOperationException();
                if (response == null || response.Status != ResponseStatus.SUCCESS) throw new InvalidDataException();
                var user = response.LoadAs<SDKUserDTO>(7, true);
                if (user == null || string.IsNullOrWhiteSpace(user.Id)) throw new InvalidDataException();
                user.Token = "Bearer " + BridgeProtocol.NormalizeToken(user.Token);
                // Match the SDK's own login commit order; User raises its existing OnLogin notification.
                DataController.RememberMe = remember;
                DataController.Token = user.Token;
                DataController.User = user;
                Cancel();
                status = "Steam アカウントで SDK にログインしました。Build & Upload を利用できます。";
                messageType = MessageType.Info;
            }
            catch { Fail(operation, "SDK の認証が拒否されました。Steam と Somnium アカウントの連携、アカウント状態、ネットワークを確認してください。"); }
            Repaint();
        }

        private void Fail(int operation, string message)
        {
            if (!busy || generation != operation) return;
            Cancel();
            status = message;
            messageType = MessageType.Error;
            Repaint();
        }

        private void Tick()
        {
            Action action;
            while (mainThread.TryDequeue(out action)) action();
            if (!busy) return;
            if (EditorApplication.timeSinceStartup > deadline)
                Fail(generation, "ログインがタイムアウトしました。もう一度お試しください。");
            if (busy && !verifying && helper != null && helper.HasExited)
            {
                if (helperExitedAt == 0) helperExitedAt = EditorApplication.timeSinceStartup;
                // Give the pipe reader a short grace period to queue the completed message.
                if (EditorApplication.timeSinceStartup - helperExitedAt > 2)
                    Fail(generation, "ログイン画面を閉じました。必要な場合はもう一度ログインしてください。");
            }
        }

        private void Cancel()
        {
            ++generation;
            busy = false;
            try { if (pipe != null) pipe.Dispose(); } catch (IOException) { }
            pipe = null;
            if (helper != null)
            {
                try { if (!helper.HasExited) helper.CloseMainWindow(); } catch (InvalidOperationException) { }
                helper.Dispose();
                helper = null;
            }
        }
    }
}
#endif
