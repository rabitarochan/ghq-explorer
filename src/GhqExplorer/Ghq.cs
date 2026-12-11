using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace GhqExplorer
{
    public sealed class Repo
    {
        public Repo(string display, string path)
        {
            Display = display;
            Path = path;
        }

        /// <summary>一覧に出す表示名（ghq root からの相対パス。例: github.com/x-motemen/ghq）</summary>
        public string Display { get; }

        /// <summary>Explorer で開くフルパス</summary>
        public string Path { get; }
    }

    public static class Ghq
    {
        public static List<Repo> LoadRepos()
        {
            try
            {
                // 長いルートから先に照合する（ルートが入れ子になっている場合の対策）
                var roots = Run("root --all")
                    .Select(r => Path.GetFullPath(r).TrimEnd('\\'))
                    .OrderByDescending(r => r.Length)
                    .ToList();

                return Run("list -p")
                    .Select(p =>
                    {
                        var full = Path.GetFullPath(p); // "/" 区切りで返っても "\" に正規化される
                        var root = roots.FirstOrDefault(r => full.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase));
                        var display = root == null ? full : full.Substring(root.Length + 1);
                        return new Repo(display.Replace('\\', '/'), full);
                    })
                    .OrderBy(r => r.Display, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch (Win32Exception)
            {
                // ghq が PATH に無い
                return new List<Repo>();
            }
        }

        private static List<string> Run(string arguments)
        {
            var psi = new ProcessStartInfo("ghq", arguments)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };

            string output;
            using (var p = Process.Start(psi))
            {
                output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
            }

            return output
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();
        }
    }
}
