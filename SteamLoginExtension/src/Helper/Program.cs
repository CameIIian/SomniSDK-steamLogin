using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SomniumSteamLogin
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length != 2 || !System.Text.RegularExpressions.Regex.IsMatch(args[0], @"\ASomniumSteamLogin-[a-f0-9]{32}\z") ||
                !System.Text.RegularExpressions.Regex.IsMatch(args[1], @"\A[a-f0-9]{64}\z"))
            {
                MessageBox.Show("Unity の Somnium SDK > Steam Login から起動してください。", "Somnium Steam Login");
                return 2;
            }
            try { Application.Run(new LoginForm(args[0], args[1])); return 0; }
            catch { MessageBox.Show("ログイン画面を起動できませんでした。WebView2 Runtime のインストールを確認してください。", "Somnium Steam Login"); return 1; }
        }
    }

    internal sealed class LoginForm : Form
    {
        private const string ReadSessionScript = @"(() => {
            if (location.origin !== 'https://somniumspace.com') return null;
            try {
                const user = JSON.parse(localStorage.getItem('user') || 'null');
                if (!user || typeof user.token !== 'string' || !user.token) return null;
                return { origin: location.origin, token: user.token,
                    name: String(user.nickName || user.nickname || user.NickName || '') };
            } catch (_) { return null; }
        })()";

        private readonly string pipeName;
        private readonly string secret;
        private readonly string profileDirectory;
        private readonly WebView2 browser = new WebView2 { Dock = DockStyle.Fill };
        private readonly Label address = new Label { Dock = DockStyle.Top, Height = 30, AutoEllipsis = true, Padding = new Padding(8) };
        private readonly Label status = new Label { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(8) };
        private readonly Button accept = new Button { Dock = DockStyle.Bottom, Height = 42, Text = "このアカウントで SDK にログイン", Enabled = false };
        private readonly Timer timer = new Timer { Interval = 750 };
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = BridgeProtocol.MaxMessageCharacters };
        private readonly DateTime deadline = DateTime.UtcNow.AddSeconds(BridgeProtocol.LoginTimeoutSeconds);
        private bool reading;
        private bool sent;
        private bool closing;
        private string pendingToken;
        private int navigationGeneration;

        public LoginForm(string pipeName, string secret)
        {
            this.pipeName = pipeName;
            this.secret = secret;
            profileDirectory = Path.Combine(Path.GetTempPath(), "SomniumSteamLogin", Guid.NewGuid().ToString("N"));
            Text = "Somnium SDK — Steam ログイン";
            ClientSize = new Size(1020, 800);
            MinimumSize = new Size(720, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(browser);
            Controls.Add(address);
            Controls.Add(accept);
            Controls.Add(status);
            status.Text = "公式の Steam 認証画面を開いています。パスワードは Steam の画面で入力してください。";
            Shown += async (sender, e) => await InitializeBrowser();
            accept.Click += async (sender, e) => await AcceptSession();
            timer.Tick += async (sender, e) => await CheckSession();
        }

        private async Task InitializeBrowser()
        {
            try
            {
                var environment = await CoreWebView2Environment.CreateAsync(null, profileDirectory);
                await browser.EnsureCoreWebView2Async(environment);
                if (closing) return;
                var core = browser.CoreWebView2;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.AreHostObjectsAllowed = false;
                core.Settings.IsWebMessageEnabled = false;
                core.Settings.IsPasswordAutosaveEnabled = false;
                core.Settings.IsGeneralAutofillEnabled = false;
                core.NavigationStarting += (sender, e) =>
                {
                    navigationGeneration++;
                    pendingToken = null;
                    accept.Enabled = false;
                    e.Cancel = !BridgeProtocol.IsAllowedNavigation(e.Uri);
                    if (e.Cancel) status.Text = "このリンクは専用ログイン画面では開けません。公式の認証操作を続けてください。";
                };
                core.SourceChanged += (sender, e) =>
                {
                    Uri current;
                    // Callback query strings may contain credentials; show the origin and path only.
                    address.Text = Uri.TryCreate(core.Source, UriKind.Absolute, out current) ? current.GetLeftPart(UriPartial.Path) : "";
                };
                core.NewWindowRequested += (sender, e) =>
                {
                    e.Handled = true;
                    if (BridgeProtocol.IsAllowedNavigation(e.Uri)) core.Navigate(e.Uri);
                };
                core.PermissionRequested += (sender, e) => e.State = CoreWebView2PermissionState.Deny;
                core.DownloadStarting += (sender, e) => e.Cancel = true;
                core.NavigationCompleted += (sender, e) =>
                {
                    if (!e.IsSuccess) status.Text = "ページの読み込みに失敗しました。ウィンドウを閉じ、Unity から再試行してください。";
                };
                timer.Start();
                try
                {
                    using (var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }))
                    {
                        client.Timeout = TimeSpan.FromSeconds(25);
                        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 SomniumSDKSteamLogin/1.0");
                        var response = await client.GetAsync(BridgeProtocol.IdentityOrigin + "/v3/identity/api/Steam/login");
                        response.EnsureSuccessStatusCode();
                        var url = json.Deserialize<string>(await response.Content.ReadAsStringAsync());
                        Uri uri;
                        if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || uri.Host != "steamcommunity.com" ||
                            uri.AbsolutePath != "/openid/login" || !BridgeProtocol.IsAllowedNavigation(url))
                            throw new InvalidDataException();
                        if (!closing) core.Navigate(url);
                    }
                }
                catch
                {
                    if (!closing)
                    {
                        status.Text = "公式サイトで「Login with Steam」を選択してください。";
                        core.Navigate(BridgeProtocol.Website);
                    }
                }
            }
            catch
            {
                status.Text = "ログイン画面を起動できません。Microsoft Edge WebView2 Runtime を確認してください。";
                await Send(new BridgeMessage { error = "WebView2 Runtime またはログイン画面の初期化に失敗しました。" });
            }
        }

        private async Task CheckSession()
        {
            if (closing || sent || reading) return;
            if (DateTime.UtcNow >= deadline) { Close(); return; }
            if (browser.CoreWebView2 == null || !BridgeProtocol.IsSessionOrigin(browser.Source == null ? "" : browser.Source.AbsoluteUri)) return;
            reading = true;
            var generation = navigationGeneration;
            try
            {
                var result = await browser.ExecuteScriptAsync(ReadSessionScript);
                if (closing || generation != navigationGeneration || !BridgeProtocol.IsSessionOrigin(browser.CoreWebView2.Source)) return;
                var session = json.Deserialize<Dictionary<string, object>>(result);
                object origin, token, name;
                if (session == null || !session.TryGetValue("origin", out origin) || (string)origin != "https://somniumspace.com" ||
                    !session.TryGetValue("token", out token) || !(token is string)) return;
                pendingToken = BridgeProtocol.NormalizeToken((string)token);
                session.TryGetValue("name", out name);
                status.Text = "Somnium の認証を取得しました。下のボタンで Unity SDK に引き継ぎます。" +
                    (name is string && ((string)name).Length > 0 ? "\r\nアカウント: " + ((string)name).Substring(0, Math.Min(80, ((string)name).Length)) : "");
                accept.Enabled = true;
            }
            catch { /* Navigation and intermediate login states are expected. Never log session data. */ }
            finally { reading = false; }
        }

        private async Task AcceptSession()
        {
            if (string.IsNullOrEmpty(pendingToken) || sent || closing || !BridgeProtocol.IsSessionOrigin(browser.CoreWebView2.Source)) return;
            accept.Enabled = false;
            timer.Stop();
            var token = pendingToken;
            pendingToken = null;
            if (await Send(new BridgeMessage { token = token })) Close();
            else status.Text = "Unity への接続が切れました。画面を閉じて SDK から再試行してください。";
        }

        private async Task<bool> Send(BridgeMessage message)
        {
            if (sent) return false;
            sent = true;
            message.secret = secret;
            try
            {
                using (var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.Asynchronous))
                {
                    await pipe.ConnectAsync(5000);
                    using (var writer = new StreamWriter(pipe, new UTF8Encoding(false)))
                    {
                        await writer.WriteLineAsync(json.Serialize(message));
                        await writer.FlushAsync();
                    }
                }
                return true;
            }
            catch { return false; }
            finally { message.token = null; message.secret = null; }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            closing = true;
            timer.Stop();
            timer.Dispose();
            pendingToken = null;
            browser.Dispose();
            // Only delete this instance's random directory, after the WebView processes release it.
            var directory = profileDirectory;
            Task.Run(async () =>
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    try { if (Directory.Exists(directory)) Directory.Delete(directory, true); return; }
                    catch (IOException) { await Task.Delay(250); }
                    catch (UnauthorizedAccessException) { await Task.Delay(250); }
                }
            }).Wait(4000);
            base.OnFormClosed(e);
        }
    }
}
