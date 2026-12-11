using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace GhqExplorer
{
    /// <summary>/install と /uninstall の処理。管理者権限なしで、現在のユーザーにだけ入れる。</summary>
    public static class Setup
    {
        private const string Name = "GhqExplorer";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        private static readonly string InstallDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Name);
        private static readonly string InstalledExe = Path.Combine(InstallDir, Name + ".exe");

        /// <summary>セットアップ用の引数なら処理して true を返す。</summary>
        public static bool TryRun(string command)
        {
            try
            {
                switch (command)
                {
                    case "/install":
                        Install();
                        MessageBox.Show("インストールしました。\nエクスプローラーで Ctrl+G を押すと使えます。", Name);
                        return true;
                    case "/uninstall":
                        Uninstall();
                        MessageBox.Show("アンインストールしました。", Name);
                        return true;
                    default:
                        return false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Name, MessageBoxButton.OK, MessageBoxImage.Error);
                return true;
            }
        }

        private static void Install()
        {
            StopRunning();

            Directory.CreateDirectory(InstallDir);
            var self = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(self, InstalledExe, StringComparison.OrdinalIgnoreCase))
                File.Copy(self, InstalledExe, overwrite: true);

            // ログイン時に自動で起動させる
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                key.SetValue(Name, "\"" + InstalledExe + "\"");

            Process.Start(InstalledExe);
        }

        private static void Uninstall()
        {
            StopRunning();

            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                key.DeleteValue(Name, throwOnMissingValue: false);

            if (!File.Exists(InstalledExe)) return;

            // 自分自身が InstalledExe のとき、実行中の exe は削除できないが移動はできる
            File.Move(InstalledExe, Path.Combine(Path.GetTempPath(), Name + "-" + Guid.NewGuid() + ".exe"));
            try { Directory.Delete(InstallDir); }
            catch (IOException) { } // ターミナルで開いているなど。空のフォルダーが残るだけなので無視する
        }

        /// <summary>常駐中の GhqExplorer を止める（他のユーザーのものには触らない）。</summary>
        private static void StopRunning()
        {
            var self = Process.GetCurrentProcess();
            foreach (var p in Process.GetProcessesByName(Name))
            {
                if (p.Id == self.Id || p.SessionId != self.SessionId) continue;
                p.Kill();
                p.WaitForExit();
            }
        }
    }
}
