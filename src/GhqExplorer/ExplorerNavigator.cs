using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GhqExplorer
{
    /// <summary>
    /// Shell.Application の ShellWindows から目的の Explorer（Windows 11 ではアクティブなタブ）を探して移動させる。
    /// </summary>
    public static class ExplorerNavigator
    {
        // QueryService に ref で渡すため readonly にしない
        private static Guid SID_STopLevelBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
        private static Guid IID_IShellBrowser = new Guid("000214E2-0000-0000-C000-000000000046");

        public static void Navigate(IntPtr explorerHwnd, string path)
        {
            if (explorerHwnd == IntPtr.Zero || !TryNavigateExisting(explorerHwnd, path))
            {
                // 見つからなければ新しいウィンドウで開く
                Process.Start("explorer.exe", "\"" + path + "\"");
                return;
            }
            SetForegroundWindow(explorerHwnd);
        }

        private static bool TryNavigateExisting(IntPtr explorerHwnd, string path)
        {
            // Windows 11 のタブ付き Explorer では、最初に見つかる ShellTabWindowClass がアクティブなタブ
            var activeTab = FindWindowEx(explorerHwnd, IntPtr.Zero, "ShellTabWindowClass", null);

            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType == null) return false;

            dynamic shell = Activator.CreateInstance(shellType);
            dynamic windows = shell.Windows();

            dynamic fallback = null;
            int count = windows.Count;
            for (var i = 0; i < count; i++)
            {
                dynamic w = windows.Item(i);
                if (w == null) continue;

                IntPtr top;
                try { top = new IntPtr(Convert.ToInt64(w.HWND)); }
                catch { continue; }
                if (top != explorerHwnd) continue;

                if (activeTab == IntPtr.Zero || GetTabHwnd(w) == activeTab)
                {
                    w.Navigate2(path);
                    return true;
                }
                if (fallback == null) fallback = w;
            }

            if (fallback != null)
            {
                fallback.Navigate2(path);
                return true;
            }
            return false;
        }

        /// <summary>ShellWindows の要素から IShellBrowser を取り出し、そのタブのウィンドウハンドルを得る。</summary>
        private static IntPtr GetTabHwnd(object shellWindow)
        {
            var sp = shellWindow as IComServiceProvider;
            if (sp == null) return IntPtr.Zero;

            IntPtr ptr;
            if (sp.QueryService(ref SID_STopLevelBrowser, ref IID_IShellBrowser, out ptr) != 0 || ptr == IntPtr.Zero)
                return IntPtr.Zero;
            try
            {
                var browser = (IOleWindowLike)Marshal.GetObjectForIUnknown(ptr);
                IntPtr hwnd;
                return browser.GetWindow(out hwnd) == 0 ? hwnd : IntPtr.Zero;
            }
            finally
            {
                Marshal.Release(ptr);
            }
        }

        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IComServiceProvider
        {
            [PreserveSig]
            int QueryService(ref Guid guidService, ref Guid riid, out IntPtr ppvObject);
        }

        // IShellBrowser は IOleWindow を継承しており、vtable の先頭が GetWindow。必要な分だけ宣言する。
        [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IOleWindowLike
        {
            [PreserveSig]
            int GetWindow(out IntPtr phwnd);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string windowTitle);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}
