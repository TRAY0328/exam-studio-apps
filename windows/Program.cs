using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ExamStudio
{
    internal static class Program
    {
        internal const string StartUrl = "https://exam-prep-studio.ai-trak-tray.workers.dev/";
        internal const string AppHost = "exam-prep-studio.ai-trak-tray.workers.dev";
        internal const string RuntimeUrl = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainWindow());
        }
    }

    /// <summary>
    /// EXAM STUDIO desktop shell: one window, Edge WebView2 inside, nothing else.
    /// </summary>
    internal sealed class MainWindow : Form
    {
        private readonly WebView2 _web = new WebView2();
        private readonly Label _splash = new Label();
        private FormBorderStyle _restoreStyle = FormBorderStyle.Sizable;
        private FormWindowState _restoreState = FormWindowState.Normal;
        private bool _initialized;

        public MainWindow()
        {
            Text = "EXAM STUDIO · 기말 마스터";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(560, 640);
            Size = new Size(1180, 840);
            BackColor = Color.FromArgb(0xF7, 0xF6, 0xF2);
            Icon = LoadAppIcon();
            KeyPreview = true;

            _web.Dock = DockStyle.Fill;
            _web.DefaultBackgroundColor = Color.FromArgb(0xF7, 0xF6, 0xF2);
            Controls.Add(_web);

            _splash.Text = "EXAM STUDIO\n불러오는 중…";
            _splash.TextAlign = ContentAlignment.MiddleCenter;
            _splash.Dock = DockStyle.Fill;
            _splash.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
            _splash.ForeColor = Color.FromArgb(0x5B, 0x60, 0x68);
            _splash.BackColor = Color.FromArgb(0xF7, 0xF6, 0xF2);
            Controls.Add(_splash);
            _splash.BringToFront();

            Load += async (s, e) => await StartWebViewAsync();
            KeyDown += OnKeyDown;
            FormClosing += (s, e) => { try { _web.Dispose(); } catch { } };
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                using (var stream = typeof(MainWindow).Assembly
                           .GetManifestResourceStream("ExamStudio.app.ico"))
                {
                    if (stream != null) return new Icon(stream);
                }
            }
            catch { }
            try
            {
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }
            return SystemIcons.Application;
        }

        private async System.Threading.Tasks.Task StartWebViewAsync()
        {
            try
            {
                var dataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EXAM STUDIO", "WebView2");
                Directory.CreateDirectory(dataDir);
                var env = await CoreWebView2Environment.CreateAsync(null, dataDir, null);
                await _web.EnsureCoreWebView2Async(env);

                var core = _web.CoreWebView2;
                var settings = core.Settings;
                settings.AreDevToolsEnabled = false;
                settings.AreDefaultScriptDialogsEnabled = true;
                settings.IsStatusBarEnabled = false;
                settings.AreDefaultContextMenusEnabled = true;
                settings.IsSwipeNavigationEnabled = true;
                settings.UserAgent = settings.UserAgent + " ExamStudioDesktop/2.1.0";

                core.NewWindowRequested += OnNewWindowRequested;
                core.PermissionRequested += (s, e) =>
                {
                    // Only audio is meaningful for the study app.
                    if (e.PermissionKind == CoreWebView2PermissionKind.Microphone)
                        e.State = CoreWebView2PermissionState.Allow;
                };
                core.ContainsFullScreenElementChanged += OnContainsFullScreenElementChanged;
                core.DownloadStarting += OnDownloadStarting;
                core.NavigationCompleted += (s, e) =>
                {
                    if (_splash.Visible)
                    {
                        _splash.Visible = false;
                        _web.Focus();
                    }
                    if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                        ShowOffline();
                };
                core.ProcessFailed += (s, e) => ShowOffline();

                _initialized = true;
                core.Navigate(Program.StartUrl);
            }
            catch (Exception ex)
            {
                ShowRuntimeMissing(ex);
            }
        }

        private void OnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            Uri uri;
            if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out uri)) return;

            if (uri.Host.Equals(Program.AppHost, StringComparison.OrdinalIgnoreCase) ||
                uri.Host.EndsWith(".ai-trak-tray.workers.dev", StringComparison.OrdinalIgnoreCase))
            {
                if (_initialized) _web.CoreWebView2.Navigate(uri.ToString());
            }
            else
            {
                OpenExternal(uri.ToString());
            }
        }

        private void OnContainsFullScreenElementChanged(object sender, object e)
        {
            bool full = _web.CoreWebView2.ContainsFullScreenElement;
            if (full)
            {
                _restoreStyle = FormBorderStyle;
                _restoreState = WindowState;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = _restoreStyle;
                WindowState = _restoreState;
            }
        }

        private void OnDownloadStarting(object sender, CoreWebView2DownloadStartingEventArgs e)
        {
            try
            {
                string name = Path.GetFileName(e.ResultFilePath);
                using (var dialog = new SaveFileDialog())
                {
                    dialog.FileName = string.IsNullOrWhiteSpace(name) ? "exam-studio-download" : name;
                    dialog.Title = "파일 저장";
                    dialog.Filter = "모든 파일 (*.*)|*.*";
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        e.ResultFilePath = dialog.FileName;
                    }
                    else
                    {
                        e.Cancel = true;
                    }
                }
            }
            catch { }
        }

        private void ShowOffline()
        {
            if (!_initialized || IsDisposed) return;
            var result = MessageBox.Show(this,
                "EXAM STUDIO에 접속하지 못했어요.\n네트워크 상태를 확인한 뒤 다시 시도해 주세요.\n\n지금 다시 시도할까요?",
                "연결할 수 없습니다", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
            if (result == DialogResult.Retry) _web.CoreWebView2.Navigate(Program.StartUrl);
        }

        private void ShowRuntimeMissing(Exception ex)
        {
            _splash.Visible = true;
            _splash.Text = "EXAM STUDIO\n\nMicrosoft Edge WebView2 런타임이 필요합니다.";
            var result = MessageBox.Show(this,
                "이 PC에는 Microsoft Edge WebView2 런타임이 없어 앱을 시작할 수 없습니다.\n\n"
                + "확인을 누르면 받을 수 있는 페이지를 엽니다. 설치 후 앱을 다시 실행해 주세요.\n\n"
                + "(" + ex.Message + ")",
                "WebView2 런타임 필요", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
            if (result == DialogResult.OK) OpenExternal(Program.RuntimeUrl);
        }

        private static void OpenExternal(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (!_initialized) return;
            if (e.KeyCode == Keys.F5 || (e.Control && e.KeyCode == Keys.R))
            {
                _web.CoreWebView2.Reload();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F11)
            {
                ToggleFullScreen();
                e.Handled = true;
            }
            else if (e.Control && e.Shift && e.KeyCode == Keys.B)   // browser-style back
            {
                if (_web.CoreWebView2.CanGoBack) _web.CoreWebView2.GoBack();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.BrowserBack)
            {
                if (_web.CoreWebView2.CanGoBack) _web.CoreWebView2.GoBack();
                e.Handled = true;
            }
        }

        private void ToggleFullScreen()
        {
            if (FormBorderStyle == FormBorderStyle.None)
            {
                FormBorderStyle = _restoreStyle;
                WindowState = _restoreState;
            }
            else
            {
                _restoreStyle = FormBorderStyle;
                _restoreState = WindowState;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Keep the taskbar entry tidy when the app is used all day.
            try { AllowTransparency = false; } catch { }
        }
    }
}
