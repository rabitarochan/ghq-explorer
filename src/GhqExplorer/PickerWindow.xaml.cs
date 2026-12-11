using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GhqExplorer
{
    /// <summary>peco 風の絞り込みウィンドウ。</summary>
    public partial class PickerWindow : Window
    {
        private List<Repo> _all = new List<Repo>();
        private IntPtr _target;

        /// <summary>(移動先の Explorer HWND, 選択されたフォルダーのフルパス)</summary>
        public event Action<IntPtr, string> Selected;

        public PickerWindow()
        {
            InitializeComponent();
        }

        public async void ShowFor(IntPtr explorerHwnd)
        {
            _target = explorerHwnd;
            QueryBox.Text = "";

            Show();
            PositionOver(explorerHwnd);
            Activate();
            QueryBox.Focus();

            // キャッシュを即表示しつつ、裏で ghq list を取り直す
            ApplyFilter();
            _all = await Task.Run(() => Ghq.LoadRepos());
            ApplyFilter(keepSelection: true);
        }

        private void OnQueryChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

        private void OnRepoDoubleClick(object sender, MouseButtonEventArgs e) => Commit();

        private void OnDeactivated(object sender, EventArgs e) => Hide(); // 他をクリックしたら閉じる

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
            switch (e.Key)
            {
                case Key.Escape:
                case Key.G when ctrl:
                    Hide();
                    break;
                case Key.Enter:
                    Commit();
                    break;
                case Key.Down:
                case Key.N when ctrl:
                    Move(+1);
                    break;
                case Key.Up:
                case Key.P when ctrl:
                    Move(-1);
                    break;
                default:
                    return;
            }
            e.Handled = true;
        }

        private void ApplyFilter(bool keepSelection = false)
        {
            var previous = (RepoList.SelectedItem as Repo)?.Path;

            // peco の既定と同じく、空白区切りの全語を含むもの（大文字小文字無視）
            var terms = QueryBox.Text.Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries);
            var items = _all
                .Where(r => terms.All(t => r.Display.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();

            RepoList.ItemsSource = items;
            if (items.Count == 0) return;

            var index = keepSelection && previous != null
                ? Math.Max(0, items.FindIndex(r => r.Path == previous))
                : 0;
            RepoList.SelectedIndex = index;
            RepoList.ScrollIntoView(items[index]);
        }

        private void Move(int delta)
        {
            if (RepoList.Items.Count == 0) return;
            var i = Math.Max(0, Math.Min(RepoList.SelectedIndex + delta, RepoList.Items.Count - 1));
            RepoList.SelectedIndex = i;
            RepoList.ScrollIntoView(RepoList.SelectedItem);
        }

        private void Commit()
        {
            var repo = RepoList.SelectedItem as Repo;
            if (repo == null) return;
            Hide();
            Selected?.Invoke(_target, repo.Path);
        }

        /// <summary>Explorer ウィンドウの中央やや上に重ねて表示する。</summary>
        private void PositionOver(IntPtr hwnd)
        {
            RECT rc;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out rc)) return;
            var dpi = VisualTreeHelper.GetDpi(this);
            var cx = (rc.Left + rc.Right) / 2.0 / dpi.DpiScaleX;
            var top = (rc.Top + (rc.Bottom - rc.Top) / 5.0) / dpi.DpiScaleY;
            Left = cx - Width / 2;
            Top = top;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    }
}
