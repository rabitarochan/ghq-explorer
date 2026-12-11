using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace GhqExplorer
{
    /// <summary>
    /// 常駐アプリ本体。ウィンドウは持たず、Explorer 上の Ctrl+G でピッカーを出す。
    /// </summary>
    public partial class App : Application
    {
        private Mutex _mutex; // GC で解放されないようフィールドで保持
        private ExplorerHotkey _hotkey;
        private Forms.NotifyIcon _trayIcon;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (Setup.TryRun(e.Args.FirstOrDefault()))
            {
                Shutdown();
                return;
            }

            // 二重起動防止
            bool createdNew;
            _mutex = new Mutex(true, "GhqExplorer.SingleInstance", out createdNew);
            if (!createdNew)
            {
                Shutdown();
                return;
            }

            var picker = new PickerWindow();
            picker.Selected += (hwnd, path) => ExplorerNavigator.Navigate(hwnd, path);

            _hotkey = new ExplorerHotkey();
            _hotkey.Pressed += hwnd => picker.ShowFor(hwnd);

            _trayIcon = CreateTrayIcon();
        }

        private Forms.NotifyIcon CreateTrayIcon()
        {
            var name = Assembly.GetExecutingAssembly().GetName();
            var title = $"{name.Name} ({name.Version.ToString(3)})";

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add(title).Enabled = false;
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("終了", null, (s, e) => Shutdown());

            return new Forms.NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = title,
                ContextMenuStrip = menu,
                Visible = true,
            };
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _trayIcon?.Dispose(); // 終了後に通知領域へアイコンが残らないようにする
            _hotkey?.Dispose();
            _mutex?.Dispose();
            base.OnExit(e);
        }
    }
}
