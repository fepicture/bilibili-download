using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BilibiliDownload
{
    internal enum DownloadMode { Video, Audio }

    internal static class VideoLink
    {
        private static readonly Regex Id = new Regex(@"^(?:BV[0-9A-Za-z]{10}|av[0-9]+)$");
        private static readonly Regex Links = new Regex(@"https?://[^\s<>""'，。！？、）】》”]+", RegexOptions.IgnoreCase);
        private static readonly Regex Page = new Regex(@"(?:^\?|&)p=([0-9]+)(?:&|$)");
        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        }) { Timeout = TimeSpan.FromSeconds(15) };

        internal static Uri Parse(string text)
        {
            text = (text ?? "").Trim();
            if (Id.IsMatch(text)) return new Uri("https://www.bilibili.com/video/" + text + "/");
            foreach (Match match in Links.Matches(text))
            {
                Uri link;
                if (Uri.TryCreate(match.Value.TrimEnd(')', '.', ',', ']', '!', ';'), UriKind.Absolute, out link))
                {
                    var result = Normalize(link);
                    if (result != null) return result;
                }
            }
            throw new ArgumentException("请输入 B 站普通视频链接、b23.tv 短链接，或 BV／av 号。");
        }

        private static Uri Normalize(Uri link)
        {
            if ((link.Scheme != Uri.UriSchemeHttps && link.Scheme != Uri.UriSchemeHttp)
                || !link.IsDefaultPort || !string.IsNullOrEmpty(link.UserInfo)) return null;
            switch (link.IdnHost)
            {
                case "bilibili.com":
                case "www.bilibili.com":
                case "m.bilibili.com":
                    var path = link.AbsolutePath.TrimEnd('/').Split('/');
                    if (path.Length != 3 || path[1] != "video" || !Id.IsMatch(path[2])) return null;
                    var page = Page.Match(link.Query);
                    int number;
                    var query = page.Success && int.TryParse(page.Groups[1].Value, out number) && number > 0
                        ? "?p=" + number.ToString(CultureInfo.InvariantCulture) : "";
                    return new Uri("https://www.bilibili.com/video/" + path[2] + "/" + query);
                case "b23.tv":
                    return Regex.IsMatch(link.AbsolutePath, @"^/[A-Za-z0-9_-]+/?$")
                        ? new Uri("https://b23.tv" + link.AbsolutePath) : null;
                default:
                    return null;
            }
        }

        internal static async Task<Uri> ResolveAsync(Uri uri)
        {
            for (int hop = 0; hop < 5 && uri.IdnHost == "b23.tv"; hop++)
            {
                using (var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                {
                    var code = (int)response.StatusCode;
                    var location = response.Headers.Location;
                    if (code < 300 || code >= 400 || location == null)
                        throw new InvalidOperationException("短链接无法打开（HTTP " + code + "）。请试试视频的完整链接。");
                    uri = Normalize(new Uri(uri, location));
                    if (uri == null) throw new InvalidOperationException("短链接没有指向可识别的 B 站普通视频。");
                }
            }
            if (uri.IdnHost == "b23.tv") throw new InvalidOperationException("短链接跳转过多。请试试视频的完整链接。");
            return uri;
        }
    }

    internal static class ToolPaths
    {
        internal static string Find(string filename)
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            var directories = new List<string> { Path.Combine(root, "tools"), root };
            directories.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator));
            foreach (string entry in directories)
            {
                var directory = entry.Trim().Trim('"');
                if (!Path.IsPathRooted(directory)) continue;
                var candidate = Path.Combine(directory, filename);
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }
    }

    internal static class DownloadEngine
    {
        private const string ProgressPrefix = "PROGRESS:";
        private const string FilePrefix = "FILE:";
        private const string MergePrefix = "MERGE:";

        internal static string[] Arguments(Uri uri, string folder, DownloadMode mode, string ffmpeg)
        {
            var args = new List<string>
            {
                "--ignore-config", "--no-plugin-dirs", "--no-playlist", "--no-overwrites", "--windows-filenames",
                "--trim-filenames", "130", "--encoding", "utf-8", "--color", "never",
                "--socket-timeout", "20", "--retries", "3", "--fragment-retries", "3",
                "--newline", "--progress", "--progress-delta", "0.25", "--no-simulate",
                "--progress-template", "download:" + ProgressPrefix + "%(progress._percent_str)s",
                "--progress-template", "postprocess:" + MergePrefix + "%(progress.status)s",
                "--print", "after_move:" + FilePrefix + "%(filepath)s",
                "-P", Path.GetFullPath(folder), "-o", "%(title)s [%(id)s].%(ext)s", "-f",
                mode == DownloadMode.Audio ? "ba[ext=m4a]"
                    : ffmpeg == null ? "b[ext=mp4]" : "bv[ext=mp4]+ba[ext=m4a]/b[ext=mp4]"
            };
            if (mode == DownloadMode.Video && ffmpeg != null)
                args.AddRange(new[] { "--ffmpeg-location", ffmpeg, "--merge-output-format", "mp4" });
            args.AddRange(new[] { "--", uri.AbsoluteUri });
            return args.ToArray();
        }

        internal static string Quote(string argument)
        {
            // Backslashes before a quote or the final delimiter are special in Windows argv.
            return "\"" + Regex.Replace(argument, @"(\\*)(""|$)", match =>
                new string('\\', 2 * match.Groups[1].Length + (match.Groups[2].Value == "\"" ? 1 : 0))
                + match.Groups[2].Value) + "\"";
        }

        internal static int? Percent(string line)
        {
            if (!line.StartsWith(ProgressPrefix, StringComparison.Ordinal)) return null;
            double progress;
            var value = line.Substring(ProgressPrefix.Length).Trim().TrimEnd('%');
            return double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out progress)
                ? (int?)Math.Min(100, Math.Max(0, (int)progress)) : null;
        }

        internal static bool IsMerging(string line) { return line.StartsWith(MergePrefix, StringComparison.Ordinal); }

        internal static Task<string> RunAsync(string downloader, string ffmpeg, Uri uri, string folder,
            DownloadMode mode, IProgress<string> output)
        {
            return Task.Run(() => Run(downloader, ffmpeg, uri, folder, mode, output));
        }

        private static string Run(string downloader, string ffmpeg, Uri uri, string folder,
            DownloadMode mode, IProgress<string> output)
        {
            string file = null;
            string error = null;
            var startInfo = new ProcessStartInfo
            {
                FileName = downloader,
                Arguments = string.Join(" ", Array.ConvertAll(Arguments(uri, folder, mode, ffmpeg), Quote)),
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = folder,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            using (var process = new Process { StartInfo = startInfo })
            {
                process.OutputDataReceived += (sender, e) =>
                {
                    if (string.IsNullOrWhiteSpace(e.Data)) return;
                    if (e.Data.StartsWith(FilePrefix, StringComparison.Ordinal)) file = e.Data.Substring(FilePrefix.Length);
                    else if (output != null) output.Report(e.Data);
                };
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (string.IsNullOrWhiteSpace(e.Data)) return;
                    if (e.Data.StartsWith("ERROR:", StringComparison.Ordinal)) error = e.Data;
                    if (output != null) output.Report(e.Data);
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string hint = mode == DownloadMode.Video && ffmpeg == null
                        ? "缺少 FFmpeg 时只能下载已有的合并 MP4。可以安装 FFmpeg，或选择仅下载音频。"
                        : "下载失败。请核对视频链接或更新 yt-dlp。";
                    throw new InvalidOperationException(hint + (error == null ? "" : Environment.NewLine + error));
                }
            }

            if (string.IsNullOrWhiteSpace(file)) throw new InvalidOperationException("下载器没有报告已保存的文件。");
            string fullPath = Path.GetFullPath(file);
            string extension = mode == DownloadMode.Audio ? ".m4a" : ".mp4";
            if (!string.Equals(Path.GetDirectoryName(fullPath).TrimEnd('\\'), Path.GetFullPath(folder).TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("输出路径与所选目录不一致。");
            if (!string.Equals(Path.GetExtension(fullPath), extension, StringComparison.OrdinalIgnoreCase)
                || !File.Exists(fullPath) || new FileInfo(fullPath).Length == 0)
                throw new InvalidOperationException("下载器报告的媒体文件不存在或不完整。");
            return fullPath;
        }
    }
}
