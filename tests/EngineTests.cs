using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace BilibiliDownload
{
    internal static class EngineTests
    {
        private const string SampleId = "BV1GJ411x7h7";

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length > 0 && args[0] == "--ignore-config") return FakeDownloader(args);
            try
            {
                if (args.Length == 5 && args[0] == "--live")
                {
                    System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.SystemDefault;
                    var uri = VideoLink.ResolveAsync(VideoLink.Parse(args[4])).GetAwaiter().GetResult();
                    var result = DownloadEngine.RunAsync(args[1], args[2] == "-" ? null : args[2], uri,
                        args[3], args[2] == "-" ? DownloadMode.Audio : DownloadMode.Video, new Recorder(Console.WriteLine))
                        .GetAwaiter().GetResult();
                    Console.WriteLine("Saved: " + result);
                    return 0;
                }
                RunTests();
                Console.WriteLine("Download engine tests passed.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static void RunTests()
        {
            const string canonical = "https://www.bilibili.com/video/" + SampleId + "/";
            Assert(VideoLink.Parse(SampleId).AbsoluteUri == canonical, "BV normalization");
            Assert(VideoLink.Parse("分享 http://m.bilibili.com/video/" + SampleId + "/?share=x&p=02。").AbsoluteUri
                == canonical + "?p=2", "Share link normalization and part number");
            Assert(VideoLink.Parse("https://b23.tv/AbCd123").IdnHost == "b23.tv", "Short link");
            Throws<ArgumentException>(() => VideoLink.Parse("https://www.bilibili.com.example.org/video/" + SampleId));
            Throws<ArgumentException>(() => VideoLink.Parse("https://www.bilibili.com@unrelated.example/video/" + SampleId));
            Assert(DownloadEngine.Quote(@"C:\a b\") == "\"C:\\a b\\\\\"", "Windows trailing separator");
            Assert(DownloadEngine.Percent("PROGRESS: 34.8% ") == 34, "Progress parsing");
            Assert(DownloadEngine.Percent("PROGRESS: NA") == null, "Unknown progress");
            Assert(DownloadEngine.IsMerging("MERGE:finished"), "Merge progress");

            string temp = Path.Combine(Path.GetTempPath(), "Bili 测试 " + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                var output = new List<string>();
                var result = DownloadEngine.RunAsync(exe, @"C:\Program Files\ffmpeg\ffmpeg.exe",
                    new Uri(canonical + "?p=2"), temp, DownloadMode.Video, new Recorder(output.Add)).GetAwaiter().GetResult();
                Assert(result == Path.Combine(temp, "样片 & cover.mp4"), "Saved MP4 and Unicode output paths");
                Assert(output.Any(line => DownloadEngine.Percent(line) == 34), "Async process progress");
                result = DownloadEngine.RunAsync(exe, null, new Uri(canonical + "?p=2"), temp, DownloadMode.Audio, null).GetAwaiter().GetResult();
                Assert(result == Path.Combine(temp, "样片 & cover.m4a"), "Saved M4A without FFmpeg");
                Throws<InvalidOperationException>(() => DownloadEngine.RunAsync(exe, null, new Uri(canonical + "?p=3"),
                    temp, DownloadMode.Video, null).GetAwaiter().GetResult());
            }
            finally
            {
                File.Delete(Path.Combine(temp, "样片 & cover.mp4"));
                File.Delete(Path.Combine(temp, "样片 & cover.m4a"));
                Directory.Delete(temp);
            }
        }

        private static int FakeDownloader(string[] args)
        {
            int folderIndex = Array.IndexOf(args, "-P");
            int formatIndex = Array.IndexOf(args, "-f");
            int ffmpegIndex = Array.IndexOf(args, "--ffmpeg-location");
            if (folderIndex < 0 || formatIndex < 0 || args[args.Length - 2] != "--") return 10;
            if (args.Last().EndsWith("?p=3", StringComparison.Ordinal))
            {
                Console.Error.WriteLine("ERROR: fixture error");
                return 1;
            }
            if (!args.Last().EndsWith("?p=2", StringComparison.Ordinal)) return 11;
            bool audio = args[formatIndex + 1] == "ba[ext=m4a]";
            if (!audio && (ffmpegIndex < 0 || args[ffmpegIndex + 1] != @"C:\Program Files\ffmpeg\ffmpeg.exe")) return 12;
            if (audio && ffmpegIndex >= 0) return 13;
            string path = Path.Combine(args[folderIndex + 1], "样片 & cover." + (audio ? "m4a" : "mp4"));
            Console.WriteLine("PROGRESS: 34.8%");
            File.WriteAllText(path, "fixture");
            Console.WriteLine("FILE:" + path);
            return 0;
        }

        private static void Assert(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException("Test failed: " + description);
        }

        private static void Throws<T>(Action run) where T : Exception
        {
            try { run(); }
            catch (T) { return; }
            throw new InvalidOperationException("Expected " + typeof(T).Name);
        }

        private sealed class Recorder : IProgress<string>
        {
            private readonly Action<string> report;
            internal Recorder(Action<string> report) { this.report = report; }
            public void Report(string line) { lock (report) report(line); }
        }
    }
}
