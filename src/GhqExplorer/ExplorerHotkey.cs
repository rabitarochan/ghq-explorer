using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;

namespace GhqExplorer
{
    /// <summary>
    /// Explorer が前面にあるときだけ Ctrl+G をホットキーとして登録する。
    /// 常時グローバル登録すると他アプリの Ctrl+G を奪ってしまうため、
    /// フォアグラウンドウィンドウの変化を監視して登録/解除を切り替える。
    /// </summary>
    public sealed class ExplorerHotkey : IDisposable
    {
        private const int HotkeyId = 0x4748; // "GH"
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;
        private const uint VK_G = 0x47;
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;

        private readonly HwndSource _source;
        private readonly WinEventDelegate _winEventProc; // GC されないようフィールドで保持
        private readonly IntPtr _hook;
        private bool _registered;
        private IntPtr _currentExplorer;

        /// <summary>引数は押された時点で前面にあった Explorer のトップレベル HWND。</summary>
        public event Action<IntPtr> Pressed;

        public ExplorerHotkey()
        {
            // メッセージ専用ウィンドウ (HWND_MESSAGE = -3)
            var p = new HwndSourceParameters("GhqExplorerHotkey") { ParentWindow = new IntPtr(-3) };
            _source = new HwndSource(p);
            _source.AddHook(WndProc);

            _winEventProc = OnForegroundChanged;
            _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, _winEventProc, 0, 0, WINEVENT_OUTOFCONTEXT);

            // 起動時点の前面ウィンドウも判定しておく
            Update(GetForegroundWindow());
        }

        private void OnForegroundChanged(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint idEventThread, uint dwmsEventTime)
        {
            Update(hwnd);
        }

        private void Update(IntPtr hwnd)
        {
            if (IsExplorerWindow(hwnd))
            {
                _currentExplorer = hwnd;
                if (!_registered)
                    _registered = RegisterHotKey(_source.Handle, HotkeyId, MOD_CONTROL | MOD_NOREPEAT, VK_G);
            }
            else if (_registered)
            {
                UnregisterHotKey(_source.Handle, HotkeyId);
                _registered = false;
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
            {
                handled = true;
                Pressed?.Invoke(_currentExplorer);
            }
            return IntPtr.Zero;
        }

        private static bool IsExplorerWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            var sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);
            var cls = sb.ToString();
            // CabinetWClass: 通常のエクスプローラー / ExploreWClass: 旧来のツリー付き表示
            return cls == "CabinetWClass" || cls == "ExploreWClass";
        }

        public void Dispose()
        {
            if (_registered) UnregisterHotKey(_source.Handle, HotkeyId);
            if (_hook != IntPtr.Zero) UnhookWinEvent(_hook);
            _source.Dispose();
        }

        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint idEventThread, uint dwmsEventTime);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
    }
}
