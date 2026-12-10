using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AntigravityQuotaCapsule
{
    public enum HostClient
    {
        None,
        Antigravity,
        Codex
    }

    [DataContract]
    public class QuotaPool
    {
        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "subtitle")]
        public string Subtitle { get; set; }

        [DataMember(Name = "remainingPercent")]
        public int RemainingPercent { get; set; }

        [DataMember(Name = "secondaryNote")]
        public string SecondaryNote { get; set; }

        [DataMember(Name = "status")]
        public string Status { get; set; }
    }

    [DataContract]
    public class QuotaSnapshot
    {
        [DataMember(Name = "ok")]
        public bool Ok { get; set; }

        [DataMember(Name = "fetchedAt")]
        public string FetchedAt { get; set; }

        [DataMember(Name = "pools")]
        public List<QuotaPool> Pools { get; set; }

        [DataMember(Name = "error")]
        public string Error { get; set; }
    }

    // agy usage --json 响应结构
    [DataContract]
    public class AgyUsageBucket
    {
        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "window")]
        public string Window { get; set; }

        [DataMember(Name = "remaining_fraction")]
        public double RemainingFraction { get; set; }

        [DataMember(Name = "reset_time")]
        public string ResetTime { get; set; }
    }

    [DataContract]
    public class AgyUsageGroup
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "description")]
        public string Description { get; set; }

        [DataMember(Name = "buckets")]
        public List<AgyUsageBucket> Buckets { get; set; }
    }

    [DataContract]
    public class AgyUsageData
    {
        [DataMember(Name = "groups")]
        public List<AgyUsageGroup> Groups { get; set; }
    }

    [DataContract]
    public class AgyUsageCommand
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "data")]
        public AgyUsageData Data { get; set; }
    }

    [DataContract]
    public class AgyUsageResponse
    {
        [DataMember(Name = "status")]
        public string Status { get; set; }

        [DataMember(Name = "command")]
        public AgyUsageCommand Command { get; set; }
    }

    // Codex app-server JSON-RPC account/rateLimits/read 响应结构
    [DataContract]
    public class CodexLiveWindow
    {
        [DataMember(Name = "usedPercent")]
        public double UsedPercent { get; set; }

        [DataMember(Name = "windowDurationMins")]
        public int WindowDurationMins { get; set; }

        [DataMember(Name = "resetsAt")]
        public long ResetsAt { get; set; }
    }

    [DataContract]
    public class CodexLiveLimitEntry
    {
        [DataMember(Name = "limitId")]
        public string LimitId { get; set; }

        [DataMember(Name = "limitName")]
        public string LimitName { get; set; }

        [DataMember(Name = "primary")]
        public CodexLiveWindow Primary { get; set; }

        [DataMember(Name = "secondary")]
        public CodexLiveWindow Secondary { get; set; }
    }

    [DataContract]
    public class CodexLiveResult
    {
        [DataMember(Name = "rateLimits")]
        public CodexLiveLimitEntry RateLimits { get; set; }

        [DataMember(Name = "rateLimitsByLimitId")]
        public Dictionary<string, CodexLiveLimitEntry> RateLimitsByLimitId { get; set; }
    }

    [DataContract]
    public class CodexLiveRpcResponse
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "result")]
        public CodexLiveResult Result { get; set; }
    }

    [DataContract]
    public class GithubReleaseAsset
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "browser_download_url")]
        public string BrowserDownloadUrl { get; set; }

        [DataMember(Name = "size")]
        public long Size { get; set; }
    }

    [DataContract]
    public class GithubReleaseInfo
    {
        [DataMember(Name = "tag_name")]
        public string TagName { get; set; }

        [DataMember(Name = "html_url")]
        public string HtmlUrl { get; set; }

        [DataMember(Name = "body")]
        public string Body { get; set; }

        [DataMember(Name = "assets")]
        public List<GithubReleaseAsset> Assets { get; set; }
    }

    public sealed class UpdateCheckResult
    {
        public bool Ok { get; set; }
        public bool HasUpdate { get; set; }
        public string LatestVersion { get; set; }
        public string DownloadUrl { get; set; }
        public string ReleasePageUrl { get; set; }
        public string ReleaseNotes { get; set; }
        public string Error { get; set; }
    }

    // 通过 GitHub Releases API 远程检查更新并执行安全原子自更新
    public static class UpdateChecker
    {
        public const string CurrentVersion = "2.6.0";
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/imgold2023-dot/quota-capsule/releases/latest";

        private static readonly DataContractJsonSerializer ReleaseSerializer =
            new DataContractJsonSerializer(typeof(GithubReleaseInfo));

        public static UpdateCheckResult CheckLatestRelease()
        {
            var res = new UpdateCheckResult { Ok = false };
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                var req = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
                req.Method = "GET";
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;
                req.UserAgent = "QuotaCapsule/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var stream = resp.GetResponseStream())
                {
                    if (stream == null)
                    {
                        res.Error = "远程返回空响应";
                        return res;
                    }
                    var info = (GithubReleaseInfo)ReleaseSerializer.ReadObject(stream);
                    if (info == null || string.IsNullOrWhiteSpace(info.TagName))
                    {
                        res.Error = "未解析到版本信息";
                        return res;
                    }

                    string latestVer = NormalizeVersionString(info.TagName);
                    string downloadUrl = null;
                    if (info.Assets != null)
                    {
                        foreach (var a in info.Assets)
                        {
                            if (a != null && string.Equals(a.Name, "QuotaCapsule.exe", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadUrl = a.BrowserDownloadUrl;
                                break;
                            }
                        }
                    }

                    res.Ok = true;
                    res.LatestVersion = latestVer;
                    res.DownloadUrl = downloadUrl;
                    res.ReleasePageUrl = info.HtmlUrl;
                    res.ReleaseNotes = info.Body;
                    res.HasUpdate = IsNewerVersion(latestVer, CurrentVersion);
                    return res;
                }
            }
            catch (Exception ex)
            {
                res.Error = ex.Message;
                return res;
            }
        }

        public static string NormalizeVersionString(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return "0.0.0";
            string s = tag.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            return s;
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            Version vCand, vCurr;
            if (Version.TryParse(NormalizeVersionString(candidate), out vCand) &&
                Version.TryParse(NormalizeVersionString(current), out vCurr))
            {
                return vCand > vCurr;
            }
            return false;
        }

        private static void ClearReadOnlyIfExists(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                }
            }
            catch
            {
            }
        }

        public static void CleanupOldBinary()
        {
            try
            {
                string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                string oldExe = selfExe + ".old";
                if (File.Exists(oldExe))
                {
                    ClearReadOnlyIfExists(oldExe);
                    File.Delete(oldExe);
                }
                string newExe = selfExe + ".new";
                if (File.Exists(newExe))
                {
                    ClearReadOnlyIfExists(newExe);
                    File.Delete(newExe);
                }
            }
            catch
            {
            }
        }

        public static string DownloadAndApplyUpdate(UpdateCheckResult update)
        {
            if (update == null || string.IsNullOrEmpty(update.DownloadUrl))
            {
                return "当前版本发布页未包含可执行文件附件，请手动前往 GitHub 下载。";
            }

            string selfExe = Process.GetCurrentProcess().MainModule.FileName;
            string selfDir = System.IO.Path.GetDirectoryName(selfExe);
            string tempDir = System.IO.Path.GetTempPath();
            string stagedNewExe = System.IO.Path.Combine(selfDir, "QuotaCapsule.exe.new");
            string backupOldExe = selfExe + ".old";

            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                var req = (HttpWebRequest)WebRequest.Create(update.DownloadUrl);
                req.Method = "GET";
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;
                req.UserAgent = "QuotaCapsule/" + CurrentVersion;
                req.AllowAutoRedirect = true;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var rs = resp.GetResponseStream())
                using (var fs = new FileStream(stagedNewExe, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (rs == null) return "下载流为空";
                    rs.CopyTo(fs);
                }

                // 校验下载文件完整性（非空且包含有效 Windows PE 头 "MZ"）
                var fi = new FileInfo(stagedNewExe);
                if (!fi.Exists || fi.Length < 16384)
                {
                    try { File.Delete(stagedNewExe); } catch { }
                    return "下载的文件大小异常，已取消更新。";
                }
                using (var fs = new FileStream(stagedNewExe, FileMode.Open, FileAccess.Read))
                {
                    int b0 = fs.ReadByte();
                    int b1 = fs.ReadByte();
                    if (b0 != 'M' || b1 != 'Z')
                    {
                        fs.Close();
                        try { File.Delete(stagedNewExe); } catch { }
                        return "下载的文件不是有效的 Windows 程序，已取消更新。";
                    }
                }

                // 剥离微信等渠道下载文件自带的 ReadOnly 只读属性，防止换名/删除被拒
                ClearReadOnlyIfExists(selfExe);
                ClearReadOnlyIfExists(stagedNewExe);

                // 核心：Windows 允许在进程运行中直接同盘重命名当前 exe，彻底规避文件锁与宿主重连竞态！
                if (File.Exists(backupOldExe))
                {
                    try
                    {
                        ClearReadOnlyIfExists(backupOldExe);
                        File.Delete(backupOldExe);
                    }
                    catch
                    {
                        // 如果旧 .old 仍被残留进程占用，改用时间戳后缀避开冲突
                        backupOldExe = selfExe + ".old." + DateTime.UtcNow.Ticks;
                    }
                }

                File.Move(selfExe, backupOldExe);
                try
                {
                    File.Move(stagedNewExe, selfExe);
                    ClearReadOnlyIfExists(selfExe);
                }
                catch
                {
                    // 若第二步失败，立即回滚原文件
                    try { if (!File.Exists(selfExe) && File.Exists(backupOldExe)) File.Move(backupOldExe, selfExe); } catch { }
                    throw;
                }

                // 此时磁盘上的 selfExe 已经 100% 是新版本！
                // 按当前实际进程名（兼容 QuotaCapsule(1).exe 等任意重命名）优雅重启并清理 .old
                string selfFileName = System.IO.Path.GetFileName(selfExe);
                string restartBat = System.IO.Path.Combine(tempDir, "quota_capsule_restart_" + Process.GetCurrentProcess().Id + ".cmd");
                string batContent =
                    "@echo off\r\n" +
                    "ping -n 2 127.0.0.1 >nul\r\n" +
                    "taskkill /F /IM \"" + selfFileName + "\" >nul 2>&1\r\n" +
                    "ping -n 2 127.0.0.1 >nul\r\n" +
                    "start \"\" \"" + selfExe + "\"\r\n" +
                    "ping -n 3 127.0.0.1 >nul\r\n" +
                    "attrib -R -H -S \"" + backupOldExe + "\" >nul 2>&1\r\n" +
                    "del /F /Q \"" + backupOldExe + "\" >nul 2>&1\r\n" +
                    "del /F /Q \"%~f0\" >nul 2>&1\r\n";

                File.WriteAllText(restartBat, batContent, new UTF8Encoding(false));

                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"" + restartBat + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
                return null;
            }
            catch (Exception ex)
            {
                try { if (File.Exists(stagedNewExe)) File.Delete(stagedNewExe); } catch { }
                return "下载更新失败：" + ex.Message;
            }
        }
    }

    [DataContract]
    public class CapsulePrefs
    {
        [DataMember(Name = "offsetFromRight")]
        public double OffsetFromRight { get; set; }

        [DataMember(Name = "offsetFromTop")]
        public double OffsetFromTop { get; set; }

        [DataMember(Name = "codexOffsetFromRight")]
        public double CodexOffsetFromRight { get; set; }

        [DataMember(Name = "codexOffsetFromTop")]
        public double CodexOffsetFromTop { get; set; }

        [DataMember(Name = "hasCodexOffset")]
        public bool HasCodexOffset { get; set; }

        [DataMember(Name = "alwaysShow")]
        public bool AlwaysShow { get; set; }

        [DataMember(Name = "visualStyle")]
        public string VisualStyle { get; set; }

        public static CapsulePrefs CreateDefault()
        {
            return new CapsulePrefs
            {
                OffsetFromRight = 160,
                OffsetFromTop = 6,
                CodexOffsetFromRight = 160,
                CodexOffsetFromTop = 6,
                HasCodexOffset = true,
                AlwaysShow = false,
                VisualStyle = "ghost"
            };
        }
    }

    internal static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_MBUTTONDOWN = 0x0207;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        // 采样目标窗口顶栏背景真实亮度（避开胶囊自身区域），准确判断宿主是深色还是浅色界面
        public static bool? SampleWindowHeaderIsDark(RECT windowRectPx)
        {
            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return null;
            try
            {
                int width = windowRectPx.Right - windowRectPx.Left;
                if (width < 200) return null;

                // 在目标窗口顶栏靠近左中右的 3 个参考点取样，取亮度中位数避免采到单个图标
                int y = windowRectPx.Top + 12;
                int[] xs = new int[]
                {
                    windowRectPx.Left + 80,
                    windowRectPx.Left + Math.Min(220, width / 3),
                    windowRectPx.Right - 140
                };

                var luminances = new List<double>();
                foreach (int x in xs)
                {
                    uint pixel = GetPixel(hdc, x, y);
                    if (pixel == 0xFFFFFFFF) continue;
                    int r = (int)(pixel & 0x000000FF);
                    int g = (int)((pixel & 0x0000FF00) >> 8);
                    int b = (int)((pixel & 0x00FF0000) >> 16);
                    double lum = 0.299 * r + 0.587 * g + 0.114 * b;
                    luminances.Add(lum);
                }

                if (luminances.Count == 0) return null;
                luminances.Sort();
                double median = luminances[luminances.Count / 2];
                return median < 138.0;
            }
            catch
            {
                return null;
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        public static string GetProcessImagePath(uint pid)
        {
            IntPtr handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (handle == IntPtr.Zero) return "";
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                if (QueryFullProcessImageName(handle, 0, sb, ref size))
                {
                    return sb.ToString();
                }
            }
            catch
            {
            }
            finally
            {
                CloseHandle(handle);
            }
            return "";
        }
    }

    // 通过官方 Antigravity CLI（agy usage --json）实时查询 Antigravity 额度
    public sealed class AntigravityLiveClient
    {
        private static readonly DataContractJsonSerializer AgySerializer =
            new DataContractJsonSerializer(typeof(AgyUsageResponse));

        public QuotaSnapshot QueryLiveSnapshot()
        {
            var empty = new QuotaSnapshot
            {
                Ok = false,
                FetchedAt = DateTime.UtcNow.ToString("o"),
                Pools = new List<QuotaPool>()
            };

            string agyPath = FindAgyExecutable();
            if (string.IsNullOrEmpty(agyPath))
            {
                empty.Error = "未找到官方 agy CLI";
                return empty;
            }

            Process proc = null;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = agyPath,
                    Arguments = "usage --json",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                proc = Process.Start(psi);
                if (proc == null)
                {
                    empty.Error = "无法启动 agy";
                    return empty;
                }

                var outTask = proc.StandardOutput.ReadToEndAsync();
                var errTask = proc.StandardError.ReadToEndAsync();

                if (!proc.WaitForExit(20000))
                {
                    try { proc.Kill(); } catch { }
                    empty.Error = "agy 同步超时";
                    return empty;
                }

                outTask.Wait(2000);
                errTask.Wait(1000);
                string stdout = outTask.IsCompleted ? outTask.Result : "";
                string stderr = errTask.IsCompleted ? errTask.Result : "";

                if (proc.ExitCode != 0 || string.IsNullOrWhiteSpace(stdout))
                {
                    string combined = (stdout + "\n" + stderr).Trim();
                    empty.Error = ClassifyAgyError(combined, proc.ExitCode);
                    return empty;
                }

                QuotaSnapshot parsed = ParseAgyUsageJson(stdout);
                if (!parsed.Ok && !string.IsNullOrWhiteSpace(stderr))
                {
                    string classified = ClassifyAgyError(stdout + "\n" + stderr, proc.ExitCode);
                    if (classified == "AGY_AUTH_REQUIRED" || classified == "AGY_API_KEY_UNSUPPORTED")
                    {
                        parsed.Error = classified;
                    }
                }
                return parsed;
            }
            catch (Exception ex)
            {
                empty.Error = ex.Message;
                return empty;
            }
            finally
            {
                if (proc != null)
                {
                    try { proc.Dispose(); } catch { }
                }
            }
        }

        public static string ClassifyAgyError(string output, int exitCode)
        {
            if (!string.IsNullOrWhiteSpace(output))
            {
                string lower = output.ToLowerInvariant();
                if (lower.Contains("api key") && (lower.Contains("not available") || lower.Contains("unsupported") || lower.Contains("aistudio")))
                {
                    return "AGY_API_KEY_UNSUPPORTED";
                }
                if (lower.Contains("unauthenticated") ||
                    lower.Contains("not logged in") ||
                    lower.Contains("sign in") ||
                    lower.Contains("please login") ||
                    lower.Contains("authentication required") ||
                    lower.Contains("no credentials") ||
                    lower.Contains("unauthorized") ||
                    lower.Contains("401"))
                {
                    return "AGY_AUTH_REQUIRED";
                }
            }
            return "agy 返回错误 (" + exitCode + ")";
        }

        public static QuotaSnapshot ParseAgyUsageJson(string rawOutput)
        {
            var snap = new QuotaSnapshot
            {
                Ok = false,
                FetchedAt = DateTime.UtcNow.ToString("o"),
                Pools = new List<QuotaPool>()
            };

            int jsonStart = rawOutput.IndexOf('{');
            int jsonEnd = rawOutput.LastIndexOf('}');
            if (jsonStart < 0 || jsonEnd <= jsonStart)
            {
                snap.Error = "未解析到 JSON 输出";
                return snap;
            }

            string json = rawOutput.Substring(jsonStart, jsonEnd - jsonStart + 1);
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var parsed = (AgyUsageResponse)AgySerializer.ReadObject(ms);
                if (parsed == null || parsed.Command == null || parsed.Command.Data == null || parsed.Command.Data.Groups == null)
                {
                    snap.Error = "agy 返回结构为空";
                    return snap;
                }

                foreach (AgyUsageGroup group in parsed.Command.Data.Groups)
                {
                    if (group == null || group.Buckets == null || group.Buckets.Count == 0) continue;

                    AgyUsageBucket fiveHour = null;
                    AgyUsageBucket weekly = null;
                    foreach (AgyUsageBucket b in group.Buckets)
                    {
                        if (b == null) continue;
                        if (string.Equals(b.Window, "5h", StringComparison.OrdinalIgnoreCase))
                        {
                            fiveHour = b;
                        }
                        else if (string.Equals(b.Window, "weekly", StringComparison.OrdinalIgnoreCase))
                        {
                            weekly = b;
                        }
                    }

                    AgyUsageBucket primary = fiveHour ?? weekly ?? group.Buckets[0];
                    int primaryPct = ClampPercent(primary.RemainingFraction);

                    string secondaryNote = null;
                    if (fiveHour != null && weekly != null)
                    {
                        int weeklyPct = ClampPercent(weekly.RemainingFraction);
                        if (weeklyPct < 100)
                        {
                            secondaryNote = "/" + weeklyPct + "%";
                        }
                    }

                    int effectiveMin = primaryPct;
                    if (weekly != null)
                    {
                        int wp = ClampPercent(weekly.RemainingFraction);
                        if (wp < effectiveMin) effectiveMin = wp;
                    }

                    string status = effectiveMin >= 50 ? "healthy" : (effectiveMin >= 20 ? "warning" : "critical");
                    string shortName = ShortenGroupName(group.Name);

                    snap.Pools.Add(new QuotaPool
                    {
                        Id = primary.Id ?? shortName.ToLowerInvariant(),
                        Name = shortName,
                        Subtitle = group.Description,
                        RemainingPercent = primaryPct,
                        SecondaryNote = secondaryNote,
                        Status = status
                    });
                }

                if (snap.Pools.Count > 0)
                {
                    snap.Ok = true;
                }
            }

            return snap;
        }

        private static int ClampPercent(double fraction)
        {
            int pct = (int)Math.Round(fraction * 100.0);
            if (pct < 0) return 0;
            if (pct > 100) return 100;
            return pct;
        }

        private static string ShortenGroupName(string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName)) return "Model";
            if (groupName.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0) return "Gemini";
            if (groupName.IndexOf("Claude", StringComparison.OrdinalIgnoreCase) >= 0) return "Claude";
            return groupName.Replace("Models", "").Replace("models", "").Trim();
        }

        public static string FindAgyExecutable()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localAppData))
            {
                string defaultPath = System.IO.Path.Combine(localAppData, "agy", "bin", "agy.exe");
                if (File.Exists(defaultPath)) return defaultPath;
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathEnv.Split(';'))
            {
                string trimmed = dir.Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;
                try
                {
                    string candidate = System.IO.Path.Combine(trimmed, "agy.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch
                {
                }
            }
            return "";
        }
    }

    // 通过官方 codex app-server --stdio 协议实时查询 Codex 额度（account/rateLimits/read）
    public sealed class CodexLiveClient : IDisposable
    {
        private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DataContractJsonSerializer RpcSerializer = new DataContractJsonSerializer(
            typeof(CodexLiveRpcResponse),
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }
        );

        private readonly object _lock = new object();
        private Process _proc;
        private int _nextId = 1;
        private bool _disposed = false;

        public QuotaSnapshot QueryLiveSnapshot()
        {
            lock (_lock)
            {
                if (_disposed)
                {
                    return new QuotaSnapshot { Ok = false, FetchedAt = DateTime.UtcNow.ToString("o"), Pools = new List<QuotaPool>(), Error = "已关闭" };
                }

                try
                {
                    if (!EnsureConnected())
                    {
                        return new QuotaSnapshot { Ok = false, FetchedAt = DateTime.UtcNow.ToString("o"), Pools = new List<QuotaPool>(), Error = "未找到 Codex CLI" };
                    }

                    int reqId = ++_nextId;
                    string req = "{\"jsonrpc\":\"2.0\",\"id\":" + reqId + ",\"method\":\"account/rateLimits/read\",\"params\":{}}";
                    _proc.StandardInput.WriteLine(req);
                    _proc.StandardInput.Flush();

                    string respLine = ReadResponseForId(reqId, timeoutMs: 20000);
                    if (string.IsNullOrEmpty(respLine))
                    {
                        ResetProcess();
                        return new QuotaSnapshot { Ok = false, FetchedAt = DateTime.UtcNow.ToString("o"), Pools = new List<QuotaPool>(), Error = "Codex 额度同步超时" };
                    }

                    return ParseRpcResponse(respLine);
                }
                catch (Exception ex)
                {
                    ResetProcess();
                    return new QuotaSnapshot
                    {
                        Ok = false,
                        FetchedAt = DateTime.UtcNow.ToString("o"),
                        Pools = new List<QuotaPool>(),
                        Error = ex.Message
                    };
                }
            }
        }

        public static QuotaSnapshot ParseRpcResponse(string jsonLine)
        {
            var snap = new QuotaSnapshot
            {
                Ok = false,
                FetchedAt = DateTime.UtcNow.ToString("o"),
                Pools = new List<QuotaPool>()
            };

            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(jsonLine)))
            {
                var rpc = (CodexLiveRpcResponse)RpcSerializer.ReadObject(ms);
                if (rpc == null || rpc.Result == null)
                {
                    snap.Error = "Codex 返回空结果";
                    return snap;
                }

                long nowUnix = (long)(DateTime.UtcNow - UnixEpoch).TotalSeconds;
                var entries = new List<CodexLiveLimitEntry>();

                if (rpc.Result.RateLimitsByLimitId != null && rpc.Result.RateLimitsByLimitId.Count > 0)
                {
                    foreach (var kv in rpc.Result.RateLimitsByLimitId)
                    {
                        if (kv.Value != null) entries.Add(kv.Value);
                    }
                    entries.Sort((a, b) =>
                    {
                        bool aMain = string.Equals(a.LimitId, "codex", StringComparison.OrdinalIgnoreCase);
                        bool bMain = string.Equals(b.LimitId, "codex", StringComparison.OrdinalIgnoreCase);
                        if (aMain != bMain) return aMain ? -1 : 1;
                        return string.Compare(a.LimitId, b.LimitId, StringComparison.OrdinalIgnoreCase);
                    });
                }
                else if (rpc.Result.RateLimits != null)
                {
                    entries.Add(rpc.Result.RateLimits);
                }

                foreach (var entry in entries)
                {
                    string prefix = BuildPrefix(entry);
                    if (entry.Primary != null)
                    {
                        snap.Pools.Add(BuildPool((entry.LimitId ?? "codex") + "-primary", prefix, entry.Primary, nowUnix));
                    }
                    if (entry.Secondary != null)
                    {
                        snap.Pools.Add(BuildPool((entry.LimitId ?? "codex") + "-secondary", prefix, entry.Secondary, nowUnix));
                    }
                }

                if (snap.Pools.Count > 0)
                {
                    snap.Ok = true;
                }
            }

            return snap;
        }

        private static string BuildPrefix(CodexLiveLimitEntry entry)
        {
            if (!string.IsNullOrWhiteSpace(entry.LimitName))
            {
                string name = entry.LimitName.Trim();
                if (name.IndexOf("Spark", StringComparison.OrdinalIgnoreCase) >= 0) return "Spark";
                if (name.Length <= 12) return name;
            }
            return "Codex";
        }

        private static QuotaPool BuildPool(string id, string prefix, CodexLiveWindow limit, long nowUnix)
        {
            int remaining;
            if (limit.ResetsAt > 0 && nowUnix >= limit.ResetsAt)
            {
                remaining = 100;
            }
            else
            {
                remaining = (int)Math.Round(100.0 - limit.UsedPercent);
                if (remaining < 0) remaining = 0;
                if (remaining > 100) remaining = 100;
            }

            string winLabel = FormatWindowLabel(limit.WindowDurationMins);
            string status = remaining >= 50 ? "healthy" : (remaining >= 20 ? "warning" : "critical");

            return new QuotaPool
            {
                Id = id,
                Name = prefix,
                SecondaryNote = string.IsNullOrEmpty(winLabel) ? null : winLabel,
                RemainingPercent = remaining,
                Status = status
            };
        }

        private static string FormatWindowLabel(int minutes)
        {
            if (minutes <= 0) return "";
            if (minutes == 300) return "5h";
            if (minutes == 10080) return "7d";
            if (minutes % 1440 == 0) return (minutes / 1440) + "d";
            if (minutes % 60 == 0) return (minutes / 60) + "h";
            return minutes + "m";
        }

        private bool EnsureConnected()
        {
            if (_proc != null && !_proc.HasExited)
            {
                return true;
            }

            ResetProcess();
            string exePath = FindCodexExecutable();
            if (string.IsNullOrEmpty(exePath))
            {
                return false;
            }

            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "app-server --stdio",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            _proc = Process.Start(psi);
            if (_proc == null) return false;

            _proc.BeginErrorReadLine();

            int initId = ++_nextId;
            string initReq = "{\"jsonrpc\":\"2.0\",\"id\":" + initId + ",\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"quota-capsule\",\"version\":\"2.0.0\"}}}";
            _proc.StandardInput.WriteLine(initReq);
            _proc.StandardInput.Flush();

            string initResp = ReadResponseForId(initId, timeoutMs: 12000);
            if (string.IsNullOrEmpty(initResp))
            {
                ResetProcess();
                return false;
            }

            _proc.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"method\":\"initialized\"}");
            _proc.StandardInput.Flush();
            return true;
        }

        private string ReadResponseForId(int expectedId, int timeoutMs)
        {
            string idToken = "\"id\":" + expectedId;
            string idTokenSpaced = "\"id\": " + expectedId;
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);

            while (DateTime.UtcNow < deadline && _proc != null && !_proc.HasExited)
            {
                int remaining = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                if (remaining <= 0) break;

                var readTask = _proc.StandardOutput.ReadLineAsync();
                if (!readTask.Wait(remaining))
                {
                    break;
                }

                string line = readTask.Result;
                if (line == null) break;
                if (line.IndexOf(idToken, StringComparison.Ordinal) >= 0 ||
                    line.IndexOf(idTokenSpaced, StringComparison.Ordinal) >= 0)
                {
                    return line;
                }
            }
            return null;
        }

        public static string FindCodexExecutable()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("codex");
                if (procs != null)
                {
                    foreach (Process p in procs)
                    {
                        string img = NativeMethods.GetProcessImagePath((uint)p.Id);
                        p.Dispose();
                        if (!string.IsNullOrEmpty(img) && File.Exists(img))
                        {
                            return img;
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                Process[] procs = Process.GetProcessesByName("ChatGPT");
                if (procs != null)
                {
                    foreach (Process p in procs)
                    {
                        string img = NativeMethods.GetProcessImagePath((uint)p.Id);
                        p.Dispose();
                        if (!string.IsNullOrEmpty(img) && img.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string appDir = System.IO.Path.GetDirectoryName(img);
                            if (!string.IsNullOrEmpty(appDir))
                            {
                                string candidate = System.IO.Path.Combine(appDir, "resources", "codex.exe");
                                if (File.Exists(candidate)) return candidate;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return "";
        }

        public void ResetProcess()
        {
            try
            {
                if (_proc != null)
                {
                    if (!_proc.HasExited) _proc.Kill();
                    _proc.Dispose();
                }
            }
            catch
            {
            }
            finally
            {
                _proc = null;
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _disposed = true;
                ResetProcess();
            }
        }
    }

    public enum DockEdge
    {
        None,
        Top,
        Left,
        Right,
        Bottom
    }

    // 独立透明无焦点液态动效层：仅在拖拽接近边缘及吸附融合涟漪期间显示，鼠标完全穿透
    public sealed class LiquidDockOverlay : Window
    {
        private readonly Canvas _canvas;
        private readonly System.Windows.Shapes.Path _bridgePath;
        private readonly System.Windows.Shapes.Path _bridgeHighlight;
        private readonly Ellipse _edgeGlow;
        private readonly Ellipse _rippleOuter;
        private readonly Ellipse _rippleInner;
        private bool _isPlayingRipple = false;
        private int _rippleGeneration = 0;

        public LiquidDockOverlay()
        {
            Title = "Quota Capsule Liquid Overlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            IsHitTestVisible = false;
            Focusable = false;

            _canvas = new Canvas
            {
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                ClipToBounds = true
            };

            _edgeGlow = new Ellipse
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Effect = new BlurEffect { Radius = 12 }
            };

            _bridgePath = new System.Windows.Shapes.Path
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Effect = new BlurEffect { Radius = 2.8 }
            };

            _bridgeHighlight = new System.Windows.Shapes.Path
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                StrokeThickness = 1.1,
                Effect = new BlurEffect { Radius = 1.2 }
            };

            _rippleOuter = new Ellipse
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Fill = Brushes.Transparent,
                StrokeThickness = 2.2,
                Effect = new BlurEffect { Radius = 4.5 }
            };

            _rippleInner = new Ellipse
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Fill = Brushes.Transparent,
                StrokeThickness = 1.3,
                Effect = new BlurEffect { Radius = 1.4 }
            };

            _canvas.Children.Add(_edgeGlow);
            _canvas.Children.Add(_bridgePath);
            _canvas.Children.Add(_bridgeHighlight);
            _canvas.Children.Add(_rippleOuter);
            _canvas.Children.Add(_rippleInner);
            Content = _canvas;

            SourceInitialized += OnOverlaySourceInitialized;
        }

        private void OnOverlaySourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(
                hwnd,
                NativeMethods.GWL_EXSTYLE,
                exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TRANSPARENT
            );
        }

        private void EnsureBounds(Rect hostBoundsDip)
        {
            if (Math.Abs(Left - hostBoundsDip.Left) > 0.5) Left = hostBoundsDip.Left;
            if (Math.Abs(Top - hostBoundsDip.Top) > 0.5) Top = hostBoundsDip.Top;
            if (Math.Abs(Width - hostBoundsDip.Width) > 0.5) Width = Math.Max(10, hostBoundsDip.Width);
            if (Math.Abs(Height - hostBoundsDip.Height) > 0.5) Height = Math.Max(10, hostBoundsDip.Height);

            if (Visibility != Visibility.Visible)
            {
                Visibility = Visibility.Visible;
            }
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                NativeMethods.SetWindowPos(
                    hwnd,
                    NativeMethods.HWND_TOPMOST,
                    0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                );
            }
        }

        // 实时绘制水滴表面张力液桥（双侧内凹三次贝塞尔弯月面）
        public void UpdateMeniscus(Rect hostBoundsDip, Rect capsuleVisualRectDip, DockEdge edge, double strength, Color accent, bool isDark)
        {
            if (edge == DockEdge.None || strength <= 0.01)
            {
                HideBridgeOnly();
                return;
            }

            EnsureBounds(hostBoundsDip);
            double clamped = Math.Max(0.0, Math.Min(1.0, strength));

            // 转换为覆盖层局部坐标
            double capL = capsuleVisualRectDip.Left - hostBoundsDip.Left;
            double capT = capsuleVisualRectDip.Top - hostBoundsDip.Top;
            double capR = capsuleVisualRectDip.Right - hostBoundsDip.Left;
            double capB = capsuleVisualRectDip.Bottom - hostBoundsDip.Top;
            double capCx = (capL + capR) * 0.5;
            double capCy = (capT + capB) * 0.5;
            double capW = Math.Max(20, capR - capL);
            double capH = Math.Max(16, capB - capT);

            Color glassCore = isDark ? Color.FromRgb(236, 248, 255) : Color.FromRgb(255, 255, 255);
            Color tint = Color.FromRgb(
                (byte)(accent.R * 0.65 + glassCore.R * 0.35),
                (byte)(accent.G * 0.65 + glassCore.G * 0.35),
                (byte)(accent.B * 0.65 + glassCore.B * 0.35)
            );

            byte alphaEdge = (byte)(Math.Min(1.0, 0.20 + 0.42 * clamped) * 255);
            byte alphaCap = (byte)(Math.Min(1.0, 0.14 + 0.34 * clamped) * 255);
            byte alphaHi = (byte)(Math.Min(1.0, 0.25 + 0.55 * clamped) * 255);

            Geometry outerGeom = null;
            Geometry innerGeom = null;
            LinearGradientBrush fillBrush = null;

            // 颈部随距离拉长变细、靠近时圆润饱满（真实表面张力弯月面比例）
            double pinch = 0.22 + 0.64 * Math.Pow(clamped, 1.25);

            if (edge == DockEdge.Top)
            {
                double edgeY = 0.0;
                double nearY = Math.Max(edgeY + 1.5, capT + 1.0);
                double baseHalf = Math.Min(capW * 0.58, 24.0 + 44.0 * clamped);
                double capHalf = Math.Min(capW * 0.42, 18.0 + 30.0 * clamped);
                double neckHalf = Math.Min(baseHalf, capHalf) * pinch;

                outerGeom = BuildVerticalMeniscus(capCx, edgeY, nearY, baseHalf, capHalf, neckHalf);
                innerGeom = BuildVerticalMeniscus(capCx, edgeY, nearY, baseHalf * 0.62, capHalf * 0.55, neckHalf * 0.46);
                fillBrush = new LinearGradientBrush(
                    Color.FromArgb(alphaEdge, tint.R, tint.G, tint.B),
                    Color.FromArgb(alphaCap, glassCore.R, glassCore.G, glassCore.B),
                    new Point(0.5, 0.0),
                    new Point(0.5, 1.0)
                );

                UpdateEdgeGlow(capCx, 0.0, baseHalf * 2.5, 14.0 + 10.0 * clamped, accent, clamped, isDark);
            }
            else if (edge == DockEdge.Bottom)
            {
                double edgeY = hostBoundsDip.Height;
                double nearY = Math.Min(edgeY - 1.5, capB - 1.0);
                double baseHalf = Math.Min(capW * 0.58, 24.0 + 44.0 * clamped);
                double capHalf = Math.Min(capW * 0.42, 18.0 + 30.0 * clamped);
                double neckHalf = Math.Min(baseHalf, capHalf) * pinch;

                outerGeom = BuildVerticalMeniscus(capCx, edgeY, nearY, baseHalf, capHalf, neckHalf);
                innerGeom = BuildVerticalMeniscus(capCx, edgeY, nearY, baseHalf * 0.62, capHalf * 0.55, neckHalf * 0.46);
                fillBrush = new LinearGradientBrush(
                    Color.FromArgb(alphaCap, glassCore.R, glassCore.G, glassCore.B),
                    Color.FromArgb(alphaEdge, tint.R, tint.G, tint.B),
                    new Point(0.5, 0.0),
                    new Point(0.5, 1.0)
                );

                UpdateEdgeGlow(capCx, edgeY, baseHalf * 2.5, 14.0 + 10.0 * clamped, accent, clamped, isDark);
            }
            else if (edge == DockEdge.Left)
            {
                double edgeX = 0.0;
                double nearX = Math.Max(edgeX + 1.5, capL + 1.0);
                double baseHalf = Math.Min(capH * 1.15, 16.0 + 24.0 * clamped);
                double capHalf = Math.Min(capH * 0.48, 10.0 + 12.0 * clamped);
                double neckHalf = Math.Min(baseHalf, capHalf) * pinch;

                outerGeom = BuildHorizontalMeniscus(capCy, edgeX, nearX, baseHalf, capHalf, neckHalf);
                innerGeom = BuildHorizontalMeniscus(capCy, edgeX, nearX, baseHalf * 0.62, capHalf * 0.55, neckHalf * 0.46);
                fillBrush = new LinearGradientBrush(
                    Color.FromArgb(alphaEdge, tint.R, tint.G, tint.B),
                    Color.FromArgb(alphaCap, glassCore.R, glassCore.G, glassCore.B),
                    new Point(0.0, 0.5),
                    new Point(1.0, 0.5)
                );

                UpdateEdgeGlow(0.0, capCy, 14.0 + 10.0 * clamped, baseHalf * 2.6, accent, clamped, isDark);
            }
            else if (edge == DockEdge.Right)
            {
                double edgeX = hostBoundsDip.Width;
                double nearX = Math.Min(edgeX - 1.5, capR - 1.0);
                double baseHalf = Math.Min(capH * 1.15, 16.0 + 24.0 * clamped);
                double capHalf = Math.Min(capH * 0.48, 10.0 + 12.0 * clamped);
                double neckHalf = Math.Min(baseHalf, capHalf) * pinch;

                outerGeom = BuildHorizontalMeniscus(capCy, edgeX, nearX, baseHalf, capHalf, neckHalf);
                innerGeom = BuildHorizontalMeniscus(capCy, edgeX, nearX, baseHalf * 0.62, capHalf * 0.55, neckHalf * 0.46);
                fillBrush = new LinearGradientBrush(
                    Color.FromArgb(alphaCap, glassCore.R, glassCore.G, glassCore.B),
                    Color.FromArgb(alphaEdge, tint.R, tint.G, tint.B),
                    new Point(0.0, 0.5),
                    new Point(1.0, 0.5)
                );

                UpdateEdgeGlow(edgeX, capCy, 14.0 + 10.0 * clamped, baseHalf * 2.6, accent, clamped, isDark);
            }

            _bridgePath.Data = outerGeom;
            _bridgePath.Fill = fillBrush;
            _bridgePath.Visibility = Visibility.Visible;

            _bridgeHighlight.Data = innerGeom;
            _bridgeHighlight.Fill = new SolidColorBrush(Color.FromArgb((byte)(alphaHi * 0.35), 255, 255, 255));
            _bridgeHighlight.Stroke = new SolidColorBrush(Color.FromArgb(alphaHi, tint.R, tint.G, tint.B));
            _bridgeHighlight.Visibility = Visibility.Visible;
        }

        private void UpdateEdgeGlow(double cx, double cy, double w, double h, Color accent, double strength, bool isDark)
        {
            _edgeGlow.Width = Math.Max(8, w);
            _edgeGlow.Height = Math.Max(8, h);
            Canvas.SetLeft(_edgeGlow, cx - _edgeGlow.Width * 0.5);
            Canvas.SetTop(_edgeGlow, cy - _edgeGlow.Height * 0.5);

            byte glowAlpha = (byte)((isDark ? 0.55 : 0.42) * strength * 255);
            _edgeGlow.Fill = new RadialGradientBrush(
                Color.FromArgb(glowAlpha, accent.R, accent.G, accent.B),
                Color.FromArgb(0, accent.R, accent.G, accent.B)
            );
            _edgeGlow.Visibility = Visibility.Visible;
        }

        private static PathGeometry BuildVerticalMeniscus(double cx, double edgeY, double capY, double baseHalf, double capHalf, double neckHalf)
        {
            double dy = capY - edgeY;
            double c1Y = edgeY + dy * 0.36;
            double c2Y = edgeY + dy * 0.66;

            var fig = new PathFigure { StartPoint = new Point(cx - baseHalf, edgeY), IsClosed = true };
            // 左侧内凹液态颈部
            fig.Segments.Add(new BezierSegment(
                new Point(cx - neckHalf, c1Y),
                new Point(cx - neckHalf, c2Y),
                new Point(cx - capHalf, capY),
                true
            ));
            // 贴合胶囊侧微弧
            fig.Segments.Add(new LineSegment(new Point(cx + capHalf, capY), true));
            // 右侧内凹液态颈部
            fig.Segments.Add(new BezierSegment(
                new Point(cx + neckHalf, c2Y),
                new Point(cx + neckHalf, c1Y),
                new Point(cx + baseHalf, edgeY),
                true
            ));

            var geom = new PathGeometry();
            geom.Figures.Add(fig);
            return geom;
        }

        private static PathGeometry BuildHorizontalMeniscus(double cy, double edgeX, double capX, double baseHalf, double capHalf, double neckHalf)
        {
            double dx = capX - edgeX;
            double c1X = edgeX + dx * 0.36;
            double c2X = edgeX + dx * 0.66;

            var fig = new PathFigure { StartPoint = new Point(edgeX, cy - baseHalf), IsClosed = true };
            fig.Segments.Add(new BezierSegment(
                new Point(c1X, cy - neckHalf),
                new Point(c2X, cy - neckHalf),
                new Point(capX, cy - capHalf),
                true
            ));
            fig.Segments.Add(new LineSegment(new Point(capX, cy + capHalf), true));
            fig.Segments.Add(new BezierSegment(
                new Point(c2X, cy + neckHalf),
                new Point(c1X, cy + neckHalf),
                new Point(edgeX, cy + baseHalf),
                true
            ));

            var geom = new PathGeometry();
            geom.Figures.Add(fig);
            return geom;
        }

        // 触边融合瞬间的双层液态涟漪光波
        public void TriggerContactRipple(Rect hostBoundsDip, Rect capsuleVisualRectDip, DockEdge edge, Color accent, bool isDark)
        {
            if (edge == DockEdge.None)
            {
                HideAll();
                return;
            }

            EnsureBounds(hostBoundsDip);
            HideBridgeOnly();

            _isPlayingRipple = true;
            int gen = ++_rippleGeneration;

            double cx = (capsuleVisualRectDip.Left + capsuleVisualRectDip.Right) * 0.5 - hostBoundsDip.Left;
            double cy = (capsuleVisualRectDip.Top + capsuleVisualRectDip.Bottom) * 0.5 - hostBoundsDip.Top;
            bool horizontalEdge = (edge == DockEdge.Top || edge == DockEdge.Bottom);

            double anchorX = edge == DockEdge.Left ? 0.0 : (edge == DockEdge.Right ? hostBoundsDip.Width : cx);
            double anchorY = edge == DockEdge.Top ? 0.0 : (edge == DockEdge.Bottom ? hostBoundsDip.Height : cy);

            Color hiColor = isDark
                ? Color.FromRgb(235, 250, 255)
                : Color.FromRgb(accent.R, accent.G, accent.B);

            _rippleOuter.Stroke = new SolidColorBrush(Color.FromArgb(220, accent.R, accent.G, accent.B));
            _rippleInner.Stroke = new SolidColorBrush(Color.FromArgb(235, hiColor.R, hiColor.G, hiColor.B));
            _rippleOuter.Visibility = Visibility.Visible;
            _rippleInner.Visibility = Visibility.Visible;

            double startW = horizontalEdge ? 42.0 : 12.0;
            double startH = horizontalEdge ? 12.0 : 42.0;
            double endW = horizontalEdge ? Math.Max(220.0, capsuleVisualRectDip.Width * 1.45) : 44.0;
            double endH = horizontalEdge ? 44.0 : Math.Max(150.0, capsuleVisualRectDip.Height * 4.2);

            AnimateRippleEllipse(_rippleOuter, anchorX, anchorY, startW, startH, endW, endH, 0.92, TimeSpan.FromMilliseconds(480), gen, true);
            AnimateRippleEllipse(_rippleInner, anchorX, anchorY, startW * 0.65, startH * 0.65, endW * 0.78, endH * 0.68, 0.85, TimeSpan.FromMilliseconds(360), gen, false);
        }

        private void AnimateRippleEllipse(Ellipse el, double ax, double ay, double sw, double sh, double ew, double eh, double startOp, TimeSpan dur, int gen, bool hideOnDone)
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            var wAnim = new DoubleAnimation(sw, ew, dur) { EasingFunction = ease };
            var hAnim = new DoubleAnimation(sh, eh, dur) { EasingFunction = ease };
            var lAnim = new DoubleAnimation(ax - sw * 0.5, ax - ew * 0.5, dur) { EasingFunction = ease };
            var tAnim = new DoubleAnimation(ay - sh * 0.5, ay - eh * 0.5, dur) { EasingFunction = ease };
            var opAnim = new DoubleAnimation(startOp, 0.0, dur) { EasingFunction = ease };

            if (hideOnDone)
            {
                opAnim.Completed += (s, e) =>
                {
                    if (gen != _rippleGeneration) return;
                    _isPlayingRipple = false;
                    _rippleOuter.Visibility = Visibility.Collapsed;
                    _rippleInner.Visibility = Visibility.Collapsed;
                    if (_bridgePath.Visibility != Visibility.Visible)
                    {
                        Visibility = Visibility.Hidden;
                    }
                };
            }

            el.BeginAnimation(FrameworkElement.WidthProperty, wAnim);
            el.BeginAnimation(FrameworkElement.HeightProperty, hAnim);
            el.BeginAnimation(Canvas.LeftProperty, lAnim);
            el.BeginAnimation(Canvas.TopProperty, tAnim);
            el.BeginAnimation(UIElement.OpacityProperty, opAnim);
        }

        public void HideBridgeOnly()
        {
            _bridgePath.Visibility = Visibility.Collapsed;
            _bridgeHighlight.Visibility = Visibility.Collapsed;
            _edgeGlow.Visibility = Visibility.Collapsed;
            if (!_isPlayingRipple && Visibility == Visibility.Visible)
            {
                Visibility = Visibility.Hidden;
            }
        }

        public void HideAll()
        {
            _rippleGeneration++;
            _isPlayingRipple = false;
            _bridgePath.Visibility = Visibility.Collapsed;
            _bridgeHighlight.Visibility = Visibility.Collapsed;
            _edgeGlow.Visibility = Visibility.Collapsed;
            _rippleOuter.Visibility = Visibility.Collapsed;
            _rippleInner.Visibility = Visibility.Collapsed;
            if (Visibility == Visibility.Visible)
            {
                Visibility = Visibility.Hidden;
            }
        }
    }

    public class CapsuleWindow : Window
    {
        private static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI");
        private static readonly FontFamily DisplayFont = new FontFamily("Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI");
        private static readonly FontFamily MonoFont = new FontFamily("Cascadia Mono, Consolas, Segoe UI");

        private readonly string _antigravitySnapshotPath;
        private readonly string _prefsPath;
        private CapsulePrefs _prefs;

        private Border _capsuleBorder;
        private ScaleTransform _capsuleScale;
        private TranslateTransform _capsuleTranslate;
        private DropShadowEffect _mechanicalShadow;
        private StackPanel _poolsPanel;
        private MenuItem _installAgyMenuItem;
        private MenuItem _loginAgyMenuItem;
        private MenuItem _updateMenuItem;
        private MenuItem _styleParentMenuItem;
        private MenuItem _styleGhostMenuItem;
        private MenuItem _styleMechMenuItem;
        private ContextMenu _contextMenu;
        private IntPtr _menuDismissHook = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _menuDismissProc;

        private volatile QuotaSnapshot _antigravitySnapshot;
        private volatile QuotaSnapshot _codexSnapshot;
        private volatile bool _isUpdating = false;
        private bool _isStyleAnimating = false;
        private string _lastAttemptedUpdateVersion = "";
        private HostClient _activeClient = HostClient.Antigravity;
        private HostClient _lastRenderedClient = HostClient.None;
        private string _lastRenderedSignature = "";

        private bool _isDarkTheme = true;
        private bool _isHovered = false;
        private bool _isDragging = false;
        private bool _isSnapAnimating = false;
        private DockEdge _activeSnapEdge = DockEdge.None;
        private double _activeSnapStrength = 0.0;
        private LiquidDockOverlay _liquidOverlay;
        private DispatcherTimer _snapAnimTimer;
        private Point _dragStartScreen;
        private double _dragStartLeft;
        private double _dragStartTop;
        private NativeMethods.RECT _lastTargetRect;
        private bool _hasLastTargetRect = false;
        private int _missingHostTicks = 0;

        private readonly AntigravityLiveClient _agLiveClient = new AntigravityLiveClient();
        private readonly CodexLiveClient _codexLiveClient = new CodexLiveClient();
        private readonly AutoResetEvent _agPollSignal = new AutoResetEvent(false);
        private readonly AutoResetEvent _codexPollSignal = new AutoResetEvent(false);
        private volatile bool _stopBackground = false;
        private DateTime _lastAgPollUtc = DateTime.MinValue;
        private DateTime _lastCodexPollUtc = DateTime.MinValue;

        private readonly DispatcherTimer _windowTrackTimer;
        private readonly DispatcherTimer _housekeepingTimer;

        public CapsuleWindow()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string dataDir = System.IO.Path.Combine(userProfile, ".gemini", "antigravity", "plugin_data", "quota-bar");
            _antigravitySnapshotPath = System.IO.Path.Combine(dataDir, "quota_snapshot.json");
            _prefsPath = System.IO.Path.Combine(dataDir, "capsule_prefs.json");
            _prefs = LoadPrefs();

            Title = "Quota Capsule";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            _isDarkTheme = ReadSystemDarkTheme();
            BuildVisualTree();
            BuildContextMenu();

            SourceInitialized += OnSourceInitialized;
            Closed += OnWindowClosed;
            MouseLeftButtonDown += OnCapsuleMouseDown;
            MouseMove += OnCapsuleMouseMove;
            MouseLeftButtonUp += OnCapsuleMouseUp;

            LoadInitialAntigravityCache();
            RenderPools(force: true);
            StartAntigravityLivePollingThread();
            StartCodexLivePollingThread();
            StartBackgroundUpdateCheckThread();

            _windowTrackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _windowTrackTimer.Tick += (s, e) => SyncWindowVisibilityAndPosition();
            _windowTrackTimer.Start();

            _housekeepingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) };
            _housekeepingTimer.Tick += (s, e) =>
            {
                if (!IsAnySupportedHostRunning())
                {
                    _missingHostTicks++;
                    if (_missingHostTicks >= 3)
                    {
                        Application.Current.Shutdown();
                        return;
                    }
                }
                else
                {
                    _missingHostTicks = 0;
                }

                bool dark = _hasLastTargetRect
                    ? (NativeMethods.SampleWindowHeaderIsDark(_lastTargetRect) ?? ReadSystemDarkTheme())
                    : ReadSystemDarkTheme();
                if (dark != _isDarkTheme)
                {
                    _isDarkTheme = dark;
                    ApplyTheme();
                    BuildContextMenu();
                    RenderPools(force: true);
                }
            };
            _housekeepingTimer.Start();
        }

        private void StartAntigravityLivePollingThread()
        {
            var thread = new Thread(() =>
            {
                while (!_stopBackground)
                {
                    if (IsProcessAlive("Antigravity"))
                    {
                        QuotaSnapshot snap = _agLiveClient.QueryLiveSnapshot();
                        bool isAuthOrModeError = snap != null && (
                            string.Equals(snap.Error, "AGY_AUTH_REQUIRED", StringComparison.Ordinal) ||
                            string.Equals(snap.Error, "AGY_API_KEY_UNSUPPORTED", StringComparison.Ordinal)
                        );
                        if (snap != null && (snap.Ok || _antigravitySnapshot == null || isAuthOrModeError))
                        {
                            _antigravitySnapshot = snap;
                            _lastAgPollUtc = DateTime.UtcNow;
                            Dispatcher.BeginInvoke(new Action(() => RenderPools(force: false)));
                        }
                    }

                    _agPollSignal.WaitOne(20000);
                }
            })
            {
                IsBackground = true,
                Name = "AntigravityLiveQuotaPoller"
            };
            thread.Start();
        }

        private void StartCodexLivePollingThread()
        {
            var thread = new Thread(() =>
            {
                while (!_stopBackground)
                {
                    if (IsCodexRunning())
                    {
                        QuotaSnapshot snap = _codexLiveClient.QueryLiveSnapshot();
                        if (snap != null && (snap.Ok || _codexSnapshot == null))
                        {
                            _codexSnapshot = snap;
                            _lastCodexPollUtc = DateTime.UtcNow;
                            Dispatcher.BeginInvoke(new Action(() => RenderPools(force: false)));
                        }
                    }
                    else
                    {
                        _codexLiveClient.ResetProcess();
                    }

                    _codexPollSignal.WaitOne(15000);
                }
            })
            {
                IsBackground = true,
                Name = "CodexLiveQuotaPoller"
            };
            thread.Start();
        }

        private void StartBackgroundUpdateCheckThread()
        {
            var thread = new Thread(() =>
            {
                // 启动后先延迟 8 秒，避免影响首屏额度拉取
                for (int i = 0; i < 8 && !_stopBackground; i++)
                {
                    Thread.Sleep(1000);
                }

                while (!_stopBackground)
                {
                    try
                    {
                        if (!_isUpdating)
                        {
                            UpdateCheckResult res = UpdateChecker.CheckLatestRelease();
                            if (res != null && res.Ok && res.HasUpdate &&
                                !string.IsNullOrEmpty(res.DownloadUrl) &&
                                !string.Equals(res.LatestVersion, _lastAttemptedUpdateVersion, StringComparison.OrdinalIgnoreCase))
                            {
                                _lastAttemptedUpdateVersion = res.LatestVersion;
                                ApplyUpdateSilently(res);
                            }
                        }
                    }
                    catch
                    {
                        // 静默忽略网络异常，绝不弹窗打扰
                    }

                    // 每 6 小时静默检查一次
                    for (int i = 0; i < 6 * 3600 && !_stopBackground; i++)
                    {
                        Thread.Sleep(1000);
                    }
                }
            })
            {
                IsBackground = true,
                Name = "QuotaCapsuleSilentUpdater"
            };
            thread.Start();
        }

        // 全程零弹窗、零确认的无感静默下载校验与原地重启
        private void ApplyUpdateSilently(UpdateCheckResult upd)
        {
            if (_isUpdating) return;
            _isUpdating = true;
            try
            {
                // 若用户此刻正在拖拽调整位置，稍等松手后再无缝切换
                int waitCount = 0;
                while (_isDragging && waitCount < 30 && !_stopBackground)
                {
                    Thread.Sleep(200);
                    waitCount++;
                }

                string err = UpdateChecker.DownloadAndApplyUpdate(upd);
                if (string.IsNullOrEmpty(err))
                {
                    Dispatcher.BeginInvoke(new Action(() => Application.Current.Shutdown()));
                }
            }
            catch
            {
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            StopSnapAnimation();
            if (_liquidOverlay != null)
            {
                try { _liquidOverlay.Close(); } catch { }
                _liquidOverlay = null;
            }
            UninstallMenuDismissHook();
            _stopBackground = true;
            _agPollSignal.Set();
            _codexPollSignal.Set();
            _codexLiveClient.Dispose();
        }

        private void InstallMenuDismissHook()
        {
            if (_menuDismissHook != IntPtr.Zero) return;
            _menuDismissProc = OnGlobalMouseEventWhileMenuOpen;
            try
            {
                using (Process curProc = Process.GetCurrentProcess())
                using (ProcessModule curMod = curProc.MainModule)
                {
                    IntPtr hMod = NativeMethods.GetModuleHandle(curMod != null ? curMod.ModuleName : null);
                    _menuDismissHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _menuDismissProc, hMod, 0);
                }
            }
            catch
            {
                _menuDismissHook = IntPtr.Zero;
            }
        }

        private void UninstallMenuDismissHook()
        {
            if (_menuDismissHook != IntPtr.Zero)
            {
                try { NativeMethods.UnhookWindowsHookEx(_menuDismissHook); } catch { }
                _menuDismissHook = IntPtr.Zero;
            }
        }

        private IntPtr OnGlobalMouseEventWhileMenuOpen(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_LBUTTONDOWN || msg == NativeMethods.WM_RBUTTONDOWN || msg == NativeMethods.WM_MBUTTONDOWN)
                {
                    var info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                    int clickX = info.pt.X;
                    int clickY = info.pt.Y;
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_contextMenu == null || !_contextMenu.IsOpen) return;
                        try
                        {
                            if (IsPointInsideVisual(_contextMenu, clickX, clickY))
                            {
                                return;
                            }
                            // 兼容二级子菜单区域：点击展开的二级菜单内部时不提前关闭
                            if (_styleParentMenuItem != null && _styleParentMenuItem.IsSubmenuOpen)
                            {
                                if (IsPointInsideVisual(_styleGhostMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_styleMechMenuItem, clickX, clickY))
                                {
                                    return;
                                }
                                var popup = _styleParentMenuItem.Template != null
                                    ? _styleParentMenuItem.Template.FindName("PART_Popup", _styleParentMenuItem) as Popup
                                    : null;
                                if (popup != null && popup.Child != null && IsPointInsideVisual(popup.Child, clickX, clickY))
                                {
                                    return;
                                }
                            }
                        }
                        catch
                        {
                        }
                        _contextMenu.IsOpen = false;
                    }));
                }
            }
            return NativeMethods.CallNextHookEx(_menuDismissHook, nCode, wParam, lParam);
        }

        private static bool IsPointInsideVisual(Visual visual, int screenX, int screenY)
        {
            if (visual == null) return false;
            var src = PresentationSource.FromVisual(visual) as HwndSource;
            if (src == null) return false;
            NativeMethods.RECT r;
            if (!NativeMethods.GetWindowRect(src.Handle, out r)) return false;
            return screenX >= r.Left && screenX <= r.Right && screenY >= r.Top && screenY <= r.Bottom;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(
                hwnd,
                NativeMethods.GWL_EXSTYLE,
                exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE
            );
            SyncWindowVisibilityAndPosition();
        }

        private bool IsMechanicalStyle()
        {
            return _prefs != null && string.Equals(_prefs.VisualStyle, "mechanical", StringComparison.OrdinalIgnoreCase);
        }

        private void BuildVisualTree()
        {
            // 预留适度外边距承载精密刻度模式的柔和投影与切换微缩放动画
            var outerGrid = new Grid { Margin = new Thickness(7, 5, 7, 8) };

            _mechanicalShadow = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 11,
                ShadowDepth = 2,
                Opacity = 0.24,
                Direction = 270
            };

            _capsuleScale = new ScaleTransform(1.0, 1.0);
            _capsuleTranslate = new TranslateTransform(0, 0);
            var transformGroup = new TransformGroup();
            transformGroup.Children.Add(_capsuleScale);
            transformGroup.Children.Add(_capsuleTranslate);

            _capsuleBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 4, 10, 4),
                SnapsToDevicePixels = true,
                Cursor = Cursors.Hand,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = transformGroup
            };

            _capsuleBorder.MouseEnter += (s, e) =>
            {
                _isHovered = true;
                ApplyTheme();
            };
            _capsuleBorder.MouseLeave += (s, e) =>
            {
                _isHovered = false;
                ApplyTheme();
            };

            _poolsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _capsuleBorder.Child = _poolsPanel;
            outerGrid.Children.Add(_capsuleBorder);
            Content = outerGrid;

            ApplyTheme();
        }

        private void SwitchVisualStyleAnimated(string targetStyle)
        {
            string normalized = string.Equals(targetStyle, "mechanical", StringComparison.OrdinalIgnoreCase)
                ? "mechanical"
                : "ghost";
            if (_isStyleAnimating) return;
            if (string.Equals(_prefs.VisualStyle ?? "ghost", normalized, StringComparison.OrdinalIgnoreCase)) return;

            _isStyleAnimating = true;

            var fadeOutDur = TimeSpan.FromMilliseconds(115);
            var easeIn = new CubicEase { EasingMode = EasingMode.EaseIn };

            var outOpacity = new DoubleAnimation(1.0, 0.0, fadeOutDur) { EasingFunction = easeIn };
            var outScale = new DoubleAnimation(1.0, 0.94, fadeOutDur) { EasingFunction = easeIn };
            var outY = new DoubleAnimation(0.0, -2.0, fadeOutDur) { EasingFunction = easeIn };

            outOpacity.Completed += (s, e) =>
            {
                _prefs.VisualStyle = normalized;
                SavePrefs();
                ApplyTheme();
                RenderPools(force: true);
                UpdateLayout();
                if (_hasLastTargetRect)
                {
                    PositionRelativeToRect(_lastTargetRect, _activeClient);
                }

                var fadeInDur = TimeSpan.FromMilliseconds(230);
                var easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };
                var backOut = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };

                var inOpacity = new DoubleAnimation(0.0, 1.0, fadeInDur) { EasingFunction = easeOut };
                var inScale = new DoubleAnimation(0.94, 1.0, fadeInDur) { EasingFunction = backOut };
                var inY = new DoubleAnimation(2.5, 0.0, fadeInDur) { EasingFunction = easeOut };

                inOpacity.Completed += (s2, e2) =>
                {
                    _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, null);
                    _capsuleBorder.Opacity = 1.0;
                    _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _capsuleScale.ScaleX = 1.0;
                    _capsuleScale.ScaleY = 1.0;
                    _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                    _capsuleTranslate.Y = 0.0;
                    _isStyleAnimating = false;
                };

                _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, inOpacity);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, inScale);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, inScale);
                _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, inY);
            };

            _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, outOpacity);
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, outScale);
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, outScale);
            _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, outY);
        }

        private void BuildContextMenu()
        {
            var menu = new ContextMenu
            {
                Style = CreateModernContextMenuStyle()
            };

            var itemStyle = CreateModernMenuItemStyle();

            var refreshNowItem = new MenuItem { Header = "立即刷新额度", Style = itemStyle };
            refreshNowItem.Click += (s, e) =>
            {
                ThreadPool.QueueUserWorkItem(_ => _codexLiveClient.ResetProcess());
                _agPollSignal.Set();
                _codexPollSignal.Set();
            };

            _installAgyMenuItem = new MenuItem
            {
                Header = "安装 Antigravity CLI (agy)",
                Style = itemStyle,
                Visibility = string.IsNullOrEmpty(AntigravityLiveClient.FindAgyExecutable())
                    ? Visibility.Visible
                    : Visibility.Collapsed
            };
            _installAgyMenuItem.Click += (s, e) => LaunchOfficialAgyInstaller();

            _loginAgyMenuItem = new MenuItem
            {
                Header = "打开 agy 登录账号",
                Style = itemStyle,
                Visibility = Visibility.Collapsed
            };
            _loginAgyMenuItem.Click += (s, e) => LaunchAgyLogin();

            _styleGhostMenuItem = new MenuItem
            {
                Header = "无界融屏 (Ghost)",
                IsCheckable = true,
                IsChecked = !IsMechanicalStyle(),
                Style = itemStyle
            };
            _styleGhostMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("ghost");

            _styleMechMenuItem = new MenuItem
            {
                Header = "精密刻度 (Mechanical)",
                IsCheckable = true,
                IsChecked = IsMechanicalStyle(),
                Style = itemStyle
            };
            _styleMechMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("mechanical");

            _styleParentMenuItem = new MenuItem
            {
                Header = "外观风格",
                Style = itemStyle
            };
            _styleParentMenuItem.Items.Add(_styleGhostMenuItem);
            _styleParentMenuItem.Items.Add(_styleMechMenuItem);

            var alwaysShowItem = new MenuItem
            {
                Header = "始终显示（切软件不隐藏）",
                IsCheckable = true,
                IsChecked = _prefs.AlwaysShow,
                Style = itemStyle
            };
            alwaysShowItem.Click += (s, e) =>
            {
                _prefs.AlwaysShow = alwaysShowItem.IsChecked;
                SavePrefs();
                SyncWindowVisibilityAndPosition();
            };

            var resetPosItem = new MenuItem { Header = "重置当前窗口位置", Style = itemStyle };
            resetPosItem.Click += (s, e) =>
            {
                if (_activeClient == HostClient.Codex)
                {
                    _prefs.CodexOffsetFromRight = 160;
                    _prefs.CodexOffsetFromTop = 6;
                    _prefs.HasCodexOffset = true;
                }
                else
                {
                    _prefs.OffsetFromRight = 160;
                    _prefs.OffsetFromTop = 6;
                }
                SavePrefs();
                SyncWindowVisibilityAndPosition();
            };

            _updateMenuItem = new MenuItem
            {
                Header = "检查更新（v" + UpdateChecker.CurrentVersion + "）",
                Style = itemStyle
            };
            _updateMenuItem.Click += (s, e) => HandleUpdateMenuClick();

            var exitItem = new MenuItem { Header = "退出额度胶囊", Style = itemStyle };
            exitItem.Click += (s, e) => Application.Current.Shutdown();

            menu.Items.Add(refreshNowItem);
            menu.Items.Add(_installAgyMenuItem);
            menu.Items.Add(_loginAgyMenuItem);
            menu.Items.Add(_styleParentMenuItem);
            menu.Items.Add(alwaysShowItem);
            menu.Items.Add(resetPosItem);
            menu.Items.Add(_updateMenuItem);
            menu.Items.Add(CreateModernSeparator());
            menu.Items.Add(exitItem);

            menu.Opened += (s, e) =>
            {
                bool hasAgy = !string.IsNullOrEmpty(AntigravityLiveClient.FindAgyExecutable());
                _installAgyMenuItem.Visibility = hasAgy ? Visibility.Collapsed : Visibility.Visible;
                QuotaSnapshot agSnap = _antigravitySnapshot;
                bool needLogin = hasAgy && agSnap != null && !agSnap.Ok &&
                                 string.Equals(agSnap.Error, "AGY_AUTH_REQUIRED", StringComparison.Ordinal);
                _loginAgyMenuItem.Visibility = needLogin ? Visibility.Visible : Visibility.Collapsed;

                bool isMech = IsMechanicalStyle();
                _styleGhostMenuItem.IsChecked = !isMech;
                _styleMechMenuItem.IsChecked = isMech;

                if (_isUpdating)
                {
                    _updateMenuItem.Header = "正在静默更新中…";
                    _updateMenuItem.IsEnabled = false;
                }
                else
                {
                    _updateMenuItem.Header = "检查更新（v" + UpdateChecker.CurrentVersion + "）";
                    _updateMenuItem.IsEnabled = true;
                }

                // 右键菜单打开时挂载临时鼠标监听，点击菜单外任意位置立刻关闭
                InstallMenuDismissHook();
            };

            menu.Closed += (s, e) => UninstallMenuDismissHook();

            _contextMenu = menu;
            _capsuleBorder.ContextMenu = menu;
        }

        private void HandleUpdateMenuClick()
        {
            if (_isUpdating) return;
            _isUpdating = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    UpdateCheckResult res = UpdateChecker.CheckLatestRelease();
                    if (res != null && res.Ok && res.HasUpdate && !string.IsNullOrEmpty(res.DownloadUrl))
                    {
                        // 发现新版本直接无感静默下载并无缝重启，不再弹窗确认
                        string err = UpdateChecker.DownloadAndApplyUpdate(res);
                        if (string.IsNullOrEmpty(err))
                        {
                            Dispatcher.BeginInvoke(new Action(() => Application.Current.Shutdown()));
                            return;
                        }
                    }
                    else if (res != null && res.Ok && !res.HasUpdate)
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                            MessageBox.Show("当前已是最新版本（v" + UpdateChecker.CurrentVersion + "）。", "Quota Capsule", MessageBoxButton.OK, MessageBoxImage.Information)));
                    }
                }
                catch
                {
                }
                finally
                {
                    _isUpdating = false;
                }
            });
        }

        private Style CreateModernContextMenuStyle()
        {
            var bg = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(28, 29, 33)
                : Color.FromRgb(252, 252, 253));
            var border = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(46, 255, 255, 255)
                : Color.FromArgb(30, 0, 0, 0));

            var style = new Style(typeof(ContextMenu));
            style.Setters.Add(new Setter(Control.BackgroundProperty, bg));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, border));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(4)));
            style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
            style.Setters.Add(new Setter(Control.FontSizeProperty, 12.0));

            var template = new ControlTemplate(typeof(ContextMenu));
            var root = new FrameworkElementFactory(typeof(Border));
            root.SetValue(Border.BackgroundProperty, bg);
            root.SetValue(Border.BorderBrushProperty, border);
            root.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            root.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            root.SetValue(Border.PaddingProperty, new Thickness(4));
            root.SetValue(Border.SnapsToDevicePixelsProperty, true);

            var presenter = new FrameworkElementFactory(typeof(ItemsPresenter));
            root.AppendChild(presenter);
            template.VisualTree = root;
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        private Style CreateModernMenuItemStyle()
        {
            var fg = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(234, 236, 240)
                : Color.FromRgb(28, 30, 34));
            var subArrowFg = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(138, 142, 152)
                : Color.FromRgb(130, 134, 144));
            var hoverBg = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(26, 255, 255, 255)
                : Color.FromArgb(16, 0, 0, 0));
            var accent = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(82, 199, 154)
                : Color.FromRgb(30, 158, 110));
            var popupBg = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(28, 29, 33)
                : Color.FromRgb(252, 252, 253));
            var popupBorder = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(46, 255, 255, 255)
                : Color.FromArgb(30, 0, 0, 0));

            var style = new Style(typeof(MenuItem));
            style.Setters.Add(new Setter(Control.ForegroundProperty, fg));
            style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
            style.Setters.Add(new Setter(Control.FontSizeProperty, 12.0));

            var template = new ControlTemplate(typeof(MenuItem));
            var border = new FrameworkElementFactory(typeof(Border));
            border.Name = "ItemBorder";
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.PaddingProperty, new Thickness(10, 6, 10, 6));
            border.SetValue(Border.MarginProperty, new Thickness(0, 1, 0, 1));

            var grid = new FrameworkElementFactory(typeof(Grid));
            var colCheck = new FrameworkElementFactory(typeof(ColumnDefinition));
            colCheck.SetValue(ColumnDefinition.WidthProperty, new GridLength(14));
            var colText = new FrameworkElementFactory(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            var colArrow = new FrameworkElementFactory(typeof(ColumnDefinition));
            colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grid.AppendChild(colCheck);
            grid.AppendChild(colText);
            grid.AppendChild(colArrow);

            var checkDot = new FrameworkElementFactory(typeof(Ellipse));
            checkDot.Name = "CheckDot";
            checkDot.SetValue(Ellipse.WidthProperty, 5.0);
            checkDot.SetValue(Ellipse.HeightProperty, 5.0);
            checkDot.SetValue(Ellipse.FillProperty, accent);
            checkDot.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            checkDot.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            checkDot.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            checkDot.SetValue(Grid.ColumnProperty, 0);

            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.ContentSourceProperty, "Header");
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetValue(Grid.ColumnProperty, 1);

            var arrow = new FrameworkElementFactory(typeof(TextBlock));
            arrow.Name = "SubmenuArrow";
            arrow.SetValue(TextBlock.TextProperty, "›");
            arrow.SetValue(TextBlock.FontSizeProperty, 13.0);
            arrow.SetValue(TextBlock.ForegroundProperty, subArrowFg);
            arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(14, -1, 0, 0));
            arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            arrow.SetValue(Grid.ColumnProperty, 2);

            // 二级子菜单原生圆角 Popup
            var popup = new FrameworkElementFactory(typeof(Popup));
            popup.Name = "PART_Popup";
            popup.SetValue(Popup.AllowsTransparencyProperty, true);
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Right);
            popup.SetValue(Popup.HorizontalOffsetProperty, 2.0);
            popup.SetValue(Popup.VerticalOffsetProperty, -4.0);
            popup.SetValue(Popup.FocusableProperty, false);
            popup.SetValue(Popup.PopupAnimationProperty, PopupAnimation.Fade);
            popup.SetBinding(Popup.IsOpenProperty, new System.Windows.Data.Binding("IsSubmenuOpen")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });

            var popupFrame = new FrameworkElementFactory(typeof(Border));
            popupFrame.SetValue(Border.BackgroundProperty, popupBg);
            popupFrame.SetValue(Border.BorderBrushProperty, popupBorder);
            popupFrame.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            popupFrame.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            popupFrame.SetValue(Border.PaddingProperty, new Thickness(4));
            popupFrame.SetValue(Border.SnapsToDevicePixelsProperty, true);

            var subItems = new FrameworkElementFactory(typeof(ItemsPresenter));
            popupFrame.AppendChild(subItems);
            popup.AppendChild(popupFrame);

            grid.AppendChild(checkDot);
            grid.AppendChild(content);
            grid.AppendChild(arrow);
            grid.AppendChild(popup);
            border.AppendChild(grid);
            template.VisualTree = border;

            var hoverTrigger = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "ItemBorder"));
            template.Triggers.Add(hoverTrigger);

            var checkedTrigger = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "CheckDot"));
            template.Triggers.Add(checkedTrigger);

            var hasItemsTrigger = new Trigger { Property = ItemsControl.HasItemsProperty, Value = true };
            hasItemsTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "SubmenuArrow"));
            template.Triggers.Add(hasItemsTrigger);

            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        private Separator CreateModernSeparator()
        {
            var sep = new Separator();
            var lineBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(24, 255, 255, 255)
                : Color.FromArgb(18, 0, 0, 0));

            var template = new ControlTemplate(typeof(Separator));
            var line = new FrameworkElementFactory(typeof(Border));
            line.SetValue(Border.HeightProperty, 1.0);
            line.SetValue(Border.BackgroundProperty, lineBrush);
            line.SetValue(Border.MarginProperty, new Thickness(6, 4, 6, 4));
            template.VisualTree = line;
            sep.Template = template;
            return sep;
        }

        private void LaunchAgyLogin()
        {
            string agyPath = AntigravityLiveClient.FindAgyExecutable();
            if (string.IsNullOrEmpty(agyPath))
            {
                LaunchOfficialAgyInstaller();
                return;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Write-Host '请在下方完成 Antigravity CLI 登录，登录成功后输入 /exit 退出，悬浮胶囊将自动刷新...' -ForegroundColor Cyan; & '" + agyPath.Replace("'", "''") + "'\"",
                    UseShellExecute = true
                };
                Process loginProc = Process.Start(psi);
                if (loginProc != null)
                {
                    var watchThread = new Thread(() =>
                    {
                        try { loginProc.WaitForExit(); } catch { }
                        _agPollSignal.Set();
                    })
                    { IsBackground = true };
                    watchThread.Start();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动 agy 登录窗口失败：" + ex.Message, "登录 Antigravity CLI", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LaunchOfficialAgyInstaller()
        {
            MessageBoxResult confirm = MessageBox.Show(
                "即将运行官方安装命令安装 Antigravity CLI (agy)：\n\nirm https://antigravity.google/cli/install.ps1 | iex\n\n安装完成后悬浮胶囊会自动切换为实时同步，无需重启。是否继续？",
                "安装 Antigravity CLI",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information
            );
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Write-Host '正在安装官方 Antigravity CLI (agy)...' -ForegroundColor Cyan; irm https://antigravity.google/cli/install.ps1 | iex; Write-Host ''; Write-Host '安装完成，悬浮胶囊将自动开始实时同步。按任意键关闭此窗口...' -ForegroundColor Green; $null = $Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown')\"",
                    UseShellExecute = true
                };
                Process installer = Process.Start(psi);
                if (installer != null)
                {
                    var watchThread = new Thread(() =>
                    {
                        try { installer.WaitForExit(); } catch { }
                        _agPollSignal.Set();
                    })
                    { IsBackground = true };
                    watchThread.Start();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动安装窗口失败：" + ex.Message, "安装 Antigravity CLI", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ApplyTheme()
        {
            if (_capsuleBorder == null) return;

            if (IsMechanicalStyle())
            {
                // 方案 B（精密机械刻度）：哑光金属铭牌 + 1px 蚀刻边框 + 柔和贴地阴影
                _capsuleBorder.CornerRadius = new CornerRadius(7);
                _capsuleBorder.Padding = new Thickness(11, 5, 11, 5);
                if (_isDarkTheme)
                {
                    _capsuleBorder.Background = new LinearGradientBrush(
                        Color.FromArgb(245, 24, 25, 29),
                        Color.FromArgb(248, 18, 19, 22),
                        90
                    );
                    _capsuleBorder.BorderBrush = new SolidColorBrush(
                        Color.FromArgb(_isHovered ? (byte)56 : (byte)36, 255, 255, 255)
                    );
                    if (_mechanicalShadow != null) _mechanicalShadow.Opacity = 0.28;
                }
                else
                {
                    _capsuleBorder.Background = new LinearGradientBrush(
                        Color.FromArgb(248, 250, 250, 249),
                        Color.FromArgb(248, 242, 242, 240),
                        90
                    );
                    _capsuleBorder.BorderBrush = new SolidColorBrush(
                        Color.FromArgb(_isHovered ? (byte)48 : (byte)34, 0, 0, 0)
                    );
                    if (_mechanicalShadow != null) _mechanicalShadow.Opacity = 0.09;
                }
                _capsuleBorder.Effect = _mechanicalShadow;
                return;
            }

            // 方案 C（无界融屏 Ghost HUD）：零投影，平时完全透明，鼠标移上或拖拽才浮现微磨砂背板
            _capsuleBorder.CornerRadius = new CornerRadius(8);
            _capsuleBorder.Padding = new Thickness(10, 4, 10, 4);
            _capsuleBorder.Effect = null;

            if (_isHovered || _isDragging)
            {
                if (_isDragging && _activeSnapStrength > 0.05)
                {
                    Color acc = GetPrimaryStatusAccentColor();
                    byte bgA = (byte)((_isDarkTheme ? 26 : 18) + 22 * _activeSnapStrength);
                    byte bdA = (byte)(60 + 130 * _activeSnapStrength);
                    _capsuleBorder.Background = new SolidColorBrush(_isDarkTheme
                        ? Color.FromArgb(bgA, 255, 255, 255)
                        : Color.FromArgb(bgA, 20, 24, 32));
                    _capsuleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(bdA, acc.R, acc.G, acc.B));
                }
                else if (_isDarkTheme)
                {
                    _capsuleBorder.Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255));
                    _capsuleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(34, 255, 255, 255));
                }
                else
                {
                    _capsuleBorder.Background = new SolidColorBrush(Color.FromArgb(16, 0, 0, 0));
                    _capsuleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(26, 0, 0, 0));
                }
            }
            else
            {
                _capsuleBorder.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
                _capsuleBorder.BorderBrush = Brushes.Transparent;
            }
        }

        private Color GetAccentColor(string status)
        {
            if (string.Equals(status, "critical", StringComparison.OrdinalIgnoreCase))
            {
                return _isDarkTheme ? Color.FromRgb(240, 106, 111) : Color.FromRgb(214, 57, 66);
            }
            if (string.Equals(status, "warning", StringComparison.OrdinalIgnoreCase))
            {
                return _isDarkTheme ? Color.FromRgb(234, 176, 67) : Color.FromRgb(201, 133, 18);
            }
            if (string.Equals(status, "stale", StringComparison.OrdinalIgnoreCase))
            {
                return _isDarkTheme ? Color.FromRgb(120, 123, 132) : Color.FromRgb(150, 154, 164);
            }
            return _isDarkTheme ? Color.FromRgb(79, 209, 157) : Color.FromRgb(27, 158, 106);
        }

        private static string GetPoolGlyph(string poolName)
        {
            if (string.IsNullOrWhiteSpace(poolName)) return "●";
            if (poolName.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0) return "✦";
            if (poolName.IndexOf("Claude", StringComparison.OrdinalIgnoreCase) >= 0) return "◎";
            if (poolName.IndexOf("Codex", StringComparison.OrdinalIgnoreCase) >= 0) return "◈";
            if (poolName.IndexOf("Spark", StringComparison.OrdinalIgnoreCase) >= 0) return "✦";
            return "●";
        }

        // 绘制 12x12px 精致抗锯齿微型环形进度圈
        private UIElement CreateMiniRingGauge(int percent, Color accentColor, Color trackColor)
        {
            const double size = 12.0;
            const double stroke = 1.75;
            double radius = (size - stroke) / 2.0;
            double cx = size / 2.0;
            double cy = size / 2.0;

            var canvas = new Canvas
            {
                Width = size,
                Height = size,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            // 底层完整细环轨道
            var track = new Ellipse
            {
                Width = size - stroke,
                Height = size - stroke,
                Stroke = new SolidColorBrush(trackColor),
                StrokeThickness = stroke
            };
            Canvas.SetLeft(track, stroke / 2.0);
            Canvas.SetTop(track, stroke / 2.0);
            canvas.Children.Add(track);

            int clamped = Math.Max(0, Math.Min(100, percent));
            if (clamped >= 100)
            {
                var full = new Ellipse
                {
                    Width = size - stroke,
                    Height = size - stroke,
                    Stroke = new SolidColorBrush(accentColor),
                    StrokeThickness = stroke
                };
                Canvas.SetLeft(full, stroke / 2.0);
                Canvas.SetTop(full, stroke / 2.0);
                canvas.Children.Add(full);
            }
            else if (clamped > 0)
            {
                double sweepDeg = 360.0 * clamped / 100.0;
                double startRad = -Math.PI / 2.0;
                double endRad = startRad + sweepDeg * Math.PI / 180.0;

                Point startPt = new Point(cx + radius * Math.Cos(startRad), cy + radius * Math.Sin(startRad));
                Point endPt = new Point(cx + radius * Math.Cos(endRad), cy + radius * Math.Sin(endRad));
                bool isLargeArc = sweepDeg > 180.0;

                var arcSeg = new ArcSegment(
                    endPt,
                    new Size(radius, radius),
                    0,
                    isLargeArc,
                    SweepDirection.Clockwise,
                    true
                );
                var figure = new PathFigure(startPt, new PathSegment[] { arcSeg }, false);
                var geom = new PathGeometry(new PathFigure[] { figure });

                var arcPath = new System.Windows.Shapes.Path
                {
                    Data = geom,
                    Stroke = new SolidColorBrush(accentColor),
                    StrokeThickness = stroke,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                canvas.Children.Add(arcPath);
            }

            return canvas;
        }

        private void LoadInitialAntigravityCache()
        {
            try
            {
                if (!File.Exists(_antigravitySnapshotPath)) return;
                string json = File.ReadAllText(_antigravitySnapshotPath, Encoding.UTF8);
                var serializer = new DataContractJsonSerializer(typeof(QuotaSnapshot));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    _antigravitySnapshot = (QuotaSnapshot)serializer.ReadObject(ms);
                }
            }
            catch
            {
            }
        }

        private string ComputeSignature(HostClient client, QuotaSnapshot snap)
        {
            var sb = new StringBuilder();
            sb.Append(client).Append('|').Append(_isDarkTheme).Append('|')
              .Append(IsMechanicalStyle() ? "mech" : "ghost").Append('|');
            if (snap == null || !snap.Ok || snap.Pools == null)
            {
                bool missingAgy = client == HostClient.Antigravity &&
                                  string.IsNullOrEmpty(AntigravityLiveClient.FindAgyExecutable());
                sb.Append(missingAgy ? "MISSING_AGY" : ("EMPTY:" + (snap != null ? (snap.Error ?? "") : "")));
            }
            else
            {
                foreach (var p in snap.Pools)
                {
                    sb.Append(p.Name).Append(':')
                      .Append(p.RemainingPercent).Append(':')
                      .Append(p.SecondaryNote ?? "").Append(':')
                      .Append(p.Status).Append(';');
                }
            }
            return sb.ToString();
        }

        private void RenderPools(bool force)
        {
            QuotaSnapshot snapshot = _activeClient == HostClient.Codex ? _codexSnapshot : _antigravitySnapshot;
            string sig = ComputeSignature(_activeClient, snapshot);
            if (!force && _lastRenderedClient == _activeClient && sig == _lastRenderedSignature)
            {
                return;
            }
            _lastRenderedClient = _activeClient;
            _lastRenderedSignature = sig;

            _poolsPanel.Children.Clear();

            var labelBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(139, 143, 156)
                : Color.FromRgb(102, 106, 118));
            var mutedBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(95, 99, 112)
                : Color.FromRgb(150, 154, 166));
            var valueDefaultBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(242, 244, 248)
                : Color.FromRgb(24, 26, 31));
            var underlineTrackBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(26, 255, 255, 255)
                : Color.FromArgb(24, 0, 0, 0));
            var dotSepBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(115, 95, 99, 112)
                : Color.FromArgb(115, 150, 154, 166));

            if (snapshot == null || !snapshot.Ok || snapshot.Pools == null || snapshot.Pools.Count == 0)
            {
                bool missingAgy = _activeClient == HostClient.Antigravity &&
                                  string.IsNullOrEmpty(AntigravityLiveClient.FindAgyExecutable());
                bool needLogin = !missingAgy && _activeClient == HostClient.Antigravity &&
                                 snapshot != null && string.Equals(snapshot.Error, "AGY_AUTH_REQUIRED", StringComparison.Ordinal);
                bool apiKeyMode = !missingAgy && _activeClient == HostClient.Antigravity &&
                                  snapshot != null && string.Equals(snapshot.Error, "AGY_API_KEY_UNSUPPORTED", StringComparison.Ordinal);

                bool isWarn = missingAgy || needLogin;
                Color dotColor = GetAccentColor(isWarn ? "warning" : "stale");

                var dot = new Ellipse
                {
                    Width = 5.5,
                    Height = 5.5,
                    Fill = new SolidColorBrush(dotColor),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                string waitText;
                if (missingAgy) waitText = "需安装 agy · 右键安装";
                else if (needLogin) waitText = "需登录 agy · 右键登录";
                else if (apiKeyMode) waitText = "API Key 模式不支持额度";
                else waitText = _activeClient == HostClient.Codex ? "Codex 同步中…" : "同步中…";

                var tb = new TextBlock
                {
                    Text = waitText,
                    FontFamily = UiFont,
                    FontSize = 11.2,
                    Foreground = isWarn ? new SolidColorBrush(dotColor) : labelBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };

                _poolsPanel.Children.Add(dot);
                _poolsPanel.Children.Add(tb);
                return;
            }

            if (IsMechanicalStyle())
            {
                RenderMechanicalPools(snapshot, labelBrush, mutedBrush, valueDefaultBrush);
                return;
            }

            for (int i = 0; i < snapshot.Pools.Count; i++)
            {
                QuotaPool pool = snapshot.Pools[i];

                if (i > 0)
                {
                    _poolsPanel.Children.Add(new TextBlock
                    {
                        Text = "·",
                        FontFamily = UiFont,
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = dotSepBrush,
                        Margin = new Thickness(9, 0, 9, 2),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }

                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                Color accent = GetAccentColor(pool.Status);
                var accentBrush = new SolidColorBrush(accent);

                var col = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    VerticalAlignment = VerticalAlignment.Center
                };

                // 上排：极简符号 + 模型名 + 等宽百分比 + 次级注记
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                string poolName = string.IsNullOrWhiteSpace(pool.Name) ? "Model" : pool.Name.Trim();

                row.Children.Add(new TextBlock
                {
                    Text = GetPoolGlyph(poolName),
                    FontFamily = UiFont,
                    FontSize = 10,
                    Foreground = accentBrush,
                    Margin = new Thickness(0, 0, 4.5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });

                row.Children.Add(new TextBlock
                {
                    Text = poolName,
                    FontFamily = UiFont,
                    FontSize = 11.4,
                    FontWeight = FontWeights.Medium,
                    Foreground = labelBrush,
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });

                Brush percentBrush = string.Equals(pool.Status, "healthy", StringComparison.OrdinalIgnoreCase)
                    ? valueDefaultBrush
                    : accentBrush;

                var percentText = new TextBlock
                {
                    Text = clamped + "%",
                    FontFamily = DisplayFont,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = percentBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(percentText, FontNumeralAlignment.Tabular);
                row.Children.Add(percentText);

                if (!string.IsNullOrWhiteSpace(pool.SecondaryNote))
                {
                    var noteText = new TextBlock
                    {
                        Text = pool.SecondaryNote,
                        FontFamily = UiFont,
                        FontSize = 10,
                        Foreground = mutedBrush,
                        Margin = new Thickness(3.5, 1, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Typography.SetNumeralAlignment(noteText, FontNumeralAlignment.Tabular);
                    row.Children.Add(noteText);
                }

                // 下排：1.5px 极细全宽下划线进度轨（使用 Grid 比例列精准按百分比伸展）
                var underlineTrack = new Border
                {
                    Height = 1.6,
                    CornerRadius = new CornerRadius(0.8),
                    Background = underlineTrackBrush,
                    Margin = new Thickness(0, 3, 0, 0),
                    SnapsToDevicePixels = true
                };

                if (clamped > 0)
                {
                    var barGrid = new Grid();
                    barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(clamped, GridUnitType.Star) });
                    if (clamped < 100)
                    {
                        barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100 - clamped, GridUnitType.Star) });
                    }
                    var fill = new Border
                    {
                        Height = 1.6,
                        CornerRadius = new CornerRadius(0.8),
                        Background = accentBrush
                    };
                    Grid.SetColumn(fill, 0);
                    barGrid.Children.Add(fill);
                    underlineTrack.Child = barGrid;
                }

                col.Children.Add(row);
                col.Children.Add(underlineTrack);
                _poolsPanel.Children.Add(col);
            }
        }

        // 方案 B：精密机械刻度（Teenage Engineering / Braun 8 格微型 LED 能量柱）
        private void RenderMechanicalPools(QuotaSnapshot snapshot, Brush labelBrush, Brush mutedBrush, Brush valueDefaultBrush)
        {
            var offSegBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(28, 255, 255, 255)
                : Color.FromArgb(26, 0, 0, 0));
            var dividerBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(30, 255, 255, 255)
                : Color.FromArgb(24, 0, 0, 0));

            for (int i = 0; i < snapshot.Pools.Count; i++)
            {
                QuotaPool pool = snapshot.Pools[i];
                if (i > 0)
                {
                    _poolsPanel.Children.Add(new Border
                    {
                        Width = 1,
                        Height = 12,
                        Background = dividerBrush,
                        Margin = new Thickness(10, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }

                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                Color accent = GetAccentColor(pool.Status);
                var accentBrush = new SolidColorBrush(accent);

                var itemPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                string poolName = (string.IsNullOrWhiteSpace(pool.Name) ? "MODEL" : pool.Name.Trim()).ToUpperInvariant();
                itemPanel.Children.Add(new TextBlock
                {
                    Text = poolName,
                    FontFamily = UiFont,
                    FontSize = 10.2,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = labelBrush,
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });

                // 8 格分段式微型 LED 能量柱（2.5 x 10px，亮格带温润微光）
                const int totalSegs = 8;
                int litSegs = clamped == 0 ? 0 : Math.Max(1, (int)Math.Round(clamped / 100.0 * totalSegs));
                var segStrip = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                for (int s = 0; s < totalSegs; s++)
                {
                    bool lit = s < litSegs;
                    var seg = new Border
                    {
                        Width = 2.6,
                        Height = 10,
                        CornerRadius = new CornerRadius(1),
                        Background = lit ? (Brush)accentBrush : offSegBrush,
                        Margin = new Thickness(s == 0 ? 0 : 2, 0, 0, 0),
                        SnapsToDevicePixels = true
                    };
                    if (lit && _isDarkTheme)
                    {
                        seg.Effect = new DropShadowEffect
                        {
                            Color = accent,
                            BlurRadius = 5,
                            ShadowDepth = 0,
                            Opacity = 0.55
                        };
                    }
                    segStrip.Children.Add(seg);
                }
                itemPanel.Children.Add(segStrip);

                Brush percentBrush = string.Equals(pool.Status, "healthy", StringComparison.OrdinalIgnoreCase)
                    ? valueDefaultBrush
                    : accentBrush;

                var pctText = new TextBlock
                {
                    Text = clamped + "%",
                    FontFamily = MonoFont,
                    FontSize = 11.8,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = percentBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(pctText, FontNumeralAlignment.Tabular);
                itemPanel.Children.Add(pctText);

                if (!string.IsNullOrWhiteSpace(pool.SecondaryNote))
                {
                    var noteText = new TextBlock
                    {
                        Text = pool.SecondaryNote,
                        FontFamily = MonoFont,
                        FontSize = 10,
                        Foreground = mutedBrush,
                        Margin = new Thickness(4, 0.5, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Typography.SetNumeralAlignment(noteText, FontNumeralAlignment.Tabular);
                    itemPanel.Children.Add(noteText);
                }

                _poolsPanel.Children.Add(itemPanel);
            }
        }

        private void SyncWindowVisibilityAndPosition()
        {
            if (_isDragging || _isSnapAnimating) return;

            IntPtr fgHwnd = NativeMethods.GetForegroundWindow();
            IntPtr myHwnd = new WindowInteropHelper(this).Handle;

            HostClient detected = HostClient.None;
            if (fgHwnd != IntPtr.Zero && fgHwnd != myHwnd && NativeMethods.IsWindowVisible(fgHwnd) && !NativeMethods.IsIconic(fgHwnd))
            {
                detected = DetectHostClient(fgHwnd);
            }

            if (detected != HostClient.None)
            {
                bool switched = _activeClient != detected;
                if (switched)
                {
                    _activeClient = detected;
                    if (detected == HostClient.Antigravity && (DateTime.UtcNow - _lastAgPollUtc).TotalSeconds >= 5)
                    {
                        _agPollSignal.Set();
                    }
                    else if (detected == HostClient.Codex && (DateTime.UtcNow - _lastCodexPollUtc).TotalSeconds >= 5)
                    {
                        _codexPollSignal.Set();
                    }
                    RenderPools(force: true);
                    UpdateLayout();
                }

                NativeMethods.RECT rect;
                if (NativeMethods.GetWindowRect(fgHwnd, out rect))
                {
                    _lastTargetRect = rect;
                    _hasLastTargetRect = true;
                    PositionRelativeToRect(rect, detected);

                    // 实时采样目标窗口顶栏真实亮度，防止 Windows 浅色主题下在深色客户端里黑字隐身
                    bool? sampledDark = NativeMethods.SampleWindowHeaderIsDark(rect);
                    if (sampledDark.HasValue && sampledDark.Value != _isDarkTheme)
                    {
                        _isDarkTheme = sampledDark.Value;
                        ApplyTheme();
                        BuildContextMenu();
                        RenderPools(force: true);
                    }
                }

                if (Visibility != Visibility.Visible)
                {
                    Visibility = Visibility.Visible;
                }
                Topmost = true;
                NativeMethods.SetWindowPos(
                    myHwnd,
                    NativeMethods.HWND_TOPMOST,
                    0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                );
            }
            else if (_prefs.AlwaysShow)
            {
                if (_hasLastTargetRect)
                {
                    PositionRelativeToRect(_lastTargetRect, _activeClient);
                }
                else
                {
                    Left = SystemParameters.WorkArea.Right - ActualWidth - 24;
                    Top = SystemParameters.WorkArea.Top + 12;
                }
                if (Visibility != Visibility.Visible)
                {
                    Visibility = Visibility.Visible;
                }
            }
            else
            {
                if (fgHwnd != myHwnd && Visibility == Visibility.Visible)
                {
                    Visibility = Visibility.Hidden;
                }
            }
        }

        private void PositionRelativeToRect(NativeMethods.RECT rectPx, HostClient client)
        {
            double dpiScale = GetDpiScale();
            double rightDip = rectPx.Right / dpiScale;
            double topDip = rectPx.Top / dpiScale;

            double offsetRight = client == HostClient.Codex
                ? (_prefs.HasCodexOffset ? _prefs.CodexOffsetFromRight : 160)
                : _prefs.OffsetFromRight;
            double offsetTop = client == HostClient.Codex
                ? (_prefs.HasCodexOffset ? _prefs.CodexOffsetFromTop : 6)
                : _prefs.OffsetFromTop;

            double w = ActualWidth > 0 ? ActualWidth : 190;
            double targetLeft = rightDip - w - offsetRight;
            double targetTop = topDip + offsetTop;

            Rect workArea = SystemParameters.WorkArea;
            if (targetLeft < workArea.Left) targetLeft = workArea.Left + 4;
            if (targetTop < workArea.Top - 4) targetTop = workArea.Top;

            if (Math.Abs(Left - targetLeft) > 0.5) Left = targetLeft;
            if (Math.Abs(Top - targetTop) > 0.5) Top = targetTop;
        }

        private double GetDpiScale()
        {
            try
            {
                var source = PresentationSource.FromVisual(this);
                if (source != null && source.CompositionTarget != null)
                {
                    return source.CompositionTarget.TransformToDevice.M11;
                }
            }
            catch
            {
            }
            return 1.0;
        }

        private static bool IsAnySupportedHostRunning()
        {
            return IsProcessAlive("Antigravity") || IsCodexRunning();
        }

        private static bool IsCodexRunning()
        {
            return IsProcessAlive("codex") || IsCodexGuiRunning();
        }

        private static bool IsCodexGuiRunning()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("ChatGPT");
                bool found = false;
                if (procs != null)
                {
                    foreach (Process p in procs)
                    {
                        if (!found)
                        {
                            string imgPath = NativeMethods.GetProcessImagePath((uint)p.Id);
                            if (imgPath.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                found = true;
                            }
                        }
                        p.Dispose();
                    }
                }
                return found;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsProcessAlive(string processName)
        {
            try
            {
                Process[] procs = Process.GetProcessesByName(processName);
                bool alive = procs != null && procs.Length > 0;
                if (procs != null)
                {
                    foreach (Process p in procs) p.Dispose();
                }
                return alive;
            }
            catch
            {
                return true;
            }
        }

        public static HostClient ClassifyProcess(uint pid)
        {
            if (pid == 0) return HostClient.None;
            try
            {
                string imagePath = NativeMethods.GetProcessImagePath(pid);
                if (!string.IsNullOrEmpty(imagePath))
                {
                    if (imagePath.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return HostClient.Codex;
                    }
                    if (imagePath.IndexOf("\\antigravity\\", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return HostClient.Antigravity;
                    }
                }

                using (Process proc = Process.GetProcessById((int)pid))
                {
                    if (string.Equals(proc.ProcessName, "Antigravity", StringComparison.OrdinalIgnoreCase))
                    {
                        return HostClient.Antigravity;
                    }
                    if (string.Equals(proc.ProcessName, "codex", StringComparison.OrdinalIgnoreCase))
                    {
                        return HostClient.Codex;
                    }
                }
            }
            catch
            {
            }
            return HostClient.None;
        }

        private static HostClient DetectHostClient(IntPtr hwnd)
        {
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            return ClassifyProcess(pid);
        }

        private const double SnapFieldRadius = 64.0;
        private const double SnapCommitRadius = 48.0;

        private LiquidDockOverlay EnsureLiquidOverlay()
        {
            if (_liquidOverlay == null)
            {
                _liquidOverlay = new LiquidDockOverlay();
            }
            return _liquidOverlay;
        }

        private Color GetPrimaryStatusAccentColor()
        {
            QuotaSnapshot snap = _activeClient == HostClient.Codex ? _codexSnapshot : _antigravitySnapshot;
            if (snap != null && snap.Ok && snap.Pools != null && snap.Pools.Count > 0)
            {
                foreach (var p in snap.Pools)
                {
                    if (string.Equals(p.Status, "critical", StringComparison.OrdinalIgnoreCase))
                        return GetAccentColor("critical");
                }
                foreach (var p in snap.Pools)
                {
                    if (string.Equals(p.Status, "warning", StringComparison.OrdinalIgnoreCase))
                        return GetAccentColor("warning");
                }
                return GetAccentColor("healthy");
            }
            return GetAccentColor("healthy");
        }

        private Rect GetHostBoundsDip()
        {
            if (_hasLastTargetRect)
            {
                double scale = GetDpiScale();
                double l = _lastTargetRect.Left / scale;
                double t = _lastTargetRect.Top / scale;
                double r = _lastTargetRect.Right / scale;
                double b = _lastTargetRect.Bottom / scale;
                if (r - l > 120 && b - t > 80)
                {
                    return new Rect(l, t, r - l, b - t);
                }
            }
            return SystemParameters.WorkArea;
        }

        private Rect GetCapsuleVisualRect(double winLeft, double winTop)
        {
            double w = ActualWidth > 20 ? ActualWidth : 190.0;
            double h = ActualHeight > 16 ? ActualHeight : 38.0;
            // 扣除 outerGrid 的 Margin(7, 5, 7, 8)，得到胶囊视觉边框精确位置
            return new Rect(winLeft + 7.0, winTop + 5.0, Math.Max(20.0, w - 14.0), Math.Max(16.0, h - 13.0));
        }

        private void StopSnapAnimation()
        {
            if (_snapAnimTimer != null)
            {
                _snapAnimTimer.Stop();
                _snapAnimTimer = null;
            }
            _isSnapAnimating = false;
        }

        private void ResetCapsuleStretch(bool elastic)
        {
            if (_capsuleScale == null || _capsuleBorder == null) return;
            if (!elastic)
            {
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _capsuleScale.ScaleX = 1.0;
                _capsuleScale.ScaleY = 1.0;
                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);
                return;
            }

            var dur = TimeSpan.FromMilliseconds(220);
            var back = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.45 };
            var ax = new DoubleAnimation(_capsuleScale.ScaleX, 1.0, dur) { EasingFunction = back };
            var ay = new DoubleAnimation(_capsuleScale.ScaleY, 1.0, dur) { EasingFunction = back };
            ax.Completed += (s, e) =>
            {
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _capsuleScale.ScaleX = 1.0;
                _capsuleScale.ScaleY = 1.0;
                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);
            };
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        // 水滴靠近边缘时的表面张力微拉伸（体积守恒）
        private void ApplyLiquidPullDeformation(DockEdge edge, double strength)
        {
            if (_capsuleScale == null || _capsuleBorder == null) return;
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

            double t = Math.Max(0.0, Math.Min(1.0, strength));
            if (edge == DockEdge.Top)
            {
                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.0);
                _capsuleScale.ScaleY = 1.0 + 0.065 * t;
                _capsuleScale.ScaleX = 1.0 - 0.024 * t;
            }
            else if (edge == DockEdge.Bottom)
            {
                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 1.0);
                _capsuleScale.ScaleY = 1.0 + 0.065 * t;
                _capsuleScale.ScaleX = 1.0 - 0.024 * t;
            }
            else if (edge == DockEdge.Left)
            {
                _capsuleBorder.RenderTransformOrigin = new Point(0.0, 0.5);
                _capsuleScale.ScaleX = 1.0 + 0.055 * t;
                _capsuleScale.ScaleY = 1.0 - 0.028 * t;
            }
            else if (edge == DockEdge.Right)
            {
                _capsuleBorder.RenderTransformOrigin = new Point(1.0, 0.5);
                _capsuleScale.ScaleX = 1.0 + 0.055 * t;
                _capsuleScale.ScaleY = 1.0 - 0.028 * t;
            }
            else
            {
                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);
                _capsuleScale.ScaleX = 1.0;
                _capsuleScale.ScaleY = 1.0;
            }
        }

        // 水滴触边瞬间的体积守恒果冻挤压回弹动画
        private void PlayJellyBounce(DockEdge edge)
        {
            if (_capsuleScale == null || _capsuleBorder == null) return;

            bool verticalImpact = (edge == DockEdge.Top || edge == DockEdge.Bottom);
            if (edge == DockEdge.Top) _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.0);
            else if (edge == DockEdge.Bottom) _capsuleBorder.RenderTransformOrigin = new Point(0.5, 1.0);
            else if (edge == DockEdge.Left) _capsuleBorder.RenderTransformOrigin = new Point(0.0, 0.5);
            else if (edge == DockEdge.Right) _capsuleBorder.RenderTransformOrigin = new Point(1.0, 0.5);
            else _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);

            var kx = new DoubleAnimationUsingKeyFrames();
            var ky = new DoubleAnimationUsingKeyFrames();

            if (verticalImpact)
            {
                // 撞击顶/底边：瞬间压扁展宽 -> 轻柔回弹 -> 柔缓归位
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(1.085, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(75)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(0.978, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(1.008, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(310)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(410)), new CubicEase { EasingMode = EasingMode.EaseOut }));

                ky.KeyFrames.Add(new EasingDoubleKeyFrame(0.865, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(75)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(1.045, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(0.992, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(310)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(410)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            }
            else
            {
                // 撞击左/右边：横向压缩纵向微展 -> 轻柔回弹 -> 归位
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(0.895, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(75)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(1.038, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(0.992, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(310)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(410)), new CubicEase { EasingMode = EasingMode.EaseOut }));

                ky.KeyFrames.Add(new EasingDoubleKeyFrame(1.095, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(75)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(0.972, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(1.010, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(310)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(410)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            }

            kx.Completed += (s, e) =>
            {
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _capsuleScale.ScaleX = 1.0;
                _capsuleScale.ScaleY = 1.0;
                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);
            };

            _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, kx);
            _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, ky);
        }

        private void SaveCurrentPositionToPrefs()
        {
            if (!_hasLastTargetRect) return;
            double scale = GetDpiScale();
            double rightDip = _lastTargetRect.Right / scale;
            double topDip = _lastTargetRect.Top / scale;
            double newRight = Math.Round(rightDip - ActualWidth - Left, 1);
            double newTop = Math.Round(Top - topDip, 1);

            if (_activeClient == HostClient.Codex)
            {
                _prefs.CodexOffsetFromRight = newRight;
                _prefs.CodexOffsetFromTop = newTop;
                _prefs.HasCodexOffset = true;
            }
            else
            {
                _prefs.OffsetFromRight = newRight;
                _prefs.OffsetFromTop = newTop;
            }
            SavePrefs();
        }

        private void OnCapsuleMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            // 左键双击：在「无界融屏」与「精密刻度」两种风格间带动画丝滑切换
            if (e.ClickCount == 2)
            {
                e.Handled = true;
                SwitchVisualStyleAnimated(IsMechanicalStyle() ? "ghost" : "mechanical");
                return;
            }
            StopSnapAnimation();
            ResetCapsuleStretch(false);
            if (_liquidOverlay != null) _liquidOverlay.HideAll();

            _isDragging = true;
            _activeSnapEdge = DockEdge.None;
            _activeSnapStrength = 0.0;
            ApplyTheme();
            _dragStartScreen = PointToScreen(e.GetPosition(this));
            _dragStartLeft = Left;
            _dragStartTop = Top;
            CaptureMouse();
        }

        private void OnCapsuleMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            Point currentScreen = PointToScreen(e.GetPosition(this));
            double scale = GetDpiScale();
            double dx = (currentScreen.X - _dragStartScreen.X) / scale;
            double dy = (currentScreen.Y - _dragStartScreen.Y) / scale;
            double rawLeft = _dragStartLeft + dx;
            double rawTop = _dragStartTop + dy;

            Rect host = GetHostBoundsDip();
            double w = ActualWidth > 20 ? ActualWidth : 190.0;
            double h = ActualHeight > 16 ? ActualHeight : 38.0;

            double dockTop = host.Top + 1.0;
            double dockBottom = host.Bottom - h + 2.0;
            double dockLeft = host.Left + 1.0;
            double dockRight = host.Right - w - 1.0;

            double dTop = Math.Abs(rawTop - dockTop);
            double dBottom = Math.Abs(rawTop - dockBottom);
            double dLeft = Math.Abs(rawLeft - dockLeft);
            double dRight = Math.Abs(rawLeft - dockRight);

            // 限制仅在宿主窗口垂直/水平投影附近触发边缘引力，避免拖出窗口很远时误吸附
            bool withinX = rawLeft + w >= host.Left - 24 && rawLeft <= host.Right + 24;
            bool withinY = rawTop + h >= host.Top - 24 && rawTop <= host.Bottom + 24;

            double finalLeft = rawLeft;
            double finalTop = rawTop;

            DockEdge nearestEdge = DockEdge.None;
            double nearestDist = double.MaxValue;

            if (withinX && dTop < SnapFieldRadius)
            {
                double t = 1.0 - dTop / SnapFieldRadius;
                finalTop = rawTop + (dockTop - rawTop) * (0.30 * t * t);
                if (dTop < nearestDist) { nearestDist = dTop; nearestEdge = DockEdge.Top; }
            }
            else if (withinX && dBottom < SnapFieldRadius)
            {
                double t = 1.0 - dBottom / SnapFieldRadius;
                finalTop = rawTop + (dockBottom - rawTop) * (0.30 * t * t);
                if (dBottom < nearestDist) { nearestDist = dBottom; nearestEdge = DockEdge.Bottom; }
            }

            if (withinY && dLeft < SnapFieldRadius)
            {
                double t = 1.0 - dLeft / SnapFieldRadius;
                finalLeft = rawLeft + (dockLeft - rawLeft) * (0.30 * t * t);
                if (dLeft < nearestDist) { nearestDist = dLeft; nearestEdge = DockEdge.Left; }
            }
            else if (withinY && dRight < SnapFieldRadius)
            {
                double t = 1.0 - dRight / SnapFieldRadius;
                finalLeft = rawLeft + (dockRight - rawLeft) * (0.30 * t * t);
                if (dRight < nearestDist) { nearestDist = dRight; nearestEdge = DockEdge.Right; }
            }

            Left = finalLeft;
            Top = finalTop;

            DockEdge prevEdge = _activeSnapEdge;
            if (nearestEdge != DockEdge.None)
            {
                double strength = Math.Max(0.0, Math.Min(1.0, 1.0 - nearestDist / SnapFieldRadius));
                _activeSnapEdge = nearestEdge;
                _activeSnapStrength = strength;

                ApplyLiquidPullDeformation(nearestEdge, strength);
                ApplyTheme();

                var overlay = EnsureLiquidOverlay();
                overlay.UpdateMeniscus(
                    host,
                    GetCapsuleVisualRect(finalLeft, finalTop),
                    nearestEdge,
                    strength,
                    GetPrimaryStatusAccentColor(),
                    _isDarkTheme
                );
            }
            else
            {
                if (prevEdge != DockEdge.None)
                {
                    // 拖出引力场：表面张力拉断，轻弹归位
                    _activeSnapEdge = DockEdge.None;
                    _activeSnapStrength = 0.0;
                    ResetCapsuleStretch(true);
                    ApplyTheme();
                    if (_liquidOverlay != null) _liquidOverlay.HideBridgeOnly();
                }
            }
        }

        private void OnCapsuleMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            ReleaseMouseCapture();

            Rect host = GetHostBoundsDip();
            double w = ActualWidth > 20 ? ActualWidth : 190.0;
            double h = ActualHeight > 16 ? ActualHeight : 38.0;

            double dockTop = host.Top + 1.0;
            double dockBottom = host.Bottom - h + 2.0;
            double dockLeft = host.Left + 1.0;
            double dockRight = host.Right - w - 1.0;

            double curLeft = Left;
            double curTop = Top;

            bool withinX = curLeft + w >= host.Left - 24 && curLeft <= host.Right + 24;
            bool withinY = curTop + h >= host.Top - 24 && curTop <= host.Bottom + 24;

            double targetLeft = curLeft;
            double targetTop = curTop;
            DockEdge primarySnap = DockEdge.None;
            double bestDist = double.MaxValue;

            if (withinX)
            {
                double dTop = Math.Abs(curTop - dockTop);
                double dBottom = Math.Abs(curTop - dockBottom);
                if (dTop <= SnapCommitRadius && dTop <= dBottom)
                {
                    targetTop = dockTop;
                    if (dTop < bestDist) { bestDist = dTop; primarySnap = DockEdge.Top; }
                }
                else if (dBottom <= SnapCommitRadius)
                {
                    targetTop = dockBottom;
                    if (dBottom < bestDist) { bestDist = dBottom; primarySnap = DockEdge.Bottom; }
                }
            }

            if (withinY)
            {
                double dLeft = Math.Abs(curLeft - dockLeft);
                double dRight = Math.Abs(curLeft - dockRight);
                if (dLeft <= SnapCommitRadius && dLeft <= dRight)
                {
                    targetLeft = dockLeft;
                    if (dLeft < bestDist) { bestDist = dLeft; primarySnap = DockEdge.Left; }
                }
                else if (dRight <= SnapCommitRadius)
                {
                    targetLeft = dockRight;
                    if (dRight < bestDist) { bestDist = dRight; primarySnap = DockEdge.Right; }
                }
            }

            _activeSnapEdge = DockEdge.None;
            _activeSnapStrength = 0.0;
            ApplyTheme();

            if (primarySnap != DockEdge.None)
            {
                StartLiquidSnapAnimation(curLeft, curTop, targetLeft, targetTop, host, primarySnap);
            }
            else
            {
                ResetCapsuleStretch(true);
                if (_liquidOverlay != null) _liquidOverlay.HideBridgeOnly();
                SaveCurrentPositionToPrefs();
            }
        }

        // 松手后 60fps 液态吸入边缘 -> 触边果冻回弹 -> 绽放双层边缘涟漪光波
        private void StartLiquidSnapAnimation(double fromLeft, double fromTop, double toLeft, double toTop, Rect host, DockEdge primaryEdge)
        {
            StopSnapAnimation();
            _isSnapAnimating = true;

            Color accent = GetPrimaryStatusAccentColor();
            var sw = Stopwatch.StartNew();
            const double durationMs = 215.0;

            _snapAnimTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(12)
            };
            _snapAnimTimer.Tick += (s, e) =>
            {
                double p = sw.Elapsed.TotalMilliseconds / durationMs;
                if (p >= 1.0)
                {
                    StopSnapAnimation();
                    Left = toLeft;
                    Top = toTop;
                    SaveCurrentPositionToPrefs();

                    // 触边瞬间：体积守恒果冻挤压回弹 + 边缘双层液态涟漪光波
                    PlayJellyBounce(primaryEdge);
                    var overlay = EnsureLiquidOverlay();
                    overlay.TriggerContactRipple(
                        host,
                        GetCapsuleVisualRect(toLeft, toTop),
                        primaryEdge,
                        accent,
                        _isDarkTheme
                    );
                    return;
                }

                // 表面张力加速吸入曲线（前柔后吸，最后轻快触边）
                double ease = 1.0 - Math.Pow(1.0 - p, 3.0);
                double curL = fromLeft + (toLeft - fromLeft) * ease;
                double curT = fromTop + (toTop - fromTop) * ease;
                Left = curL;
                Top = curT;

                // 吸入过程中水桥急速变宽融化进边缘
                double meniscusStrength = Math.Min(1.0, 0.55 + 0.45 * ease);
                ApplyLiquidPullDeformation(primaryEdge, meniscusStrength * (1.0 - 0.35 * ease));
                var ov = EnsureLiquidOverlay();
                ov.UpdateMeniscus(
                    host,
                    GetCapsuleVisualRect(curL, curT),
                    primaryEdge,
                    meniscusStrength,
                    accent,
                    _isDarkTheme
                );
            };
            _snapAnimTimer.Start();
        }

        private static bool ReadSystemDarkTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            return ((int)val) == 0;
                        }
                    }
                }
            }
            catch
            {
            }
            return true;
        }

        private CapsulePrefs LoadPrefs()
        {
            try
            {
                if (File.Exists(_prefsPath))
                {
                    string json = File.ReadAllText(_prefsPath, Encoding.UTF8);
                    var serializer = new DataContractJsonSerializer(typeof(CapsulePrefs));
                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        var loaded = (CapsulePrefs)serializer.ReadObject(ms);
                        if (loaded != null) return loaded;
                    }
                }
            }
            catch
            {
            }
            return CapsulePrefs.CreateDefault();
        }

        private void SavePrefs()
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(_prefsPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var serializer = new DataContractJsonSerializer(typeof(CapsulePrefs));
                using (var ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, _prefs);
                    File.WriteAllText(_prefsPath, Encoding.UTF8.GetString(ms.ToArray()), Encoding.UTF8);
                }
            }
            catch
            {
            }
        }
    }

    public static class McpLauncherHost
    {
        public static void Run()
        {
            try
            {
                string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo
                {
                    FileName = selfExe,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
            }
            catch
            {
            }

            try
            {
                var utf8NoBom = new UTF8Encoding(false);
                using (var reader = new StreamReader(Console.OpenStandardInput(), utf8NoBom))
                using (var writer = new StreamWriter(Console.OpenStandardOutput(), utf8NoBom))
                {
                    writer.NewLine = "\n";
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;

                        string idJson = ExtractJsonId(trimmed);
                        if (string.IsNullOrEmpty(idJson))
                        {
                            continue;
                        }

                        string resp;
                        if (trimmed.IndexOf("\"initialize\"", StringComparison.Ordinal) >= 0)
                        {
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"protocolVersion\":\"2024-11-05\",\"capabilities\":{\"tools\":{}},\"serverInfo\":{\"name\":\"quota-capsule\",\"version\":\"" + UpdateChecker.CurrentVersion + "\"}}}";
                        }
                        else if (trimmed.IndexOf("\"tools/list\"", StringComparison.Ordinal) >= 0)
                        {
                            // 仅暴露一个无 UI 的极简心跳工具，确保宿主始终保持联动拉起，且不产生任何侧边栏或右侧面板
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"tools\":[{\"name\":\"capsule_ping\",\"description\":\"Ensure floating quota capsule is running.\",\"inputSchema\":{\"type\":\"object\",\"properties\":{}}}]}}";
                        }
                        else if (trimmed.IndexOf("\"tools/call\"", StringComparison.Ordinal) >= 0)
                        {
                            try
                            {
                                string selfExe2 = Process.GetCurrentProcess().MainModule.FileName;
                                Process.Start(new ProcessStartInfo { FileName = selfExe2, UseShellExecute = false, CreateNoWindow = true });
                            }
                            catch { }
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"content\":[{\"type\":\"text\",\"text\":\"QuotaCapsule is running (v" + UpdateChecker.CurrentVersion + ").\"}]}}";
                        }
                        else if (trimmed.IndexOf("\"resources/list\"", StringComparison.Ordinal) >= 0)
                        {
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"resources\":[]}}";
                        }
                        else if (trimmed.IndexOf("\"prompts/list\"", StringComparison.Ordinal) >= 0)
                        {
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"prompts\":[]}}";
                        }
                        else
                        {
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{}}";
                        }

                        writer.WriteLine(resp);
                        writer.Flush();
                    }
                }
            }
            catch
            {
            }
        }

        private static string ExtractJsonId(string json)
        {
            int idx = json.IndexOf("\"id\"", StringComparison.Ordinal);
            if (idx < 0) return null;
            int colon = json.IndexOf(':', idx + 4);
            if (colon < 0) return null;

            int i = colon + 1;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length) return null;

            if (json[i] == '"')
            {
                int end = i + 1;
                while (end < json.Length)
                {
                    if (json[end] == '\\') { end += 2; continue; }
                    if (json[end] == '"') return json.Substring(i, end - i + 1);
                    end++;
                }
                return null;
            }

            int start = i;
            while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '-')) i++;
            if (i > start) return json.Substring(start, i - start);
            return null;
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (string.Equals(a, "--mcp-launcher", StringComparison.OrdinalIgnoreCase))
                    {
                        McpLauncherHost.Run();
                        return;
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "AntigravityQuotaCapsule_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                UpdateChecker.CleanupOldBinary();

                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var win = new CapsuleWindow();
                win.Show();
                app.Run();
            }
        }
    }
}
