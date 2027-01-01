// Copyright (c) 2026 imgold2023-dot
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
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
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace AntigravityQuotaCapsule
{
    // 根据 Windows 系统显示语言自动切换中英双语（zh* -> 简体中文，其他系统语言 -> English）
    public static class I18n
    {
        private static bool _isChinese = DetectSystemChinese();
        private static bool _hasCliOverride = false;

        public static bool IsChinese
        {
            get { return _isChinese; }
        }

        public static string NormalizePreference(string pref)
        {
            if (string.Equals(pref, "zh", StringComparison.OrdinalIgnoreCase)) return "zh";
            if (string.Equals(pref, "en", StringComparison.OrdinalIgnoreCase)) return "en";
            return "auto";
        }

        private static bool DetectSystemChinese()
        {
            try
            {
                string envLang = Environment.GetEnvironmentVariable("QUOTA_CAPSULE_LANG");
                if (!string.IsNullOrWhiteSpace(envLang))
                {
                    return envLang.Trim().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
                }

                var ui = System.Globalization.CultureInfo.CurrentUICulture;
                if (ui != null && !string.IsNullOrEmpty(ui.Name))
                {
                    return ui.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
                }
                var inst = System.Globalization.CultureInfo.InstalledUICulture;
                if (inst != null && !string.IsNullOrEmpty(inst.Name))
                {
                    return inst.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
            }
            return false;
        }

        public static void SetLanguageOverride(bool isChinese)
        {
            _hasCliOverride = true;
            _isChinese = isChinese;
        }

        public static void ApplyPreference(string pref, bool fromUserClick)
        {
            if (!fromUserClick && _hasCliOverride) return;
            string norm = NormalizePreference(pref);
            if (norm == "zh") _isChinese = true;
            else if (norm == "en") _isChinese = false;
            else _isChinese = DetectSystemChinese();
        }

        public static string T(string zh, string en)
        {
            return _isChinese ? zh : en;
        }
    }

    public enum HostClient
    {
        None,
        Antigravity,
        Codex,
        ClaudeCode,
        Copilot
    }

    public static class MockSandboxConfig
    {
        public static HostClient MockHost = HostClient.None;
        public static string MockDataPath = null;
        public static bool ForceShowOnboarding = false;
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

        [DataMember(Name = "resetAtIso")]
        public string ResetAtIso { get; set; }

        [DataMember(Name = "secondaryResetAtIso")]
        public string SecondaryResetAtIso { get; set; }

        [DataMember(Name = "secondaryLabel")]
        public string SecondaryLabel { get; set; }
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

        [DataMember(Name = "subscriptionExpiresAtIso")]
        public string SubscriptionExpiresAtIso { get; set; }

        [DataMember(Name = "subscriptionPlan")]
        public string SubscriptionPlan { get; set; }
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

        [DataMember(Name = "disabled")]
        public bool Disabled { get; set; }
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
        public string Sha256Url { get; set; }
        public string ReleasePageUrl { get; set; }
        public string ReleaseNotes { get; set; }
        public string Error { get; set; }
    }

    // 通过 GitHub Releases API 远程检查更新并执行安全原子自更新
    public static class UpdateChecker
    {
        public const string CurrentVersion = "3.3.0";
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/imgold2023-dot/quota-capsule/releases/latest";

        private static readonly DataContractJsonSerializer ReleaseSerializer =
            new DataContractJsonSerializer(typeof(GithubReleaseInfo));

        public static UpdateCheckResult CheckLatestRelease()
        {
            var res = new UpdateCheckResult { Ok = false };
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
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
                        res.Error = I18n.T("远程返回空响应", "Empty response from server");
                        return res;
                    }
                    var info = (GithubReleaseInfo)ReleaseSerializer.ReadObject(stream);
                    if (info == null || string.IsNullOrWhiteSpace(info.TagName))
                    {
                        res.Error = I18n.T("未解析到版本信息", "Failed to parse version info");
                        return res;
                    }

                    string latestVer = NormalizeVersionString(info.TagName);
                    string downloadUrl = null;
                    string sha256Url = null;
                    if (info.Assets != null)
                    {
                        foreach (var a in info.Assets)
                        {
                            if (a == null || string.IsNullOrEmpty(a.Name)) continue;
                            if (string.Equals(a.Name, "QuotaCapsule.exe", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadUrl = a.BrowserDownloadUrl;
                            }
                            else if (string.Equals(a.Name, "QuotaCapsule.exe.sha256", StringComparison.OrdinalIgnoreCase))
                            {
                                sha256Url = a.BrowserDownloadUrl;
                            }
                        }
                    }

                    res.Ok = true;
                    res.LatestVersion = latestVer;
                    res.DownloadUrl = downloadUrl;
                    res.Sha256Url = sha256Url;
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

        private const long MaxUpdateBinaryBytes = 16L * 1024L * 1024L;

        // 严格白名单校验更新下载链接（仅允许官方 GitHub Releases 仓库与 GitHub 资产 CDN，防劫持/开放重定向）
        public static bool IsTrustedDownloadUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return false;
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
            if (!uri.IsDefaultPort) return false;
            if (!string.IsNullOrEmpty(uri.UserInfo)) return false;

            string host = (uri.Host ?? "").ToLowerInvariant();
            string path = uri.AbsolutePath ?? "";
            if (path.IndexOf("..", StringComparison.Ordinal) >= 0) return false;

            if (host == "github.com")
            {
                return path.StartsWith("/imgold2023-dot/quota-capsule/releases/download/", StringComparison.OrdinalIgnoreCase);
            }
            if (host == "objects.githubusercontent.com" || host == "release-assets.githubusercontent.com")
            {
                return true;
            }
            return false;
        }

        public static string ParseExpectedSha256Hex(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return null;
            string trimmed = rawText.Trim();
            int end = 0;
            while (end < trimmed.Length && !char.IsWhiteSpace(trimmed[end])) end++;
            string token = trimmed.Substring(0, end).ToLowerInvariant();
            if (token.Length != 64) return null;
            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
                if (!isHex) return null;
            }
            return token;
        }

        public static string ComputeFileSha256Hex(string filePath)
        {
            using (var sha = SHA256.Create())
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        // 防批处理元字符命令注入（禁止 & | ^ % < > " ; ! 以及换行）
        public static bool IsSafeBatchPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            char[] forbidden = new char[] { '&', '|', '^', '%', '<', '>', '"', ';', '!', '\r', '\n' };
            return path.IndexOfAny(forbidden) < 0;
        }

        private static string FetchTrustedText(string url, int maxBytes)
        {
            if (!IsTrustedDownloadUrl(url)) return null;
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 10000;
            req.ReadWriteTimeout = 10000;
            req.UserAgent = "QuotaCapsule/" + CurrentVersion;
            req.AllowAutoRedirect = true;
            using (var resp = (HttpWebResponse)req.GetResponse())
            {
                if (resp.ResponseUri == null || !IsTrustedDownloadUrl(resp.ResponseUri.AbsoluteUri))
                {
                    return null;
                }
                using (var rs = resp.GetResponseStream())
                {
                    if (rs == null) return null;
                    byte[] buf = new byte[maxBytes];
                    int total = 0;
                    int read;
                    while (total < buf.Length && (read = rs.Read(buf, total, buf.Length - total)) > 0)
                    {
                        total += read;
                    }
                    return Encoding.UTF8.GetString(buf, 0, total);
                }
            }
        }

        public static string DownloadAndApplyUpdate(UpdateCheckResult update)
        {
            if (update == null || string.IsNullOrEmpty(update.DownloadUrl))
            {
                return I18n.T("当前版本发布页未包含可执行文件附件，请手动前往 GitHub 下载。", "Executable asset not found in release; please download manually from GitHub.");
            }
            if (!IsTrustedDownloadUrl(update.DownloadUrl))
            {
                return I18n.T("更新下载地址未通过安全白名单校验，已取消更新。", "Update URL failed security allowlist check; update aborted.");
            }

            string selfExe = Process.GetCurrentProcess().MainModule.FileName;
            string selfDir = System.IO.Path.GetDirectoryName(selfExe);
            string tempDir = System.IO.Path.GetTempPath();
            string stagedNewExe = System.IO.Path.Combine(selfDir, "QuotaCapsule.exe.new");
            string backupOldExe = selfExe + ".old";

            if (!IsSafeBatchPath(selfExe) || !IsSafeBatchPath(tempDir))
            {
                return I18n.T("当前安装路径包含不安全字符，为防注入已取消自动更新，请手动下载替换。", "Install path contains unsafe characters for auto-update; please update manually.");
            }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(update.DownloadUrl);
                req.Method = "GET";
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;
                req.UserAgent = "QuotaCapsule/" + CurrentVersion;
                req.AllowAutoRedirect = true;

                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if (resp.ResponseUri == null || !IsTrustedDownloadUrl(resp.ResponseUri.AbsoluteUri))
                    {
                        return I18n.T("更新重定向目标不在安全白名单内，已取消更新。", "Update redirect target is not trusted; update aborted.");
                    }
                    using (var rs = resp.GetResponseStream())
                    using (var fs = new FileStream(stagedNewExe, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        if (rs == null) return I18n.T("下载流为空", "Empty download stream");
                        byte[] buf = new byte[16384];
                        long totalBytes = 0;
                        int n;
                        while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                        {
                            totalBytes += n;
                            if (totalBytes > MaxUpdateBinaryBytes)
                            {
                                fs.Close();
                                try { File.Delete(stagedNewExe); } catch { }
                                return I18n.T("下载文件超过安全体积上限，已取消更新。", "Downloaded file exceeds safety size limit; update aborted.");
                            }
                            fs.Write(buf, 0, n);
                        }
                    }
                }

                // 校验下载文件完整性（非空且包含有效 Windows PE 头 "MZ"）
                var fi = new FileInfo(stagedNewExe);
                if (!fi.Exists || fi.Length < 16384)
                {
                    try { File.Delete(stagedNewExe); } catch { }
                    return I18n.T("下载的文件大小异常，已取消更新。", "Invalid file size; update aborted.");
                }
                using (var fs = new FileStream(stagedNewExe, FileMode.Open, FileAccess.Read))
                {
                    int b0 = fs.ReadByte();
                    int b1 = fs.ReadByte();
                    if (b0 != 'M' || b1 != 'Z')
                    {
                        fs.Close();
                        try { File.Delete(stagedNewExe); } catch { }
                        return I18n.T("下载的文件不是有效的 Windows 程序，已取消更新。", "Downloaded file is not a valid Windows executable; update aborted.");
                    }
                }

                // 若 Release 附带了 QuotaCapsule.exe.sha256，执行强制 SHA256 哈希比对
                if (!string.IsNullOrEmpty(update.Sha256Url))
                {
                    string rawSha = FetchTrustedText(update.Sha256Url, 1024);
                    string expectedSha = ParseExpectedSha256Hex(rawSha);
                    string actualSha = ComputeFileSha256Hex(stagedNewExe);
                    if (string.IsNullOrEmpty(expectedSha) || !string.Equals(expectedSha, actualSha, StringComparison.OrdinalIgnoreCase))
                    {
                        try { File.Delete(stagedNewExe); } catch { }
                        return I18n.T("下载文件 SHA256 校验未通过，已自动拦截并取消更新。", "SHA256 integrity check failed; update aborted.");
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
                return I18n.T("下载更新失败：", "Update download failed: ") + ex.Message;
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

        [DataMember(Name = "dockEdge")]
        public string DockEdgeName { get; set; }

        [DataMember(Name = "codexDockEdge")]
        public string CodexDockEdgeName { get; set; }

        [DataMember(Name = "claudeOffsetFromRight")]
        public double ClaudeOffsetFromRight { get; set; }

        [DataMember(Name = "claudeOffsetFromTop")]
        public double ClaudeOffsetFromTop { get; set; }

        [DataMember(Name = "hasClaudeOffset")]
        public bool HasClaudeOffset { get; set; }

        [DataMember(Name = "claudeDockEdge")]
        public string ClaudeDockEdgeName { get; set; }

        [DataMember(Name = "copilotOffsetFromRight")]
        public double CopilotOffsetFromRight { get; set; }

        [DataMember(Name = "copilotOffsetFromTop")]
        public double CopilotOffsetFromTop { get; set; }

        [DataMember(Name = "hasCopilotOffset")]
        public bool HasCopilotOffset { get; set; }

        [DataMember(Name = "copilotDockEdge")]
        public string CopilotDockEdgeName { get; set; }

        [DataMember(Name = "forceMicroMode")]
        public bool ForceMicroMode { get; set; }

        [DataMember(Name = "hasSeenOnboarding")]
        public bool HasSeenOnboarding { get; set; }

        [DataMember(Name = "languagePreference")]
        public string LanguagePreference { get; set; }

        [DataMember(Name = "manualSubscriptions")]
        public List<ManualSubscriptionEntry> ManualSubscriptions { get; set; }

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
                VisualStyle = "ghost",
                DockEdgeName = "Top",
                CodexDockEdgeName = "Top"
            };
        }
    }

    [DataContract]
    public class ManualSubscriptionEntry
    {
        [DataMember(Name = "client")]
        public string Client { get; set; }

        [DataMember(Name = "expiryDate")]
        public string ExpiryDate { get; set; }

        [DataMember(Name = "monthlyAutoRoll")]
        public bool MonthlyAutoRoll { get; set; }
    }

    public sealed class SubscriptionExpiryInfo
    {
        public HostClient Client { get; set; }
        public bool HasExpiry { get; set; }
        public int DaysRemaining { get; set; }
        public DateTime TargetDateLocal { get; set; }
        public bool IsManual { get; set; }
        public bool MonthlyAutoRoll { get; set; }
        public string PlanName { get; set; }
        public string Severity { get; set; }
        public bool ShowCapsuleBadge { get; set; }
        public string DetailText { get; set; }
        public string BadgeText { get; set; }
    }

    public static class SubscriptionExpiryService
    {
        public static string ClientToKey(HostClient client)
        {
            if (client == HostClient.Codex) return "codex";
            if (client == HostClient.Copilot) return "copilot";
            if (client == HostClient.ClaudeCode) return "claudecode";
            return "antigravity";
        }

        public static string GetClientShortTitle(HostClient client)
        {
            if (client == HostClient.Codex) return "Codex";
            if (client == HostClient.Copilot) return "Copilot";
            if (client == HostClient.ClaudeCode) return "Claude Code";
            return "Antigravity";
        }

        public static ManualSubscriptionEntry GetManualEntry(CapsulePrefs prefs, HostClient client)
        {
            if (prefs == null || prefs.ManualSubscriptions == null) return null;
            string key = ClientToKey(client);
            for (int i = 0; i < prefs.ManualSubscriptions.Count; i++)
            {
                ManualSubscriptionEntry e = prefs.ManualSubscriptions[i];
                if (e != null && string.Equals(e.Client, key, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(e.ExpiryDate))
                {
                    return e;
                }
            }
            return null;
        }

        public static void SetManualEntry(CapsulePrefs prefs, HostClient client, DateTime dateLocal, bool monthlyAutoRoll)
        {
            if (prefs == null) return;
            if (prefs.ManualSubscriptions == null)
            {
                prefs.ManualSubscriptions = new List<ManualSubscriptionEntry>();
            }
            string key = ClientToKey(client);
            string formatted = dateLocal.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            for (int i = 0; i < prefs.ManualSubscriptions.Count; i++)
            {
                ManualSubscriptionEntry existing = prefs.ManualSubscriptions[i];
                if (existing != null && string.Equals(existing.Client, key, StringComparison.OrdinalIgnoreCase))
                {
                    existing.ExpiryDate = formatted;
                    existing.MonthlyAutoRoll = monthlyAutoRoll;
                    return;
                }
            }
            prefs.ManualSubscriptions.Add(new ManualSubscriptionEntry
            {
                Client = key,
                ExpiryDate = formatted,
                MonthlyAutoRoll = monthlyAutoRoll
            });
        }

        public static bool RemoveManualEntry(CapsulePrefs prefs, HostClient client)
        {
            if (prefs == null || prefs.ManualSubscriptions == null) return false;
            string key = ClientToKey(client);
            bool removed = false;
            for (int i = prefs.ManualSubscriptions.Count - 1; i >= 0; i--)
            {
                ManualSubscriptionEntry e = prefs.ManualSubscriptions[i];
                if (e != null && string.Equals(e.Client, key, StringComparison.OrdinalIgnoreCase))
                {
                    prefs.ManualSubscriptions.RemoveAt(i);
                    removed = true;
                }
            }
            return removed;
        }

        // 按月自动顺延：保留初始锚定日（如 31 号），遇到短月自动对齐当月最后一天，下个长月恢复 31 号
        public static DateTime RollForwardMonthly(DateTime anchorDate, DateTime todayLocal)
        {
            DateTime anchor = anchorDate.Date;
            DateTime today = todayLocal.Date;
            if (anchor >= today) return anchor;

            int anchorDay = anchor.Day;
            int totalMonths = (today.Year - anchor.Year) * 12 + (today.Month - anchor.Month);
            if (totalMonths < 0) totalMonths = 0;

            for (int step = totalMonths; step <= totalMonths + 24; step++)
            {
                if (step <= 0) continue;
                DateTime ym = new DateTime(anchor.Year, anchor.Month, 1).AddMonths(step);
                int dim = DateTime.DaysInMonth(ym.Year, ym.Month);
                DateTime candidate = new DateTime(ym.Year, ym.Month, Math.Min(anchorDay, dim));
                if (candidate >= today) return candidate;
            }
            return anchor;
        }

        public static string FormatRemainingDaysText(int daysRemaining)
        {
            if (daysRemaining > 0)
            {
                return I18n.IsChinese
                    ? ("剩 " + daysRemaining + " 天到期")
                    : ("Expires in " + daysRemaining + "d");
            }
            if (daysRemaining == 0)
            {
                return I18n.T("今日到期", "Expires today");
            }
            int overdue = -daysRemaining;
            return I18n.IsChinese
                ? ("已过期 " + overdue + " 天")
                : ("Expired " + overdue + "d ago");
        }

        public static string FormatBadgeText(int daysRemaining)
        {
            if (daysRemaining > 0)
            {
                return I18n.IsChinese
                    ? ("剩" + daysRemaining + "天")
                    : (daysRemaining + "d left");
            }
            if (daysRemaining == 0)
            {
                return I18n.T("今日到期", "Due today");
            }
            return I18n.T("已到期", "Expired");
        }

        public static SubscriptionExpiryInfo Evaluate(HostClient client, QuotaSnapshot snap, CapsulePrefs prefs, DateTime nowLocal)
        {
            DateTime today = nowLocal.Date;
            string plan = snap != null ? snap.SubscriptionPlan : null;

            // 1. 优先读取用户手动配置的订阅到期日
            ManualSubscriptionEntry manual = GetManualEntry(prefs, client);
            DateTime manualDate;
            if (manual != null && TryParseLocalCalendarDate(manual.ExpiryDate, out manualDate))
            {
                DateTime effective = manual.MonthlyAutoRoll ? RollForwardMonthly(manualDate, today) : manualDate.Date;
                return BuildInfo(client, effective, today, true, manual.MonthlyAutoRoll, plan);
            }

            // 2. 回退到客户端官方自动读取的订阅到期时间
            string autoIso = snap != null ? snap.SubscriptionExpiresAtIso : null;
            if (string.IsNullOrWhiteSpace(autoIso) && client == HostClient.Codex && MockSandboxConfig.MockHost != HostClient.Codex)
            {
                string cxIso;
                string cxPlan;
                if (TryReadLocalCodexSubscription(out cxIso, out cxPlan))
                {
                    autoIso = cxIso;
                    if (string.IsNullOrWhiteSpace(plan)) plan = cxPlan;
                }
            }

            DateTime autoLocalDate;
            if (!string.IsNullOrWhiteSpace(autoIso) && TryParseAutoTimestampToLocalDate(autoIso, out autoLocalDate))
            {
                return BuildInfo(client, autoLocalDate, today, false, false, plan);
            }

            return new SubscriptionExpiryInfo
            {
                Client = client,
                HasExpiry = false,
                PlanName = plan,
                Severity = "none",
                ShowCapsuleBadge = false,
                DetailText = "",
                BadgeText = ""
            };
        }

        private static SubscriptionExpiryInfo BuildInfo(
            HostClient client,
            DateTime targetLocalDate,
            DateTime todayLocal,
            bool isManual,
            bool monthlyAutoRoll,
            string planName)
        {
            int days = (targetLocalDate.Date - todayLocal.Date).Days;
            string sev = days <= 0 ? "critical" : (days <= 3 ? "warning" : "normal");
            bool showBadge = days <= 3 && days >= -3;
            return new SubscriptionExpiryInfo
            {
                Client = client,
                HasExpiry = true,
                DaysRemaining = days,
                TargetDateLocal = targetLocalDate.Date,
                IsManual = isManual,
                MonthlyAutoRoll = monthlyAutoRoll,
                PlanName = planName,
                Severity = sev,
                ShowCapsuleBadge = showBadge,
                DetailText = FormatRemainingDaysText(days),
                BadgeText = showBadge ? FormatBadgeText(days) : ""
            };
        }

        public static bool TryParseLocalCalendarDate(string raw, out DateTime dateLocal)
        {
            dateLocal = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            DateTime parsed;
            if (DateTime.TryParseExact(
                raw.Trim(),
                new string[] { "yyyy-MM-dd", "yyyy/MM/dd", "yyyy.MM.dd", "yyyy-M-d", "yyyy/M/d" },
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out parsed))
            {
                dateLocal = parsed.Date;
                return true;
            }
            return false;
        }

        public static bool TryParseAutoTimestampToLocalDate(string isoOrDate, out DateTime dateLocal)
        {
            dateLocal = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(isoOrDate)) return false;
            string trimmed = isoOrDate.Trim();
            if (trimmed.Length <= 10 && TryParseLocalCalendarDate(trimmed, out dateLocal))
            {
                return true;
            }
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(trimmed, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out dto))
            {
                dateLocal = dto.ToLocalTime().Date;
                return true;
            }
            return false;
        }

        public static bool TryReadLocalCodexSubscription(out string expiresAtIso, out string planName)
        {
            expiresAtIso = null;
            planName = null;
            try
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string authPath = System.IO.Path.Combine(profile, ".codex", "auth.json");
                if (!File.Exists(authPath)) return false;
                string raw = File.ReadAllText(authPath, Encoding.UTF8);
                return ParseCodexAuthJsonSubscription(raw, out expiresAtIso, out planName);
            }
            catch
            {
                return false;
            }
        }

        public static bool ParseCodexAuthJsonSubscription(string rawAuthJson, out string expiresAtIso, out string planName)
        {
            expiresAtIso = null;
            planName = null;
            if (string.IsNullOrWhiteSpace(rawAuthJson)) return false;

            string tokensBlock = ClaudeCodeLiveClient.ExtractJsonObjectBlock(rawAuthJson, "tokens");
            string scope = string.IsNullOrEmpty(tokensBlock) ? rawAuthJson : tokensBlock;

            string[] tokenKeys = new string[] { "id_token", "access_token" };
            for (int i = 0; i < tokenKeys.Length; i++)
            {
                string jwt = ClaudeCodeLiveClient.ExtractJsonStringValue(scope, tokenKeys[i]);
                if (string.IsNullOrEmpty(jwt)) continue;
                string payloadJson = DecodeJwtPayloadUtf8(jwt);
                if (string.IsNullOrEmpty(payloadJson)) continue;

                string authClaimBlock = ClaudeCodeLiveClient.ExtractJsonObjectBlock(payloadJson, "https://api.openai.com/auth");
                if (string.IsNullOrEmpty(authClaimBlock)) continue;

                string rawPlan = ClaudeCodeLiveClient.ExtractJsonStringValue(authClaimBlock, "chatgpt_plan_type");
                if (!string.IsNullOrWhiteSpace(rawPlan) && string.IsNullOrEmpty(planName))
                {
                    planName = NormalizePlanLabel(rawPlan);
                }

                string rawUntil = ClaudeCodeLiveClient.ExtractJsonStringValue(authClaimBlock, "chatgpt_subscription_active_until");
                if (!string.IsNullOrWhiteSpace(rawUntil) && string.IsNullOrEmpty(expiresAtIso))
                {
                    expiresAtIso = rawUntil.Trim();
                }

                if (!string.IsNullOrEmpty(expiresAtIso)) return true;
            }
            return !string.IsNullOrEmpty(expiresAtIso) || !string.IsNullOrEmpty(planName);
        }

        public static string DecodeJwtPayloadUtf8(string jwt)
        {
            if (string.IsNullOrWhiteSpace(jwt)) return null;
            string[] parts = jwt.Trim().Split('.');
            if (parts.Length < 2 || string.IsNullOrEmpty(parts[1])) return null;
            try
            {
                string b64 = parts[1].Replace('-', '+').Replace('_', '/');
                int mod = b64.Length % 4;
                if (mod == 2) b64 += "==";
                else if (mod == 3) b64 += "=";
                else if (mod == 1) return null;
                byte[] bytes = Convert.FromBase64String(b64);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return null;
            }
        }

        public static string NormalizePlanLabel(string rawPlan)
        {
            if (string.IsNullOrWhiteSpace(rawPlan)) return null;
            string p = rawPlan.Trim().ToLowerInvariant();
            if (p == "pro") return "Pro";
            if (p == "plus") return "Plus";
            if (p == "team") return "Team";
            if (p == "enterprise") return "Enterprise";
            if (p == "max" || p.Contains("max")) return "Max";
            if (p == "free" || p.Contains("free")) return "Free";
            if (p == "individual") return "Pro";
            if (p == "business") return "Business";
            return char.ToUpperInvariant(rawPlan.Trim()[0]) + rawPlan.Trim().Substring(1);
        }

        public static string TryReadLocalClaudePlan()
        {
            try
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string credPath = System.IO.Path.Combine(profile, ".claude", ".credentials.json");
                if (!File.Exists(credPath)) return null;
                string raw = File.ReadAllText(credPath, Encoding.UTF8);
                string subType = ClaudeCodeLiveClient.ExtractJsonStringValue(raw, "subscriptionType");
                return NormalizePlanLabel(subType);
            }
            catch
            {
                return null;
            }
        }
    }

    internal static class NativeMethods
    {
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);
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

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        public static string ReadWindowTitle(IntPtr hWnd)
        {
            try
            {
                var sb = new StringBuilder(256);
                int len = GetWindowText(hWnd, sb, sb.Capacity);
                return len > 0 ? sb.ToString() : "";
            }
            catch
            {
                return "";
            }
        }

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

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        public const uint PW_RENDERFULLCONTENT = 0x00000002;

        [DllImport("gdi32.dll")]
        public static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        [DllImport("gdi32.dll")]
        public static extern int GetDIBits(IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines, byte[] lpvBits, ref BITMAPINFO lpbi, uint uUsage);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteDC(IntPtr hdc);

        public const int SRCCOPY = 0x00CC0020;

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        public sealed class HeaderScanResult
        {
            public Color BgColor;
            public bool IsDark;
            public int ColStepPx;
            public int WidthPx;
            public bool[] OccupiedCols;
            public bool IsCleanHostCapture;
        }

        // 纯净透视扫描宿主窗口水平条带：通过 PrintWindow(PW_RENDERFULLCONTENT) 直接抓取宿主自身画面，
        // 完全不包含置顶的 QuotaCapsule 自身，彻底消除“胶囊正下方肚子里的图标看不见”的盲区！
        public static HeaderScanResult ScanHostHeaderClean(IntPtr hostHwnd, RECT windowRectPx, int bandTopScreenPx, int bandHeightPx, int colStepPx)
        {
            int width = windowRectPx.Right - windowRectPx.Left;
            int winHeight = windowRectPx.Bottom - windowRectPx.Top;
            int bandHeight = Math.Max(16, Math.Min(140, bandHeightPx));
            if (hostHwnd == IntPtr.Zero || width < 260 || winHeight < 80)
            {
                return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);
            }

            int relTop = Math.Max(0, Math.Min(winHeight - bandHeight, bandTopScreenPx - windowRectPx.Top));
            IntPtr screenDc = GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);

            IntPtr fullDc = IntPtr.Zero;
            IntPtr fullBmp = IntPtr.Zero;
            IntPtr oldFull = IntPtr.Zero;
            IntPtr stripDc = IntPtr.Zero;
            IntPtr stripBmp = IntPtr.Zero;
            IntPtr oldStrip = IntPtr.Zero;
            try
            {
                fullDc = CreateCompatibleDC(screenDc);
                fullBmp = CreateCompatibleBitmap(screenDc, width, winHeight);
                if (fullDc == IntPtr.Zero || fullBmp == IntPtr.Zero)
                    return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);
                oldFull = SelectObject(fullDc, fullBmp);

                if (!PrintWindow(hostHwnd, fullDc, PW_RENDERFULLCONTENT))
                {
                    return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);
                }

                // 仅裁切出需要的水平小条带做 GetDIBits（仅 ~150KB，避免拷贝整张 4K 画面）
                stripDc = CreateCompatibleDC(screenDc);
                stripBmp = CreateCompatibleBitmap(screenDc, width, bandHeight);
                if (stripDc == IntPtr.Zero || stripBmp == IntPtr.Zero)
                    return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);
                oldStrip = SelectObject(stripDc, stripBmp);
                BitBlt(stripDc, 0, 0, width, bandHeight, fullDc, 0, relTop, SRCCOPY);

                var bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = width;
                bmi.bmiHeader.biHeight = -bandHeight;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;

                byte[] pixels = new byte[width * bandHeight * 4];
                int lines = GetDIBits(stripDc, stripBmp, 0, (uint)bandHeight, pixels, ref bmi, 0);
                if (lines <= 0) return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);

                // 验证 PrintWindow 是否返回有效内容（防止极少数驱动返回全零黑帧）
                bool hasNonZero = false;
                for (int i = 0; i < pixels.Length; i += 32)
                {
                    if (pixels[i] != 0 || pixels[i + 1] != 0 || pixels[i + 2] != 0)
                    {
                        hasNonZero = true;
                        break;
                    }
                }
                if (!hasNonZero)
                {
                    return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);
                }

                var res = AnalyzeHorizontalPixels(pixels, width, bandHeight, colStepPx);
                if (res != null) res.IsCleanHostCapture = true;
                return res;
            }
            catch
            {
                return ScanHeaderBar(windowRectPx, bandTopScreenPx, bandHeightPx, colStepPx);
            }
            finally
            {
                if (oldStrip != IntPtr.Zero && stripDc != IntPtr.Zero) SelectObject(stripDc, oldStrip);
                if (stripBmp != IntPtr.Zero) DeleteObject(stripBmp);
                if (stripDc != IntPtr.Zero) DeleteDC(stripDc);
                if (oldFull != IntPtr.Zero && fullDc != IntPtr.Zero) SelectObject(fullDc, oldFull);
                if (fullBmp != IntPtr.Zero) DeleteObject(fullBmp);
                if (fullDc != IntPtr.Zero) DeleteDC(fullDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static HeaderScanResult AnalyzeHorizontalPixels(byte[] pixels, int width, int bandHeight, int colStepPx)
        {
            var hist = new Dictionary<int, int>();
            int bestBucket = 0;
            int bestCount = -1;
            int stride = width * 4;
            for (int y = 0; y < bandHeight; y += 2)
            {
                int rowOff = y * stride;
                for (int x = 40; x < width - 140; x += 4)
                {
                    int off = rowOff + x * 4;
                    int b = pixels[off] >> 3;
                    int g = pixels[off + 1] >> 3;
                    int r = pixels[off + 2] >> 3;
                    int key = (r << 10) | (g << 5) | b;
                    int cnt;
                    hist.TryGetValue(key, out cnt);
                    cnt++;
                    hist[key] = cnt;
                    if (cnt > bestCount)
                    {
                        bestCount = cnt;
                        bestBucket = key;
                    }
                }
            }

            byte bgR = (byte)(((bestBucket >> 10) & 31) * 8 + 4);
            byte bgG = (byte)(((bestBucket >> 5) & 31) * 8 + 4);
            byte bgB = (byte)((bestBucket & 31) * 8 + 4);

            int colCount = (width + colStepPx - 1) / colStepPx;
            bool[] occupied = new bool[colCount];
            for (int c = 0; c < colCount; c++)
            {
                int xStart = c * colStepPx;
                int xEnd = Math.Min(width - 1, xStart + colStepPx);
                int edgePixels = 0;
                for (int y = 0; y < bandHeight - 1; y++)
                {
                    int rowOff = y * stride;
                    int nextRowOff = (y + 1) * stride;
                    for (int x = xStart; x < xEnd; x++)
                    {
                        int off = rowOff + x * 4;
                        int offR = off + 4;
                        int offD = nextRowOff + x * 4;
                        int gx = Math.Max(Math.Abs(pixels[off] - pixels[offR]),
                                 Math.Max(Math.Abs(pixels[off + 1] - pixels[offR + 1]),
                                          Math.Abs(pixels[off + 2] - pixels[offR + 2])));
                        int gy = Math.Max(Math.Abs(pixels[off] - pixels[offD]),
                                 Math.Max(Math.Abs(pixels[off + 1] - pixels[offD + 1]),
                                          Math.Abs(pixels[off + 2] - pixels[offD + 2])));
                        if (gx > 22 || gy > 22)
                        {
                            edgePixels++;
                            if (edgePixels >= 2) break;
                        }
                    }
                    if (edgePixels >= 2) break;
                }
                occupied[c] = edgePixels >= 2;
            }

            double lum = 0.299 * bgR + 0.587 * bgG + 0.114 * bgB;
            return new HeaderScanResult
            {
                BgColor = Color.FromRgb(bgR, bgG, bgB),
                IsDark = lum < 138.0,
                ColStepPx = colStepPx,
                WidthPx = width,
                OccupiedCols = occupied,
                IsCleanHostCapture = false
            };
        }

        // 高速单次 BitBlt 扫描目标窗口水平像素带（耗时 < 1ms），用局部像素梯度识别文字/图标占用
        public static HeaderScanResult ScanHeaderBar(RECT windowRectPx, int bandTopScreenPx, int bandHeightPx, int colStepPx)
        {
            int width = windowRectPx.Right - windowRectPx.Left;
            int bandHeight = Math.Max(16, Math.Min(140, bandHeightPx));
            if (width < 260) return null;

            IntPtr screenDc = GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) return null;
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBmp = IntPtr.Zero;
            IntPtr oldObj = IntPtr.Zero;
            try
            {
                memDc = CreateCompatibleDC(screenDc);
                if (memDc == IntPtr.Zero) return null;
                hBmp = CreateCompatibleBitmap(screenDc, width, bandHeight);
                if (hBmp == IntPtr.Zero) return null;
                oldObj = SelectObject(memDc, hBmp);

                int scanY = Math.Max(0, bandTopScreenPx);
                if (!BitBlt(memDc, 0, 0, width, bandHeight, screenDc, windowRectPx.Left, scanY, SRCCOPY))
                {
                    return null;
                }

                var bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = width;
                bmi.bmiHeader.biHeight = -bandHeight; // top-down
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0; // BI_RGB

                byte[] pixels = new byte[width * bandHeight * 4];
                int lines = GetDIBits(memDc, hBmp, 0, (uint)bandHeight, pixels, ref bmi, 0);
                if (lines <= 0) return null;

                // 量化分桶统计众数 RGB，精准得出顶栏纯底色（避开少量文字和彩色图标）
                var hist = new Dictionary<int, int>();
                int bestBucket = 0;
                int bestCount = -1;
                int stride = width * 4;
                for (int y = 0; y < bandHeight; y += 2)
                {
                    int rowOff = y * stride;
                    for (int x = 40; x < width - 140; x += 4)
                    {
                        int off = rowOff + x * 4;
                        int b = pixels[off] >> 3;
                        int g = pixels[off + 1] >> 3;
                        int r = pixels[off + 2] >> 3;
                        int key = (r << 10) | (g << 5) | b;
                        int cnt;
                        hist.TryGetValue(key, out cnt);
                        cnt++;
                        hist[key] = cnt;
                        if (cnt > bestCount)
                        {
                            bestCount = cnt;
                            bestBucket = key;
                        }
                    }
                }

                byte bgR = (byte)(((bestBucket >> 10) & 31) * 8 + 4);
                byte bgG = (byte)(((bestBucket >> 5) & 31) * 8 + 4);
                byte bgB = (byte)((bestBucket & 31) * 8 + 4);

                int colCount = (width + colStepPx - 1) / colStepPx;
                bool[] occupied = new bool[colCount];
                for (int c = 0; c < colCount; c++)
                {
                    int xStart = c * colStepPx;
                    int xEnd = Math.Min(width - 1, xStart + colStepPx);
                    int edgePixels = 0;
                    // 局部像素梯度检测：任何纯色区（无论纯黑主区还是深灰侧边栏）梯度均为 0，绝不误判；
                    // 而文字、图标、⋮ 三点、边框的相邻像素必然产生显著边缘跳变，100% 精准捕捉！
                    for (int y = 0; y < bandHeight - 1; y++)
                    {
                        int rowOff = y * stride;
                        int nextRowOff = (y + 1) * stride;
                        for (int x = xStart; x < xEnd; x++)
                        {
                            int off = rowOff + x * 4;
                            int offR = off + 4;
                            int offD = nextRowOff + x * 4;
                            int gx = Math.Max(Math.Abs(pixels[off] - pixels[offR]),
                                     Math.Max(Math.Abs(pixels[off + 1] - pixels[offR + 1]),
                                              Math.Abs(pixels[off + 2] - pixels[offR + 2])));
                            int gy = Math.Max(Math.Abs(pixels[off] - pixels[offD]),
                                     Math.Max(Math.Abs(pixels[off + 1] - pixels[offD + 1]),
                                              Math.Abs(pixels[off + 2] - pixels[offD + 2])));
                            if (gx > 24 || gy > 24)
                            {
                                edgePixels++;
                                if (edgePixels >= 2) break;
                            }
                        }
                        if (edgePixels >= 2) break;
                    }
                    occupied[c] = edgePixels >= 2;
                }

                double lum = 0.299 * bgR + 0.587 * bgG + 0.114 * bgB;
                return new HeaderScanResult
                {
                    BgColor = Color.FromRgb(bgR, bgG, bgB),
                    IsDark = lum < 138.0,
                    ColStepPx = colStepPx,
                    WidthPx = width,
                    OccupiedCols = occupied
                };
            }
            catch
            {
                return null;
            }
            finally
            {
                if (oldObj != IntPtr.Zero && memDc != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        public sealed class VerticalScanResult
        {
            public Color BgColor;
            public bool IsDark;
            public int RowStepPx;
            public int HeightPx;
            public bool[] OccupiedRows;
        }

        // 高速单次 BitBlt 扫描竖屏胶囊所在列的垂直像素带，用于左右侧竖排模式的上下自动避让
        public static VerticalScanResult ScanVerticalStrip(RECT windowRectPx, int stripLeftScreenPx, int stripWidthPx, int rowStepPx)
        {
            int height = windowRectPx.Bottom - windowRectPx.Top;
            int w = Math.Max(16, Math.Min(180, stripWidthPx));
            if (height < 220) return null;

            IntPtr screenDc = GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) return null;
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBmp = IntPtr.Zero;
            IntPtr oldObj = IntPtr.Zero;
            try
            {
                memDc = CreateCompatibleDC(screenDc);
                if (memDc == IntPtr.Zero) return null;
                hBmp = CreateCompatibleBitmap(screenDc, w, height);
                if (hBmp == IntPtr.Zero) return null;
                oldObj = SelectObject(memDc, hBmp);

                int scanX = Math.Max(0, stripLeftScreenPx);
                if (!BitBlt(memDc, 0, 0, w, height, screenDc, scanX, windowRectPx.Top, SRCCOPY))
                {
                    return null;
                }

                var bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = w;
                bmi.bmiHeader.biHeight = -height;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;

                byte[] pixels = new byte[w * height * 4];
                int lines = GetDIBits(memDc, hBmp, 0, (uint)height, pixels, ref bmi, 0);
                if (lines <= 0) return null;

                var hist = new Dictionary<int, int>();
                int bestBucket = 0;
                int bestCount = -1;
                int stride = w * 4;
                for (int y = 40; y < height - 40; y += 4)
                {
                    int rowOff = y * stride;
                    for (int x = 0; x < w; x += 4)
                    {
                        int off = rowOff + x * 4;
                        int b = pixels[off] >> 3;
                        int g = pixels[off + 1] >> 3;
                        int r = pixels[off + 2] >> 3;
                        int key = (r << 10) | (g << 5) | b;
                        int cnt;
                        hist.TryGetValue(key, out cnt);
                        cnt++;
                        hist[key] = cnt;
                        if (cnt > bestCount)
                        {
                            bestCount = cnt;
                            bestBucket = key;
                        }
                    }
                }

                byte bgR = (byte)(((bestBucket >> 10) & 31) * 8 + 4);
                byte bgG = (byte)(((bestBucket >> 5) & 31) * 8 + 4);
                byte bgB = (byte)((bestBucket & 31) * 8 + 4);

                int rowCount = (height + rowStepPx - 1) / rowStepPx;
                bool[] occupied = new bool[rowCount];
                for (int rIdx = 0; rIdx < rowCount; rIdx++)
                {
                    int yStart = rIdx * rowStepPx;
                    int yEnd = Math.Min(height - 1, yStart + rowStepPx);
                    int edgePixels = 0;
                    for (int y = yStart; y < yEnd; y++)
                    {
                        int rowOff = y * stride;
                        int nextRowOff = (y + 1) * stride;
                        for (int x = 0; x < w - 1; x += 2)
                        {
                            int off = rowOff + x * 4;
                            int offR = off + 4;
                            int offD = nextRowOff + x * 4;
                            int gx = Math.Max(Math.Abs(pixels[off] - pixels[offR]),
                                     Math.Max(Math.Abs(pixels[off + 1] - pixels[offR + 1]),
                                              Math.Abs(pixels[off + 2] - pixels[offR + 2])));
                            int gy = Math.Max(Math.Abs(pixels[off] - pixels[offD]),
                                     Math.Max(Math.Abs(pixels[off + 1] - pixels[offD + 1]),
                                              Math.Abs(pixels[off + 2] - pixels[offD + 2])));
                            if (gx > 24 || gy > 24)
                            {
                                edgePixels++;
                                if (edgePixels >= 2) break;
                            }
                        }
                        if (edgePixels >= 2) break;
                    }
                    occupied[rIdx] = edgePixels >= 2;
                }

                double lum = 0.299 * bgR + 0.587 * bgG + 0.114 * bgB;
                return new VerticalScanResult
                {
                    BgColor = Color.FromRgb(bgR, bgG, bgB),
                    IsDark = lum < 138.0,
                    RowStepPx = rowStepPx,
                    HeightPx = height,
                    OccupiedRows = occupied
                };
            }
            catch
            {
                return null;
            }
            finally
            {
                if (oldObj != IntPtr.Zero && memDc != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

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
                empty.Error = I18n.T("未找到官方 agy CLI", "Official agy CLI not found");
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
                    WindowStyle = ProcessWindowStyle.Hidden,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                // 规避 agy.exe 后台 --bg-updater 每 15 分钟派发无 CREATE_NO_WINDOW 的 --version 孙进程导致黑框闪现（google-antigravity/antigravity-cli#1866）
                psi.EnvironmentVariables["AGY_CLI_DISABLE_AUTO_UPDATE"] = "true";

                proc = Process.Start(psi);
                if (proc == null)
                {
                    empty.Error = I18n.T("无法启动 agy", "Failed to start agy");
                    return empty;
                }

                var outTask = proc.StandardOutput.ReadToEndAsync();
                var errTask = proc.StandardError.ReadToEndAsync();

                if (!proc.WaitForExit(20000))
                {
                    try { proc.Kill(); } catch { }
                    empty.Error = I18n.T("agy 同步超时", "agy sync timed out");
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
            return I18n.T("agy 返回错误 (", "agy returned error (") + exitCode + ")";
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
                snap.Error = I18n.T("未解析到 JSON 输出", "Failed to parse JSON output");
                return snap;
            }

            string json = rawOutput.Substring(jsonStart, jsonEnd - jsonStart + 1);
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var parsed = (AgyUsageResponse)AgySerializer.ReadObject(ms);
                if (parsed == null || parsed.Command == null || parsed.Command.Data == null || parsed.Command.Data.Groups == null)
                {
                    snap.Error = I18n.T("agy 返回结构为空", "Empty agy response payload");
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

                    bool hasFiveHour = fiveHour != null;
                    bool hasWeekly = weekly != null;
                    int fiveHourPct = hasFiveHour ? ClampPercent(fiveHour.RemainingFraction) : 100;
                    int weeklyPct = hasWeekly ? ClampPercent(weekly.RemainingFraction) : 100;

                    // 木桶短板原则：5h 与周池为 AND 约束，只要周池已耗尽、5h 被禁用或周池剩余低于 5h，
                    // 真实可用上限由周池决定，必须以周池作为主显示与主重置倒计时，避免 5h=100% 误导用户
                    bool weeklyIsBottleneck = hasWeekly && (!hasFiveHour || fiveHour.Disabled || weeklyPct <= 0 || weeklyPct < fiveHourPct);

                    AgyUsageBucket primary;
                    int primaryPct;
                    string secondaryNote = null;
                    string secondaryLabel = null;
                    string secondaryResetAtIso = null;

                    if (weeklyIsBottleneck)
                    {
                        primary = weekly;
                        primaryPct = weeklyPct;
                        secondaryNote = I18n.T("周限", "Wk");
                        if (hasFiveHour && !fiveHour.Disabled)
                        {
                            secondaryLabel = I18n.T("5h 池剩余 " + fiveHourPct + "%", "5h pool " + fiveHourPct + "%");
                            secondaryResetAtIso = fiveHour.ResetTime;
                        }
                        else if (hasFiveHour && fiveHour.Disabled)
                        {
                            secondaryLabel = I18n.T("周额度已耗尽 · 5h 窗口暂不适用", "Weekly limit reached · 5h paused");
                        }
                    }
                    else
                    {
                        primary = fiveHour ?? weekly ?? group.Buckets[0];
                        primaryPct = ClampPercent(primary.RemainingFraction);
                        if (hasFiveHour && hasWeekly)
                        {
                            if (weeklyPct < 100)
                            {
                                secondaryNote = "/" + weeklyPct + "%";
                            }
                            secondaryResetAtIso = weekly.ResetTime;
                        }
                    }

                    int effectiveMin = primaryPct;
                    if (hasWeekly && weeklyPct < effectiveMin) effectiveMin = weeklyPct;
                    if (hasFiveHour && !fiveHour.Disabled && fiveHourPct < effectiveMin) effectiveMin = fiveHourPct;

                    string status = effectiveMin >= 50 ? "healthy" : (effectiveMin >= 20 ? "warning" : "critical");
                    string shortName = ShortenGroupName(group.Name);

                    snap.Pools.Add(new QuotaPool
                    {
                        Id = primary.Id ?? shortName.ToLowerInvariant(),
                        Name = shortName,
                        Subtitle = group.Description,
                        RemainingPercent = primaryPct,
                        SecondaryNote = secondaryNote,
                        SecondaryLabel = secondaryLabel,
                        Status = status,
                        ResetAtIso = primary.ResetTime,
                        SecondaryResetAtIso = secondaryResetAtIso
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
                    return new QuotaSnapshot { Ok = false, FetchedAt = DateTime.UtcNow.ToString("o"), Pools = new List<QuotaPool>(), Error = I18n.T("已关闭", "Closed") };
                }

                try
                {
                    if (!EnsureConnected())
                    {
                        return new QuotaSnapshot { Ok = false, FetchedAt = DateTime.UtcNow.ToString("o"), Pools = new List<QuotaPool>(), Error = I18n.T("未找到 Codex CLI", "Codex CLI not found") };
                    }

                    int reqId = ++_nextId;
                    string req = "{\"jsonrpc\":\"2.0\",\"id\":" + reqId + ",\"method\":\"account/rateLimits/read\",\"params\":{}}";
                    _proc.StandardInput.WriteLine(req);
                    _proc.StandardInput.Flush();

                    string respLine = ReadResponseForId(reqId, timeoutMs: 20000);
                    if (string.IsNullOrEmpty(respLine))
                    {
                        ResetProcess();
                        return new QuotaSnapshot { Ok = false, FetchedAt = DateTime.UtcNow.ToString("o"), Pools = new List<QuotaPool>(), Error = I18n.T("Codex 额度同步超时", "Codex quota sync timed out") };
                    }

                    QuotaSnapshot parsed = ParseRpcResponse(respLine);
                    string cxExpIso;
                    string cxPlan;
                    if (SubscriptionExpiryService.TryReadLocalCodexSubscription(out cxExpIso, out cxPlan))
                    {
                        if (!string.IsNullOrEmpty(cxExpIso)) parsed.SubscriptionExpiresAtIso = cxExpIso;
                        if (!string.IsNullOrEmpty(cxPlan)) parsed.SubscriptionPlan = cxPlan;
                    }
                    return parsed;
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
                    snap.Error = I18n.T("Codex 返回空结果", "Empty Codex response");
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
                if (string.Equals(name, "Codex", StringComparison.OrdinalIgnoreCase)) return "GPT";
                if (name.Length <= 12) return name;
            }
            return "GPT";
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

            string resetIso = limit.ResetsAt > 0
                ? UnixEpoch.AddSeconds(limit.ResetsAt).ToString("o")
                : null;

            return new QuotaPool
            {
                Id = id,
                Name = prefix,
                SecondaryNote = string.IsNullOrEmpty(winLabel) ? null : winLabel,
                RemainingPercent = remaining,
                Status = status,
                ResetAtIso = resetIso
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
                WindowStyle = ProcessWindowStyle.Hidden,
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

    // 通过 Anthropic Claude Code 官方本地 OAuth 凭据实时查询 5h / 7d 剩余额度
    public sealed class ClaudeCodeLiveClient
    {
        private const string UsageUrl = "https://api.anthropic.com/api/oauth/usage";

        public QuotaSnapshot QueryLiveSnapshot()
        {
            if (MockSandboxConfig.MockHost == HostClient.ClaudeCode && !string.IsNullOrEmpty(MockSandboxConfig.MockDataPath))
            {
                try
                {
                    if (File.Exists(MockSandboxConfig.MockDataPath))
                    {
                        string mockRaw = File.ReadAllText(MockSandboxConfig.MockDataPath, Encoding.UTF8);
                        return ParseUsageJson(mockRaw);
                    }
                }
                catch { }
            }

            string token = ReadLocalOAuthToken();
            if (string.IsNullOrEmpty(token))
            {
                return new QuotaSnapshot { Ok = false, Error = "CLAUDE_AUTH_REQUIRED" };
            }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(UsageUrl);
                req.Method = "GET";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                req.UserAgent = "QuotaCapsule/" + UpdateChecker.CurrentVersion;
                req.Accept = "application/json";
                req.Headers.Add("Authorization", "Bearer " + token);
                req.Headers.Add("anthropic-beta", "oauth-2025-04-20");

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    QuotaSnapshot parsed = ParseUsageJson(reader.ReadToEnd());
                    string claudePlan = SubscriptionExpiryService.TryReadLocalClaudePlan();
                    if (!string.IsNullOrEmpty(claudePlan)) parsed.SubscriptionPlan = claudePlan;
                    return parsed;
                }
            }
            catch (WebException wex)
            {
                var hresp = wex.Response as HttpWebResponse;
                if (hresp != null && (hresp.StatusCode == HttpStatusCode.Unauthorized || hresp.StatusCode == HttpStatusCode.Forbidden))
                {
                    return new QuotaSnapshot { Ok = false, Error = "CLAUDE_AUTH_REQUIRED" };
                }
                return new QuotaSnapshot { Ok = false, Error = "CLAUDE_NET_ERROR" };
            }
            catch
            {
                return new QuotaSnapshot { Ok = false, Error = "CLAUDE_NET_ERROR" };
            }
        }

        private static string ReadLocalOAuthToken()
        {
            try
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string credPath = System.IO.Path.Combine(profile, ".claude", ".credentials.json");
                if (!File.Exists(credPath)) return null;
                string json = File.ReadAllText(credPath, Encoding.UTF8);
                return ExtractJsonStringValue(json, "accessToken");
            }
            catch
            {
                return null;
            }
        }

        public static QuotaSnapshot ParseUsageJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new QuotaSnapshot { Ok = false, Error = "CLAUDE_EMPTY" };
            }
            if (json.IndexOf("CLAUDE_AUTH_REQUIRED", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new QuotaSnapshot { Ok = false, Error = "CLAUDE_AUTH_REQUIRED" };
            }

            string fiveBlock = ExtractJsonObjectBlock(json, "five_hour");
            string sevenBlock = ExtractJsonObjectBlock(json, "seven_day");

            double fiveUtil;
            bool hasFive = TryExtractJsonNumber(fiveBlock, "utilization", out fiveUtil);
            double sevenUtil;
            bool hasSeven = TryExtractJsonNumber(sevenBlock, "utilization", out sevenUtil);

            if (!hasFive && !hasSeven)
            {
                return new QuotaSnapshot { Ok = false, Error = "CLAUDE_PARSE_EMPTY" };
            }

            int primaryRem = hasFive
                ? ClampPercent(100.0 - fiveUtil)
                : ClampPercent(100.0 - sevenUtil);
            string primaryReset = hasFive
                ? ExtractJsonStringValue(fiveBlock, "resets_at")
                : ExtractJsonStringValue(sevenBlock, "resets_at");

            string secNote = null;
            string secReset = null;
            if (hasFive && hasSeven)
            {
                int weekRem = ClampPercent(100.0 - sevenUtil);
                secNote = "/" + weekRem + "%";
                secReset = ExtractJsonStringValue(sevenBlock, "resets_at");
            }

            string status = primaryRem <= 15 ? "critical" : (primaryRem <= 35 ? "warning" : "ok");
            var pool = new QuotaPool
            {
                Id = "claude_code",
                Name = "Claude",
                Subtitle = hasFive ? "5h" : "7d",
                RemainingPercent = primaryRem,
                SecondaryNote = secNote,
                Status = status,
                ResetAtIso = primaryReset,
                SecondaryResetAtIso = secReset
            };

            return new QuotaSnapshot
            {
                Ok = true,
                FetchedAt = DateTime.UtcNow.ToString("o"),
                Pools = new List<QuotaPool> { pool }
            };
        }

        internal static int ClampPercent(double val)
        {
            int r = (int)Math.Round(val);
            if (r < 0) return 0;
            if (r > 100) return 100;
            return r;
        }

        internal static string ExtractJsonObjectBlock(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return null;
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return null;
            int braceStart = json.IndexOf('{', idx + needle.Length);
            if (braceStart < 0) return null;
            int depth = 0;
            bool inStr = false;
            for (int i = braceStart; i < json.Length; i++)
            {
                char ch = json[i];
                if (inStr)
                {
                    if (ch == '\\') { i++; continue; }
                    if (ch == '"') inStr = false;
                    continue;
                }
                if (ch == '"') { inStr = true; continue; }
                if (ch == '{') depth++;
                else if (ch == '}')
                {
                    depth--;
                    if (depth == 0) return json.Substring(braceStart, i - braceStart + 1);
                }
            }
            return null;
        }

        internal static string ExtractJsonStringValue(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return null;
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return null;
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return null;
            int i = colon + 1;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length || json[i] != '"') return null;
            i++;
            var sb = new StringBuilder();
            while (i < json.Length)
            {
                char ch = json[i];
                if (ch == '\\' && i + 1 < json.Length)
                {
                    sb.Append(json[i + 1]);
                    i += 2;
                    continue;
                }
                if (ch == '"') return sb.ToString();
                sb.Append(ch);
                i++;
            }
            return null;
        }

        internal static bool TryExtractJsonNumber(string json, string key, out double value)
        {
            value = 0.0;
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return false;
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return false;
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return false;
            int i = colon + 1;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            int start = i;
            while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '.' || json[i] == '-')) i++;
            if (i <= start) return false;
            string raw = json.Substring(start, i - start);
            return double.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        internal static bool ExtractJsonBool(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return false;
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return false;
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return false;
            int i = colon + 1;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            return i + 4 <= json.Length && string.Compare(json, i, "true", 0, 4, StringComparison.OrdinalIgnoreCase) == 0;
        }
    }

    // 通过本机 gh CLI / Copilot OAuth 凭据查询 GitHub Copilot Premium Requests 剩余额度
    public sealed class CopilotLiveClient
    {
        private const string CopilotUserUrl = "https://api.github.com/copilot_internal/user";
        private string _cachedToken = null;
        private DateTime _cachedTokenUtc = DateTime.MinValue;

        public QuotaSnapshot QueryLiveSnapshot()
        {
            if (MockSandboxConfig.MockHost == HostClient.Copilot && !string.IsNullOrEmpty(MockSandboxConfig.MockDataPath))
            {
                try
                {
                    if (File.Exists(MockSandboxConfig.MockDataPath))
                    {
                        string mockRaw = File.ReadAllText(MockSandboxConfig.MockDataPath, Encoding.UTF8);
                        return ParseCopilotUserJson(mockRaw);
                    }
                }
                catch { }
            }

            string token = ResolveGitHubToken();
            if (string.IsNullOrEmpty(token))
            {
                return new QuotaSnapshot { Ok = false, Error = "COPILOT_AUTH_REQUIRED" };
            }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(CopilotUserUrl);
                req.Method = "GET";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                req.UserAgent = "QuotaCapsule/" + UpdateChecker.CurrentVersion;
                req.Accept = "application/json";
                req.Headers.Add("Authorization", "token " + token);

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    return ParseCopilotUserJson(reader.ReadToEnd());
                }
            }
            catch (WebException wex)
            {
                var hresp = wex.Response as HttpWebResponse;
                if (hresp != null && (hresp.StatusCode == HttpStatusCode.Unauthorized || hresp.StatusCode == HttpStatusCode.Forbidden))
                {
                    _cachedToken = null;
                    return new QuotaSnapshot { Ok = false, Error = "COPILOT_AUTH_REQUIRED" };
                }
                return new QuotaSnapshot { Ok = false, Error = "COPILOT_NET_ERROR" };
            }
            catch
            {
                return new QuotaSnapshot { Ok = false, Error = "COPILOT_NET_ERROR" };
            }
        }

        private string ResolveGitHubToken()
        {
            if (!string.IsNullOrEmpty(_cachedToken) && (DateTime.UtcNow - _cachedTokenUtc).TotalMinutes < 15)
            {
                return _cachedToken;
            }

            // 1) 优先读取本地 github-copilot/apps.json
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string appsPath = System.IO.Path.Combine(localApp, "github-copilot", "apps.json");
                if (File.Exists(appsPath))
                {
                    string raw = File.ReadAllText(appsPath, Encoding.UTF8);
                    string tok = ClaudeCodeLiveClient.ExtractJsonStringValue(raw, "oauth_token");
                    if (!string.IsNullOrEmpty(tok))
                    {
                        _cachedToken = tok;
                        _cachedTokenUtc = DateTime.UtcNow;
                        return tok;
                    }
                }
            }
            catch { }

            // 2) 回退：静默复用本机 gh auth token
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "gh",
                    Arguments = "auth token",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    StandardOutputEncoding = Encoding.UTF8
                };
                using (var p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        string stdout = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(3000);
                        if (p.ExitCode == 0 && !string.IsNullOrWhiteSpace(stdout))
                        {
                            _cachedToken = stdout.Trim();
                            _cachedTokenUtc = DateTime.UtcNow;
                            return _cachedToken;
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        public static QuotaSnapshot ParseCopilotUserJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new QuotaSnapshot { Ok = false, Error = "COPILOT_EMPTY" };
            }
            if (json.IndexOf("COPILOT_AUTH_REQUIRED", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new QuotaSnapshot { Ok = false, Error = "COPILOT_AUTH_REQUIRED" };
            }

            string resetDate = ClaudeCodeLiveClient.ExtractJsonStringValue(json, "quota_reset_date_utc");
            if (string.IsNullOrEmpty(resetDate))
            {
                resetDate = ClaudeCodeLiveClient.ExtractJsonStringValue(json, "quota_reset_date");
            }

            string premBlock = ClaudeCodeLiveClient.ExtractJsonObjectBlock(json, "premium_interactions");
            string chatBlock = ClaudeCodeLiveClient.ExtractJsonObjectBlock(json, "chat");
            string compBlock = ClaudeCodeLiveClient.ExtractJsonObjectBlock(json, "completions");

            var pools = new List<QuotaPool>();
            bool premHasQuota = false;
            if (!string.IsNullOrEmpty(premBlock))
            {
                bool unlimited = ClaudeCodeLiveClient.ExtractJsonBool(premBlock, "unlimited");
                bool explicitlyNoQuota = premBlock.IndexOf("\"has_quota\"", StringComparison.Ordinal) >= 0 &&
                                         !ClaudeCodeLiveClient.ExtractJsonBool(premBlock, "has_quota");
                double entitlement;
                bool hasEnt = ClaudeCodeLiveClient.TryExtractJsonNumber(premBlock, "entitlement", out entitlement);
                premHasQuota = unlimited || (!explicitlyNoQuota && (!hasEnt || entitlement > 0.0));
                if (premHasQuota)
                {
                    double pctRem;
                    int rem = unlimited
                        ? 100
                        : (ClaudeCodeLiveClient.TryExtractJsonNumber(premBlock, "percent_remaining", out pctRem)
                            ? ClaudeCodeLiveClient.ClampPercent(pctRem)
                            : 100);
                    string status = rem <= 15 ? "critical" : (rem <= 35 ? "warning" : "ok");
                    pools.Add(new QuotaPool
                    {
                        Id = "copilot_premium",
                        Name = "Copilot",
                        Subtitle = unlimited ? "Unlimited" : "Premium",
                        RemainingPercent = rem,
                        Status = status,
                        ResetAtIso = resetDate
                    });
                }
            }

            if (!string.IsNullOrEmpty(chatBlock) && !ClaudeCodeLiveClient.ExtractJsonBool(chatBlock, "unlimited"))
            {
                bool chatNoQuota = chatBlock.IndexOf("\"has_quota\"", StringComparison.Ordinal) >= 0 &&
                                   !ClaudeCodeLiveClient.ExtractJsonBool(chatBlock, "has_quota");
                double chatRem;
                if (!chatNoQuota && ClaudeCodeLiveClient.TryExtractJsonNumber(chatBlock, "percent_remaining", out chatRem))
                {
                    int rem = ClaudeCodeLiveClient.ClampPercent(chatRem);
                    string status = rem <= 15 ? "critical" : (rem <= 35 ? "warning" : "ok");
                    pools.Add(new QuotaPool
                    {
                        Id = "copilot_chat",
                        Name = premHasQuota ? "Chat" : "Copilot",
                        Subtitle = "Chat",
                        RemainingPercent = rem,
                        Status = status,
                        ResetAtIso = resetDate
                    });
                }
            }

            if (!premHasQuota && !string.IsNullOrEmpty(compBlock) && !ClaudeCodeLiveClient.ExtractJsonBool(compBlock, "unlimited"))
            {
                bool compNoQuota = compBlock.IndexOf("\"has_quota\"", StringComparison.Ordinal) >= 0 &&
                                   !ClaudeCodeLiveClient.ExtractJsonBool(compBlock, "has_quota");
                double compRem;
                if (!compNoQuota && ClaudeCodeLiveClient.TryExtractJsonNumber(compBlock, "percent_remaining", out compRem))
                {
                    int rem = ClaudeCodeLiveClient.ClampPercent(compRem);
                    string status = rem <= 15 ? "critical" : (rem <= 35 ? "warning" : "ok");
                    pools.Add(new QuotaPool
                    {
                        Id = "copilot_completions",
                        Name = "Inline",
                        Subtitle = "Completions",
                        RemainingPercent = rem,
                        Status = status,
                        ResetAtIso = resetDate
                    });
                }
            }

            if (pools.Count == 0)
            {
                return new QuotaSnapshot { Ok = false, Error = "COPILOT_NO_QUOTA" };
            }

            string sku = ClaudeCodeLiveClient.ExtractJsonStringValue(json, "access_type_sku") ?? "";
            string copPlan = ClaudeCodeLiveClient.ExtractJsonStringValue(json, "copilot_plan") ?? "";
            bool isFreeSku = sku.IndexOf("free", StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasExplicitNoUpgrade = json.IndexOf("\"can_upgrade_plan\"", StringComparison.Ordinal) >= 0 &&
                                        !ClaudeCodeLiveClient.ExtractJsonBool(json, "can_upgrade_plan");
            bool isPaidCopilot = !isFreeSku && (
                sku.IndexOf("subscriber", StringComparison.OrdinalIgnoreCase) >= 0 ||
                sku.IndexOf("business", StringComparison.OrdinalIgnoreCase) >= 0 ||
                sku.IndexOf("enterprise", StringComparison.OrdinalIgnoreCase) >= 0 ||
                string.Equals(copPlan, "business", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(copPlan, "enterprise", StringComparison.OrdinalIgnoreCase) ||
                hasExplicitNoUpgrade ||
                (string.IsNullOrEmpty(sku) && premHasQuota));

            string planLabel = isFreeSku
                ? "Free"
                : (!string.IsNullOrEmpty(copPlan) ? SubscriptionExpiryService.NormalizePlanLabel(copPlan) : (isPaidCopilot ? "Pro" : null));

            return new QuotaSnapshot
            {
                Ok = true,
                FetchedAt = DateTime.UtcNow.ToString("o"),
                Pools = pools,
                SubscriptionExpiresAtIso = (isPaidCopilot && !string.IsNullOrEmpty(resetDate)) ? resetDate : null,
                SubscriptionPlan = planLabel
            };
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

    public enum DisplayDensity
    {
        Full,
        Compact,
        Micro
    }

    // 独立透明无焦点边缘光影层：采用五段羽化极光丝带渐变 + 半月形边缘漫反射光晕（零硬边、鼠标完全穿透）
    public sealed class LiquidDockOverlay : Window
    {
        private readonly Canvas _canvas;
        private readonly Ellipse _ambientBloom;
        private readonly Border _auroraRibbon;
        private readonly Border _pearlFilament;
        private readonly Border _mergeRibbon;
        private readonly Border _mergeFilament;
        private readonly Canvas _styleGuideCanvas;
        private bool _isPlayingMerge = false;
        private bool _hasShownOnce = false;
        private int _mergeGen = 0;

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

            // 边缘向窗口内壁漫反射的半月形极光柔光晕（极克制立体光影）
            _ambientBloom = new Ellipse
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            // 五段羽化极光主丝带（两头完全渐隐透明，绝无生硬截断）
            _auroraRibbon = new Border
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Effect = new BlurEffect { Radius = 4.5 }
            };

            // 中心高光白金细丝（1.2px 极细腻玻璃折射边）
            _pearlFilament = new Border
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            // 触边融合瞬间双向舒展的羽化极光波
            _mergeRibbon = new Border
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Effect = new BlurEffect { Radius = 5.5 }
            };

            // 触边融合瞬间的高亮折射光刃
            _mergeFilament = new Border
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            _styleGuideCanvas = new Canvas
            {
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            _canvas.Children.Add(_ambientBloom);
            _canvas.Children.Add(_auroraRibbon);
            _canvas.Children.Add(_pearlFilament);
            _canvas.Children.Add(_styleGuideCanvas);
            _canvas.Children.Add(_mergeRibbon);
            _canvas.Children.Add(_mergeFilament);
            Content = _canvas;

            SourceInitialized += OnOverlaySourceInitialized;
        }

        private static LinearGradientBrush CreateFeatheredBrush(Color edgeTint, Color centerCore, double opacityScale, bool horizontal)
        {
            var g = new LinearGradientBrush
            {
                StartPoint = horizontal ? new Point(0.0, 0.5) : new Point(0.5, 0.0),
                EndPoint = horizontal ? new Point(1.0, 0.5) : new Point(0.5, 1.0)
            };
            byte aMid = (byte)Math.Min(255, Math.Round(155 * opacityScale));
            byte aCore = (byte)Math.Min(255, Math.Round(245 * opacityScale));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(0, edgeTint.R, edgeTint.G, edgeTint.B), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aMid, edgeTint.R, edgeTint.G, edgeTint.B), 0.22));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aCore, centerCore.R, centerCore.G, centerCore.B), 0.50));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aMid, edgeTint.R, edgeTint.G, edgeTint.B), 0.78));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(0, edgeTint.R, edgeTint.G, edgeTint.B), 1.0));
            return g;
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

            if (!_hasShownOnce)
            {
                _hasShownOnce = true;
                Show();
            }
            else if (Visibility != Visibility.Visible)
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

        private static LinearGradientBrush CreatePrismaticBrush(double opacityScale, bool horizontal)
        {
            var g = new LinearGradientBrush
            {
                StartPoint = horizontal ? new Point(0.0, 0.5) : new Point(0.5, 0.0),
                EndPoint = horizontal ? new Point(1.0, 0.5) : new Point(0.5, 1.0)
            };
            byte aEdge = (byte)Math.Min(255, Math.Round(195 * opacityScale));
            byte aMid = (byte)Math.Min(255, Math.Round(245 * opacityScale));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(0, 129, 140, 248), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aEdge, 129, 140, 248), 0.22));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aMid, 16, 185, 129), 0.48));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aMid, 244, 250, 255), 0.56));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(aEdge, 236, 72, 153), 0.78));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(0, 236, 72, 153), 1.0));
            return g;
        }

        // 拖拽靠近边缘时：根据当前皮肤渲染专属边缘吸附引导动画
        public void UpdateEdgeGuide(Rect hostBoundsDip, Rect capsuleVisualRectDip, DockEdge edge, double strength, bool isLatched, Color accent, bool isDark, string visualStyle = "ghost")
        {
            if (edge == DockEdge.None || strength <= 0.02)
            {
                HideGuideOnly();
                return;
            }

            EnsureBounds(hostBoundsDip);
            double t = isLatched ? 1.0 : Math.Max(0.0, Math.Min(1.0, strength));
            double easeT = t * t * (3.0 - 2.0 * t);

            double cx = (capsuleVisualRectDip.Left + capsuleVisualRectDip.Right) * 0.5 - hostBoundsDip.Left;
            double cy = (capsuleVisualRectDip.Top + capsuleVisualRectDip.Bottom) * 0.5 - hostBoundsDip.Top;
            double capW = Math.Max(46.0, capsuleVisualRectDip.Width);
            double capH = Math.Max(22.0, capsuleVisualRectDip.Height);
            bool horiz = (edge == DockEdge.Top || edge == DockEdge.Bottom);
            string style = string.IsNullOrEmpty(visualStyle) ? "ghost" : visualStyle.ToLowerInvariant();

            _styleGuideCanvas.Children.Clear();
            _styleGuideCanvas.Visibility = Visibility.Collapsed;

            // 1) 精密刻度（Mechanical）：分段式微型 LED 对准灯阵 + 两侧工业游标卡尺刻度
            if (style == "mechanical")
            {
                _ambientBloom.Visibility = Visibility.Collapsed;
                _auroraRibbon.Visibility = Visibility.Collapsed;
                _pearlFilament.Visibility = Visibility.Collapsed;

                int segCount = 11;
                double span = (horiz ? capW : Math.Max(capH, 58.0)) * (isLatched ? 1.06 : (0.72 + 0.30 * easeT));
                double segThick = isLatched ? 3.2 : 2.6;
                double gap = 3.0;
                double segLen = Math.Max(4.0, (span - gap * (segCount - 1)) / segCount);
                double totalSpan = segLen * segCount + gap * (segCount - 1);
                Color tickCol = isDark ? Color.FromArgb((byte)(170 * easeT), 220, 224, 232) : Color.FromArgb((byte)(155 * easeT), 36, 40, 48);

                for (int i = 0; i < segCount; i++)
                {
                    double distNorm = Math.Abs(i - (segCount - 1) * 0.5) / ((segCount - 1) * 0.5);
                    bool lit = isLatched || (1.0 - distNorm) >= (1.0 - easeT * 1.05);
                    byte a = lit
                        ? (byte)Math.Min(255, Math.Round((isLatched ? 245 : 205) * easeT * (1.0 - distNorm * 0.35)))
                        : (byte)Math.Round((isDark ? 42 : 34) * easeT);
                    var seg = new Border
                    {
                        Width = horiz ? segLen : segThick,
                        Height = horiz ? segThick : segLen,
                        CornerRadius = new CornerRadius(1.0),
                        Background = new SolidColorBrush(lit ? Color.FromArgb(a, accent.R, accent.G, accent.B) : Color.FromArgb(a, 180, 186, 196)),
                        SnapsToDevicePixels = true
                    };
                    if (horiz)
                    {
                        Canvas.SetLeft(seg, cx - totalSpan * 0.5 + i * (segLen + gap));
                        Canvas.SetTop(seg, edge == DockEdge.Top ? 1.5 : (hostBoundsDip.Height - segThick - 1.5));
                    }
                    else
                    {
                        Canvas.SetLeft(seg, edge == DockEdge.Left ? 1.5 : (hostBoundsDip.Width - segThick - 1.5));
                        Canvas.SetTop(seg, cy - totalSpan * 0.5 + i * (segLen + gap));
                    }
                    _styleGuideCanvas.Children.Add(seg);
                }

                // 两侧游标卡尺定位线
                double tickLen = isLatched ? 8.5 : 6.0;
                for (int side = -1; side <= 1; side += 2)
                {
                    var tick = new Border
                    {
                        Width = horiz ? 1.5 : tickLen,
                        Height = horiz ? tickLen : 1.5,
                        Background = new SolidColorBrush(tickCol),
                        SnapsToDevicePixels = true
                    };
                    if (horiz)
                    {
                        Canvas.SetLeft(tick, cx + side * (totalSpan * 0.5 + 5.0));
                        Canvas.SetTop(tick, edge == DockEdge.Top ? 0.0 : (hostBoundsDip.Height - tickLen));
                    }
                    else
                    {
                        Canvas.SetLeft(tick, edge == DockEdge.Left ? 0.0 : (hostBoundsDip.Width - tickLen));
                        Canvas.SetTop(tick, cy + side * (totalSpan * 0.5 + 5.0));
                    }
                    _styleGuideCanvas.Children.Add(tick);
                }

                _styleGuideCanvas.Visibility = Visibility.Visible;
                return;
            }

            // 2) 极客终端（Terminal）：CRT 磷光激光扫描线 + 两侧直角定位括号 [  ===  ]
            if (style == "terminal")
            {
                _ambientBloom.Visibility = Visibility.Collapsed;
                _auroraRibbon.Visibility = Visibility.Collapsed;
                _pearlFilament.Visibility = Visibility.Collapsed;

                Color laser = isDark ? Color.FromRgb(52, 211, 153) : Color.FromRgb(16, 138, 92);
                if (accent.R > 200 && accent.G < 130) laser = accent;
                byte lineA = (byte)Math.Min(255, Math.Round((isLatched ? 248 : 200) * easeT));
                var laserBrush = new SolidColorBrush(Color.FromArgb(lineA, laser.R, laser.G, laser.B));

                double span = (horiz ? capW : Math.Max(capH, 54.0)) * (isLatched ? 1.04 : (1.28 - 0.24 * easeT));
                double thick = isLatched ? 2.2 : 1.6;
                var scanLine = new Border
                {
                    Width = horiz ? span : thick,
                    Height = horiz ? thick : span,
                    Background = laserBrush,
                    SnapsToDevicePixels = true
                };
                if (isDark)
                {
                    scanLine.Effect = new DropShadowEffect { Color = laser, BlurRadius = isLatched ? 8.0 : 5.0, ShadowDepth = 0, Opacity = 0.78 * easeT };
                }
                if (horiz)
                {
                    Canvas.SetLeft(scanLine, cx - span * 0.5);
                    Canvas.SetTop(scanLine, edge == DockEdge.Top ? 1.0 : (hostBoundsDip.Height - thick - 1.0));
                }
                else
                {
                    Canvas.SetLeft(scanLine, edge == DockEdge.Left ? 1.0 : (hostBoundsDip.Width - thick - 1.0));
                    Canvas.SetTop(scanLine, cy - span * 0.5);
                }
                _styleGuideCanvas.Children.Add(scanLine);

                // 两端直角定位括号
                double arm = isLatched ? 8.0 : 6.0;
                double half = span * 0.5 + 3.0;
                for (int side = -1; side <= 1; side += 2)
                {
                    var brk = new Border
                    {
                        Width = horiz ? 2.0 : arm,
                        Height = horiz ? arm : 2.0,
                        Background = laserBrush,
                        SnapsToDevicePixels = true
                    };
                    if (horiz)
                    {
                        Canvas.SetLeft(brk, cx + side * half);
                        Canvas.SetTop(brk, edge == DockEdge.Top ? 0.0 : (hostBoundsDip.Height - arm));
                    }
                    else
                    {
                        Canvas.SetLeft(brk, edge == DockEdge.Left ? 0.0 : (hostBoundsDip.Width - arm));
                        Canvas.SetTop(brk, cy + side * half);
                    }
                    _styleGuideCanvas.Children.Add(brk);
                }

                _styleGuideCanvas.Visibility = Visibility.Visible;
                return;
            }

            // 3) 液态玻璃（Glass）vs 无界融屏（Ghost）
            bool isGlass = (style == "glass");
            Color pearl = isDark ? Color.FromRgb(236, 248, 255) : Color.FromRgb(255, 255, 255);
            Color softTint = Color.FromRgb(
                (byte)(accent.R * 0.72 + pearl.R * 0.28),
                (byte)(accent.G * 0.72 + pearl.G * 0.28),
                (byte)(accent.B * 0.72 + pearl.B * 0.28)
            );

            double ribbonOp = (isLatched ? 0.94 : 0.70) * easeT;
            double coreOp = (isLatched ? 1.00 : 0.75) * easeT;

            if (isGlass)
            {
                _auroraRibbon.Background = CreatePrismaticBrush(ribbonOp, horiz);
                _pearlFilament.Background = CreateFeatheredBrush(Color.FromRgb(186, 230, 253), pearl, coreOp, horiz);
            }
            else
            {
                _auroraRibbon.Background = CreateFeatheredBrush(accent, softTint, ribbonOp, horiz);
                _pearlFilament.Background = CreateFeatheredBrush(softTint, isDark ? pearl : accent, coreOp, horiz);
            }

            byte bloomA = (byte)Math.Round((isDark ? (isLatched ? (isGlass ? 88 : 72) : (isGlass ? 58 : 46)) : (isLatched ? 56 : 34)) * easeT);
            var bloomBrush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            Color bloomCore = isGlass ? Color.FromRgb(165, 180, 252) : softTint;
            Color bloomEdge = isGlass ? Color.FromRgb(236, 72, 153) : accent;
            bloomBrush.GradientStops.Add(new GradientStop(Color.FromArgb(bloomA, bloomCore.R, bloomCore.G, bloomCore.B), 0.0));
            bloomBrush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(bloomA * 0.38), bloomEdge.R, bloomEdge.G, bloomEdge.B), 0.55));
            bloomBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, bloomEdge.R, bloomEdge.G, bloomEdge.B), 1.0));
            _ambientBloom.Fill = bloomBrush;

            if (horiz)
            {
                double len = 48.0 + (capW * (isLatched ? (isGlass ? 1.48 : 1.32) : (isGlass ? 1.22 : 1.08)) - 48.0) * easeT;
                double coreLen = len * (isGlass ? 0.82 : 0.74);
                double ribbonH = isLatched ? (isGlass ? 4.2 : 3.2) : (isGlass ? 3.2 : 2.4);
                double coreH = isLatched ? (isGlass ? 1.8 : 1.4) : 1.1;
                double edgeY = edge == DockEdge.Top ? 0.0 : hostBoundsDip.Height;

                _ambientBloom.Width = len * (isGlass ? 1.35 : 1.18);
                _ambientBloom.Height = isLatched ? (isGlass ? 44.0 : 34.0) : (isGlass ? 32.0 : 24.0);
                Canvas.SetLeft(_ambientBloom, cx - _ambientBloom.Width * 0.5);
                Canvas.SetTop(_ambientBloom, edgeY - _ambientBloom.Height * 0.5);

                _auroraRibbon.Width = len;
                _auroraRibbon.Height = ribbonH;
                Canvas.SetLeft(_auroraRibbon, cx - len * 0.5);
                Canvas.SetTop(_auroraRibbon, edge == DockEdge.Top ? 0.0 : (hostBoundsDip.Height - ribbonH));

                _pearlFilament.Width = coreLen;
                _pearlFilament.Height = coreH;
                Canvas.SetLeft(_pearlFilament, cx - coreLen * 0.5);
                Canvas.SetTop(_pearlFilament, edge == DockEdge.Top ? 0.0 : (hostBoundsDip.Height - coreH));
            }
            else
            {
                double len = 34.0 + (capH * (isLatched ? (isGlass ? 1.72 : 1.55) : (isGlass ? 1.38 : 1.25)) - 34.0) * easeT;
                double coreLen = len * (isGlass ? 0.82 : 0.74);
                double ribbonW = isLatched ? (isGlass ? 4.2 : 3.2) : (isGlass ? 3.2 : 2.4);
                double coreW = isLatched ? (isGlass ? 1.8 : 1.4) : 1.1;
                double edgeX = edge == DockEdge.Left ? 0.0 : hostBoundsDip.Width;

                _ambientBloom.Width = isLatched ? (isGlass ? 44.0 : 34.0) : (isGlass ? 32.0 : 24.0);
                _ambientBloom.Height = len * (isGlass ? 1.35 : 1.18);
                Canvas.SetLeft(_ambientBloom, edgeX - _ambientBloom.Width * 0.5);
                Canvas.SetTop(_ambientBloom, cy - _ambientBloom.Height * 0.5);

                _auroraRibbon.Width = ribbonW;
                _auroraRibbon.Height = len;
                Canvas.SetLeft(_auroraRibbon, edge == DockEdge.Left ? 0.0 : (hostBoundsDip.Width - ribbonW));
                Canvas.SetTop(_auroraRibbon, cy - len * 0.5);

                _pearlFilament.Width = coreW;
                _pearlFilament.Height = coreLen;
                Canvas.SetLeft(_pearlFilament, edge == DockEdge.Left ? 0.0 : (hostBoundsDip.Width - coreW));
                Canvas.SetTop(_pearlFilament, cy - coreLen * 0.5);
            }

            _ambientBloom.Visibility = Visibility.Visible;
            _auroraRibbon.Visibility = Visibility.Visible;
            _pearlFilament.Visibility = Visibility.Visible;
        }

        // 触边落锁瞬间：按当前皮肤触发专属节奏与材质的收束闪耀动画
        public void TriggerMergeShimmer(Rect hostBoundsDip, Rect capsuleVisualRectDip, DockEdge edge, Color accent, bool isDark, string visualStyle = "ghost")
        {
            if (edge == DockEdge.None)
            {
                HideAll();
                return;
            }

            EnsureBounds(hostBoundsDip);
            HideGuideOnly();

            _isPlayingMerge = true;
            int gen = ++_mergeGen;

            double cx = (capsuleVisualRectDip.Left + capsuleVisualRectDip.Right) * 0.5 - hostBoundsDip.Left;
            double cy = (capsuleVisualRectDip.Top + capsuleVisualRectDip.Bottom) * 0.5 - hostBoundsDip.Top;
            double capW = Math.Max(50.0, capsuleVisualRectDip.Width);
            double capH = Math.Max(22.0, capsuleVisualRectDip.Height);
            bool horiz = (edge == DockEdge.Top || edge == DockEdge.Bottom);
            string style = string.IsNullOrEmpty(visualStyle) ? "ghost" : visualStyle.ToLowerInvariant();

            Color pearl = isDark ? Color.FromRgb(245, 252, 255) : Color.FromRgb(255, 255, 255);
            Color softTint = Color.FromRgb(
                (byte)(accent.R * 0.65 + pearl.R * 0.35),
                (byte)(accent.G * 0.65 + pearl.G * 0.35),
                (byte)(accent.B * 0.65 + pearl.B * 0.35)
            );

            if (style == "glass")
            {
                _mergeRibbon.Background = CreatePrismaticBrush(1.0, horiz);
                _mergeFilament.Background = CreateFeatheredBrush(Color.FromRgb(186, 230, 253), pearl, 1.0, horiz);
            }
            else if (style == "terminal")
            {
                Color laser = isDark ? Color.FromRgb(52, 211, 153) : Color.FromRgb(16, 138, 92);
                if (accent.R > 200 && accent.G < 130) laser = accent;
                _mergeRibbon.Background = new SolidColorBrush(Color.FromArgb(220, laser.R, laser.G, laser.B));
                _mergeFilament.Background = new SolidColorBrush(Color.FromArgb(255, 220, 255, 240));
            }
            else if (style == "mechanical")
            {
                _mergeRibbon.Background = CreateFeatheredBrush(accent, pearl, 0.90, horiz);
                _mergeFilament.Background = new SolidColorBrush(Color.FromArgb(245, pearl.R, pearl.G, pearl.B));
            }
            else
            {
                _mergeRibbon.Background = CreateFeatheredBrush(accent, softTint, 0.95, horiz);
                _mergeFilament.Background = CreateFeatheredBrush(softTint, isDark ? pearl : accent, 1.0, horiz);
            }

            _mergeRibbon.Visibility = Visibility.Visible;
            _mergeFilament.Visibility = Visibility.Visible;

            double waveMs = style == "glass" ? 460 : (style == "terminal" ? 210 : (style == "mechanical" ? 250 : 390));
            double coreMs = style == "glass" ? 340 : (style == "terminal" ? 150 : (style == "mechanical" ? 180 : 280));
            var durWave = TimeSpan.FromMilliseconds(waveMs);
            var durCore = TimeSpan.FromMilliseconds(coreMs);
            var ease = new QuarticEase { EasingMode = EasingMode.EaseOut };

            if (horiz)
            {
                double startLen = capW * (style == "terminal" ? 1.15 : 0.65);
                double endLen = style == "glass"
                    ? Math.Max(capW * 2.25, 320.0)
                    : (style == "terminal" ? capW * 1.45 : (style == "mechanical" ? capW * 1.30 : Math.Max(capW * 1.95, 280.0)));
                double waveH = style == "glass" ? 4.2 : (style == "terminal" ? 2.2 : 3.2);
                double coreH = style == "glass" ? 1.8 : 1.5;
                double yWave = edge == DockEdge.Top ? 0.0 : (hostBoundsDip.Height - waveH);
                double yCore = edge == DockEdge.Top ? 0.0 : (hostBoundsDip.Height - coreH);

                _mergeRibbon.Height = waveH;
                Canvas.SetTop(_mergeRibbon, yWave);
                _mergeFilament.Height = coreH;
                Canvas.SetTop(_mergeFilament, yCore);

                AnimateHorizontalFilament(_mergeRibbon, cx, startLen, endLen, 0.95, durWave, ease, gen, true);
                AnimateHorizontalFilament(_mergeFilament, cx, startLen * 0.72, endLen * 0.86, 1.0, durCore, ease, gen, false);
            }
            else
            {
                double startLen = capH * (style == "terminal" ? 1.15 : 0.75);
                double endLen = style == "glass"
                    ? Math.Max(capH * 4.2, 200.0)
                    : (style == "terminal" ? Math.Max(capH * 2.2, 120.0) : Math.Max(capH * 3.8, 170.0));
                double waveW = style == "glass" ? 4.2 : (style == "terminal" ? 2.2 : 3.2);
                double coreW = style == "glass" ? 1.8 : 1.5;
                double xWave = edge == DockEdge.Left ? 0.0 : (hostBoundsDip.Width - waveW);
                double xCore = edge == DockEdge.Left ? 0.0 : (hostBoundsDip.Width - coreW);

                _mergeRibbon.Width = waveW;
                Canvas.SetLeft(_mergeRibbon, xWave);
                _mergeFilament.Width = coreW;
                Canvas.SetLeft(_mergeFilament, xCore);

                AnimateVerticalFilament(_mergeRibbon, cy, startLen, endLen, 0.95, durWave, ease, gen, true);
                AnimateVerticalFilament(_mergeFilament, cy, startLen * 0.72, endLen * 0.86, 1.0, durCore, ease, gen, false);
            }
        }

        private void AnimateHorizontalFilament(Border el, double cx, double sw, double ew, double startOp, TimeSpan dur, IEasingFunction ease, int gen, bool hideOnDone)
        {
            var wAnim = new DoubleAnimation(sw, ew, dur) { EasingFunction = ease };
            var lAnim = new DoubleAnimation(cx - sw * 0.5, cx - ew * 0.5, dur) { EasingFunction = ease };
            var opAnim = new DoubleAnimation(startOp, 0.0, dur) { EasingFunction = ease };
            if (hideOnDone)
            {
                opAnim.Completed += (s, e) => OnMergeComplete(gen);
            }
            el.BeginAnimation(FrameworkElement.WidthProperty, wAnim);
            el.BeginAnimation(Canvas.LeftProperty, lAnim);
            el.BeginAnimation(UIElement.OpacityProperty, opAnim);
        }

        private void AnimateVerticalFilament(Border el, double cy, double sh, double eh, double startOp, TimeSpan dur, IEasingFunction ease, int gen, bool hideOnDone)
        {
            var hAnim = new DoubleAnimation(sh, eh, dur) { EasingFunction = ease };
            var tAnim = new DoubleAnimation(cy - sh * 0.5, cy - eh * 0.5, dur) { EasingFunction = ease };
            var opAnim = new DoubleAnimation(startOp, 0.0, dur) { EasingFunction = ease };
            if (hideOnDone)
            {
                opAnim.Completed += (s, e) => OnMergeComplete(gen);
            }
            el.BeginAnimation(FrameworkElement.HeightProperty, hAnim);
            el.BeginAnimation(Canvas.TopProperty, tAnim);
            el.BeginAnimation(UIElement.OpacityProperty, opAnim);
        }

        private void OnMergeComplete(int gen)
        {
            if (gen != _mergeGen) return;
            _isPlayingMerge = false;
            _mergeRibbon.Visibility = Visibility.Collapsed;
            _mergeFilament.Visibility = Visibility.Collapsed;
            if (_auroraRibbon.Visibility != Visibility.Visible && _styleGuideCanvas.Visibility != Visibility.Visible)
            {
                Visibility = Visibility.Hidden;
            }
        }

        public void HideGuideOnly()
        {
            _ambientBloom.Visibility = Visibility.Collapsed;
            _auroraRibbon.Visibility = Visibility.Collapsed;
            _pearlFilament.Visibility = Visibility.Collapsed;
            _styleGuideCanvas.Children.Clear();
            _styleGuideCanvas.Visibility = Visibility.Collapsed;
            if (!_isPlayingMerge && Visibility == Visibility.Visible)
            {
                Visibility = Visibility.Hidden;
            }
        }

        public void HideAll()
        {
            _mergeGen++;
            _isPlayingMerge = false;
            _ambientBloom.Visibility = Visibility.Collapsed;
            _auroraRibbon.Visibility = Visibility.Collapsed;
            _pearlFilament.Visibility = Visibility.Collapsed;
            _styleGuideCanvas.Children.Clear();
            _styleGuideCanvas.Visibility = Visibility.Collapsed;
            _mergeRibbon.Visibility = Visibility.Collapsed;
            _mergeFilament.Visibility = Visibility.Collapsed;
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

        private Grid _outerGrid;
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
        private MenuItem _styleGlassMenuItem;
        private MenuItem _styleTerminalMenuItem;
        private MenuItem _microModeMenuItem;
        private MenuItem _langParentMenuItem;
        private MenuItem _langAutoMenuItem;
        private MenuItem _langZhMenuItem;
        private MenuItem _langEnMenuItem;
        private MenuItem _subExpiryParentMenuItem;
        private MenuItem _subAgMenuItem;
        private MenuItem _subCodexMenuItem;
        private MenuItem _subCopilotMenuItem;
        private MenuItem _subClaudeMenuItem;
        private bool _isExpiryDialogOpen = false;
        private ContextMenu _contextMenu;
        private Popup _hoverCardPopup;
        private Border _hoverCardBorder;
        private TranslateTransform _hoverCardTranslate;
        private StackPanel _hoverCardContent;
        private DispatcherTimer _hoverShowTimer;
        private IntPtr _menuDismissHook = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _menuDismissProc;

        private volatile QuotaSnapshot _antigravitySnapshot;
        private volatile QuotaSnapshot _codexSnapshot;
        private volatile QuotaSnapshot _claudeSnapshot;
        private volatile QuotaSnapshot _copilotSnapshot;
        private DateTime _lastVsCodeExtScanUtc = DateTime.MinValue;
        private bool _vsCodeHasCodexExt = false;
        private bool _vsCodeHasClaudeExt = false;
        private bool _vsCodeHasCopilotExt = false;
        private struct BurnSample
        {
            public DateTime Utc;
            public int RemainingPercent;
        }
        private readonly object _burnLock = new object();
        private readonly Dictionary<string, List<BurnSample>> _burnHistory = new Dictionary<string, List<BurnSample>>(StringComparer.OrdinalIgnoreCase);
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
        private bool _isVerticalLayout = false;
        private DisplayDensity _displayDensity = DisplayDensity.Full;
        private bool _needsSolidBackdrop = false;
        private Color _sampledHeaderBgColor = Color.FromRgb(18, 19, 22);
        private bool _hasAutoDodgeTarget = false;
        private double _autoDodgeOffsetFromRight = 0.0;
        private bool _hasAutoDodgeTargetY = false;
        private double _autoDodgeOffsetFromTop = 0.0;
        private int _lastScannedHostWidthPx = 0;
        private DateTime _lastHeaderScanUtc = DateTime.MinValue;
        private DateTime _lastAutoDodgeUtc = DateTime.MinValue;
        private DateTime _lastBackdropChangeUtc = DateTime.MinValue;
        private DateTime _lastDensityChangeUtc = DateTime.MinValue;
        private DateTime _lastManualDragUtc = DateTime.MinValue;
        private int _consecutiveDodges = 0;
        private readonly Random _dodgeRng = new Random();
        private DockEdge _activeSnapEdge = DockEdge.None;
        private DockEdge _latchedEdge = DockEdge.None;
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
        private readonly ClaudeCodeLiveClient _claudeLiveClient = new ClaudeCodeLiveClient();
        private readonly CopilotLiveClient _copilotLiveClient = new CopilotLiveClient();
        private readonly AutoResetEvent _agPollSignal = new AutoResetEvent(false);
        private readonly AutoResetEvent _codexPollSignal = new AutoResetEvent(false);
        private readonly AutoResetEvent _claudePollSignal = new AutoResetEvent(false);
        private readonly AutoResetEvent _copilotPollSignal = new AutoResetEvent(false);
        private volatile bool _stopBackground = false;
        private DateTime _lastAgPollUtc = DateTime.MinValue;
        private DateTime _lastCodexPollUtc = DateTime.MinValue;
        private DateTime _lastClaudePollUtc = DateTime.MinValue;
        private DateTime _lastCopilotPollUtc = DateTime.MinValue;

        private readonly DispatcherTimer _windowTrackTimer;
        private readonly DispatcherTimer _housekeepingTimer;

        private WinForms.NotifyIcon _trayIcon;
        private IntPtr _trayIconHandle = IntPtr.Zero;
        private int _lastTrayIconPercent = -2;
        private WinForms.ContextMenuStrip _trayMenu;
        private Popup _onboardingPopup;
        private Border _onboardingBorder;
        private StackPanel _onboardingContent;
        private TranslateTransform _onboardingTranslate;
        private DispatcherTimer _onboardingDelayTimer;
        private DispatcherTimer _onboardingAutoHideTimer;
        private bool _onboardingShownThisSession = false;

        public CapsuleWindow()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string dataDir = System.IO.Path.Combine(userProfile, ".gemini", "antigravity", "plugin_data", "quota-bar");
            _antigravitySnapshotPath = System.IO.Path.Combine(dataDir, "quota_snapshot.json");
            _prefsPath = System.IO.Path.Combine(dataDir, "capsule_prefs.json");
            _prefs = LoadPrefs();
            I18n.ApplyPreference(_prefs.LanguagePreference, fromUserClick: false);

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
            _isVerticalLayout = IsSavedVerticalLayout(_activeClient);
            if (_prefs.ForceMicroMode && !string.Equals(_prefs.VisualStyle, "micro", StringComparison.OrdinalIgnoreCase))
            {
                _prefs.VisualStyle = "micro";
            }
            _prefs.ForceMicroMode = IsMicroStyle();
            _displayDensity = IsMicroStyle() ? DisplayDensity.Micro : DisplayDensity.Full;
            BuildVisualTree();
            BuildHoverCardPopup();
            BuildOnboardingPopup();
            BuildContextMenu();
            InitializeTrayIcon();
            ScheduleOnboardingIfNeeded();

            SourceInitialized += OnSourceInitialized;
            Closed += OnWindowClosed;
            MouseLeftButtonDown += OnCapsuleMouseDown;
            MouseMove += OnCapsuleMouseMove;
            MouseLeftButtonUp += OnCapsuleMouseUp;
            LostMouseCapture += OnCapsuleLostMouseCapture;

            LoadInitialAntigravityCache();
            RenderPools(force: true);
            StartAntigravityLivePollingThread();
            StartCodexLivePollingThread();
            StartClaudeCodeLivePollingThread();
            StartCopilotLivePollingThread();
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
                            if (snap.Ok)
                            {
                                RecordBurnRateSamples(HostClient.Antigravity, snap);
                                SaveAntigravityCache(snap);
                            }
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
                    if (IsCodexRunning() || (_activeClient == HostClient.Copilot && HasVsCodeCodexExtension()))
                    {
                        QuotaSnapshot snap = _codexLiveClient.QueryLiveSnapshot();
                        if (snap != null && (snap.Ok || _codexSnapshot == null))
                        {
                            _codexSnapshot = snap;
                            _lastCodexPollUtc = DateTime.UtcNow;
                            if (snap.Ok) RecordBurnRateSamples(HostClient.Codex, snap);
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

        private void RefreshVsCodeInstalledExtensions()
        {
            if ((DateTime.UtcNow - _lastVsCodeExtScanUtc).TotalSeconds < 60) return;
            _lastVsCodeExtScanUtc = DateTime.UtcNow;
            bool hasCodex = false;
            bool hasClaude = false;
            bool hasCopilot = false;
            try
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string[] dirs = new string[]
                {
                    System.IO.Path.Combine(profile, ".vscode", "extensions"),
                    System.IO.Path.Combine(profile, ".vscode-insiders", "extensions")
                };
                foreach (string d in dirs)
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (string sub in Directory.GetDirectories(d))
                    {
                        string name = System.IO.Path.GetFileName(sub) ?? "";
                        if (name.IndexOf("openai.chatgpt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("openai.codex", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            hasCodex = true;
                        }
                        else if (name.IndexOf("anthropic.claude", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            hasClaude = true;
                        }
                        else if (name.IndexOf("github.copilot", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            hasCopilot = true;
                        }
                    }
                }
            }
            catch { }
            _vsCodeHasCodexExt = hasCodex;
            _vsCodeHasClaudeExt = hasClaude;
            _vsCodeHasCopilotExt = hasCopilot;
        }

        private bool HasVsCodeCodexExtension()
        {
            RefreshVsCodeInstalledExtensions();
            return _vsCodeHasCodexExt;
        }

        private QuotaSnapshot BuildVsCodeCombinedSnapshot()
        {
            // Mock 沙盒模式下保持纯粹 Copilot 快照，避免受本机扩展影响单元测试
            if (MockSandboxConfig.MockHost == HostClient.Copilot)
            {
                return _copilotSnapshot;
            }

            RefreshVsCodeInstalledExtensions();
            var merged = new List<QuotaPool>();

            QuotaSnapshot codexSnap = _codexSnapshot;
            if (_vsCodeHasCodexExt && codexSnap != null && codexSnap.Ok && codexSnap.Pools != null && codexSnap.Pools.Count > 0)
            {
                merged.Add(codexSnap.Pools[0]);
            }

            QuotaSnapshot claudeSnap = _claudeSnapshot;
            if (_vsCodeHasClaudeExt && claudeSnap != null && claudeSnap.Ok && claudeSnap.Pools != null && claudeSnap.Pools.Count > 0)
            {
                merged.Add(claudeSnap.Pools[0]);
            }

            QuotaSnapshot copSnap = _copilotSnapshot;
            bool includeCopilot = _vsCodeHasCopilotExt || merged.Count == 0;
            if (includeCopilot && copSnap != null && copSnap.Ok && copSnap.Pools != null && copSnap.Pools.Count > 0)
            {
                if (merged.Count > 0)
                {
                    // 已有 Codex / Claude 时仅保留 Copilot 主池，保持顶栏紧凑清爽
                    merged.Add(copSnap.Pools[0]);
                }
                else
                {
                    for (int i = 0; i < copSnap.Pools.Count; i++) merged.Add(copSnap.Pools[i]);
                }
            }

            if (merged.Count > 0)
            {
                return new QuotaSnapshot
                {
                    Ok = true,
                    FetchedAt = (copSnap != null && !string.IsNullOrEmpty(copSnap.FetchedAt))
                        ? copSnap.FetchedAt
                        : (codexSnap != null ? codexSnap.FetchedAt : DateTime.UtcNow.ToString("o")),
                    Pools = merged
                };
            }

            return copSnap ?? codexSnap;
        }

        private QuotaSnapshot GetSnapshotForClient(HostClient client)
        {
            if (client == HostClient.Codex) return _codexSnapshot;
            if (client == HostClient.ClaudeCode) return _claudeSnapshot;
            if (client == HostClient.Copilot) return BuildVsCodeCombinedSnapshot();
            return _antigravitySnapshot;
        }

        private DateTime GetLastPollUtcForClient(HostClient client)
        {
            if (client == HostClient.Codex) return _lastCodexPollUtc;
            if (client == HostClient.ClaudeCode) return _lastClaudePollUtc;
            if (client == HostClient.Copilot) return _lastCopilotPollUtc;
            return _lastAgPollUtc;
        }

        private void StartClaudeCodeLivePollingThread()
        {
            var thread = new Thread(() =>
            {
                while (!_stopBackground)
                {
                    if (_activeClient == HostClient.ClaudeCode || IsProcessAlive("claude") || MockSandboxConfig.MockHost == HostClient.ClaudeCode)
                    {
                        QuotaSnapshot snap = _claudeLiveClient.QueryLiveSnapshot();
                        if (snap != null && (snap.Ok || _claudeSnapshot == null || string.Equals(snap.Error, "CLAUDE_AUTH_REQUIRED", StringComparison.Ordinal)))
                        {
                            _claudeSnapshot = snap;
                            _lastClaudePollUtc = DateTime.UtcNow;
                            if (snap.Ok) RecordBurnRateSamples(HostClient.ClaudeCode, snap);
                            Dispatcher.BeginInvoke(new Action(() => RenderPools(force: false)));
                        }
                    }
                    _claudePollSignal.WaitOne(25000);
                }
            })
            {
                IsBackground = true,
                Name = "ClaudeCodeLiveQuotaPoller"
            };
            thread.Start();
        }

        private void StartCopilotLivePollingThread()
        {
            var thread = new Thread(() =>
            {
                while (!_stopBackground)
                {
                    if (_activeClient == HostClient.Copilot || IsProcessAlive("Code") || IsProcessAlive("Code - Insiders") || MockSandboxConfig.MockHost == HostClient.Copilot)
                    {
                        QuotaSnapshot snap = _copilotLiveClient.QueryLiveSnapshot();
                        if (snap != null && (snap.Ok || _copilotSnapshot == null || string.Equals(snap.Error, "COPILOT_AUTH_REQUIRED", StringComparison.Ordinal)))
                        {
                            _copilotSnapshot = snap;
                            _lastCopilotPollUtc = DateTime.UtcNow;
                            if (snap.Ok) RecordBurnRateSamples(HostClient.Copilot, snap);
                            Dispatcher.BeginInvoke(new Action(() => RenderPools(force: false)));
                        }
                    }
                    _copilotPollSignal.WaitOne(30000);
                }
            })
            {
                IsBackground = true,
                Name = "CopilotLiveQuotaPoller"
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
            HideHoverCard(immediate: true);
            DismissOnboardingCard(persist: false);
            DisposeTrayIcon();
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
                                    IsPointInsideVisual(_styleMechMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_styleGlassMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_styleTerminalMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_microModeMenuItem, clickX, clickY))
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
                            if (_langParentMenuItem != null && _langParentMenuItem.IsSubmenuOpen)
                            {
                                if (IsPointInsideVisual(_langAutoMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_langZhMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_langEnMenuItem, clickX, clickY))
                                {
                                    return;
                                }
                                var langPopup = _langParentMenuItem.Template != null
                                    ? _langParentMenuItem.Template.FindName("PART_Popup", _langParentMenuItem) as Popup
                                    : null;
                                if (langPopup != null && langPopup.Child != null && IsPointInsideVisual(langPopup.Child, clickX, clickY))
                                {
                                    return;
                                }
                            }
                            if (_subExpiryParentMenuItem != null && _subExpiryParentMenuItem.IsSubmenuOpen)
                            {
                                if (IsPointInsideVisual(_subAgMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_subCodexMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_subCopilotMenuItem, clickX, clickY) ||
                                    IsPointInsideVisual(_subClaudeMenuItem, clickX, clickY))
                                {
                                    return;
                                }
                                var subPopup = _subExpiryParentMenuItem.Template != null
                                    ? _subExpiryParentMenuItem.Template.FindName("PART_Popup", _subExpiryParentMenuItem) as Popup
                                    : null;
                                if (subPopup != null && subPopup.Child != null && IsPointInsideVisual(subPopup.Child, clickX, clickY))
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

        private static string NormalizeVisualStyle(string style)
        {
            if (string.Equals(style, "mechanical", StringComparison.OrdinalIgnoreCase)) return "mechanical";
            if (string.Equals(style, "glass", StringComparison.OrdinalIgnoreCase)) return "glass";
            if (string.Equals(style, "terminal", StringComparison.OrdinalIgnoreCase)) return "terminal";
            if (string.Equals(style, "micro", StringComparison.OrdinalIgnoreCase)) return "micro";
            return "ghost";
        }

        private string GetCurrentVisualStyle()
        {
            return _prefs != null ? NormalizeVisualStyle(_prefs.VisualStyle) : "ghost";
        }

        private string GetNextVisualStyle()
        {
            string cur = GetCurrentVisualStyle();
            if (cur == "ghost") return "mechanical";
            if (cur == "mechanical") return "glass";
            if (cur == "glass") return "terminal";
            if (cur == "terminal") return "micro";
            return "ghost";
        }

        private bool IsMicroStyle()
        {
            return GetCurrentVisualStyle() == "micro";
        }

        private bool IsMechanicalStyle()
        {
            return GetCurrentVisualStyle() == "mechanical";
        }

        private bool IsGlassStyle()
        {
            return GetCurrentVisualStyle() == "glass";
        }

        private bool IsTerminalStyle()
        {
            return GetCurrentVisualStyle() == "terminal";
        }

        private void RecordBurnRateSamples(HostClient client, QuotaSnapshot snap)
        {
            if (snap == null || !snap.Ok || snap.Pools == null) return;
            DateTime nowUtc = DateTime.UtcNow;
            DateTime cutoff = nowUtc.AddMinutes(-30);
            lock (_burnLock)
            {
                for (int i = 0; i < snap.Pools.Count; i++)
                {
                    QuotaPool p = snap.Pools[i];
                    if (p == null) continue;
                    string key = client.ToString() + ":" + (!string.IsNullOrWhiteSpace(p.Id) ? p.Id.Trim() : (p.Name ?? ("pool" + i)));
                    int pct = Math.Max(0, Math.Min(100, p.RemainingPercent));

                    List<BurnSample> list;
                    if (!_burnHistory.TryGetValue(key, out list))
                    {
                        list = new List<BurnSample>();
                        _burnHistory[key] = list;
                    }

                    // 若额度明显回升（说明刚满血重置），清空旧窗口重新计算
                    if (list.Count > 0 && pct > list[list.Count - 1].RemainingPercent + 2)
                    {
                        list.Clear();
                    }

                    list.Add(new BurnSample { Utc = nowUtc, RemainingPercent = pct });
                    while (list.Count > 1 && (list[0].Utc < cutoff || list.Count > 90))
                    {
                        list.RemoveAt(0);
                    }
                }
            }
        }

        private string TryFormatBurnRateForecast(HostClient client, QuotaPool pool, int index, out bool warnBeforeReset)
        {
            warnBeforeReset = false;
            if (pool == null) return null;
            int currentPct = Math.Max(0, Math.Min(100, pool.RemainingPercent));
            if (currentPct <= 0) return null;

            string key = client.ToString() + ":" + (!string.IsNullOrWhiteSpace(pool.Id) ? pool.Id.Trim() : (pool.Name ?? ("pool" + index)));
            BurnSample oldest;
            BurnSample newest;
            lock (_burnLock)
            {
                List<BurnSample> list;
                if (!_burnHistory.TryGetValue(key, out list) || list.Count < 2)
                {
                    return null;
                }
                oldest = list[0];
                newest = list[list.Count - 1];
            }

            double elapsedMin = (newest.Utc - oldest.Utc).TotalMinutes;
            int drop = oldest.RemainingPercent - currentPct;
            if (elapsedMin < 1.5 || drop < 1) return null;

            double pctPerMin = drop / elapsedMin;
            if (pctPerMin <= 0.0001) return null;

            double etaMin = currentPct / pctPerMin;
            if (etaMin < 1.0 || etaMin > 1440.0) return null;

            int pctPerHour = Math.Max(1, (int)Math.Round(pctPerMin * 60.0));
            if (!string.IsNullOrWhiteSpace(pool.ResetAtIso))
            {
                DateTime resetUtc;
                if (DateTime.TryParse(pool.ResetAtIso, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out resetUtc))
                {
                    double resetMin = (resetUtc - DateTime.UtcNow).TotalMinutes;
                    if (resetMin > 2.0 && etaMin < resetMin)
                    {
                        warnBeforeReset = true;
                    }
                }
            }

            int totalMin = Math.Max(1, (int)Math.Round(etaMin));
            int h = totalMin / 60;
            int m = totalMin % 60;
            string durStr;
            if (h > 0 && m > 0) durStr = h + "h " + m + "m";
            else if (h > 0) durStr = h + "h";
            else durStr = m + "m";

            if (I18n.IsChinese)
            {
                return "按当前速度约 " + durStr + " 后见底（-" + pctPerHour + "%/h）";
            }
            return "~" + durStr + " left at current pace (-" + pctPerHour + "%/h)";
        }

        private void BuildVisualTree()
        {
            // 预留适度外边距承载精密刻度模式的柔和投影与切换微缩放动画
            _outerGrid = new Grid { Margin = new Thickness(7, 5, 7, 8) };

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
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = transformGroup
            };

            _capsuleBorder.MouseEnter += (s, e) =>
            {
                _isHovered = true;
                ApplyTheme();
                ScheduleHoverCardShow();
            };
            _capsuleBorder.MouseLeave += (s, e) =>
            {
                _isHovered = false;
                ApplyTheme();
                HideHoverCard(immediate: false);
            };

            _poolsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _capsuleBorder.Child = _poolsPanel;
            _outerGrid.Children.Add(_capsuleBorder);
            Content = _outerGrid;

            ApplyTheme();
        }

        // 构建悬停 0.4s 滑出的「满血重置倒计时」极简微卡（鼠标穿透、不抢焦点、靠近底边自动向上翻转）
        private void BuildHoverCardPopup()
        {
            _hoverCardTranslate = new TranslateTransform(0, 0);
            _hoverCardContent = new StackPanel
            {
                Orientation = Orientation.Vertical
            };

            _hoverCardBorder = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 9, 12, 9),
                MinWidth = 220,
                Margin = new Thickness(6, 4, 6, 8),
                SnapsToDevicePixels = true,
                IsHitTestVisible = false,
                RenderTransform = _hoverCardTranslate,
                Child = _hoverCardContent,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 14,
                    ShadowDepth = 3,
                    Opacity = 0.30,
                    Direction = 270
                }
            };

            _hoverCardPopup = new Popup
            {
                Child = _hoverCardBorder,
                PlacementTarget = _capsuleBorder,
                Placement = PlacementMode.Bottom,
                VerticalOffset = 6,
                AllowsTransparency = true,
                Focusable = false,
                StaysOpen = true,
                IsHitTestVisible = false,
                PopupAnimation = PopupAnimation.None
            };
            if (_outerGrid != null)
            {
                _outerGrid.Children.Add(_hoverCardPopup);
            }

            _hoverShowTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(400)
            };
            _hoverShowTimer.Tick += (s, e) =>
            {
                _hoverShowTimer.Stop();
                if (_isHovered && !_isDragging && (_contextMenu == null || !_contextMenu.IsOpen))
                {
                    ShowHoverCard();
                }
            };
        }

        // ========== 系统托盘图标（零外部 .ico 依赖，单击召回/右键全菜单联动） ==========
        private void InitializeTrayIcon()
        {
            if (MockSandboxConfig.MockHost != HostClient.None) return;
            try
            {
                _trayMenu = BuildTrayContextMenu();
                IntPtr initHandle;
                Drawing.Icon initIcon = CreateCapsuleTrayIcon(-1, out initHandle);
                _trayIconHandle = initHandle;
                _lastTrayIconPercent = -1;
                _trayIcon = new WinForms.NotifyIcon
                {
                    Icon = initIcon,
                    Text = "Quota Capsule v" + UpdateChecker.CurrentVersion,
                    ContextMenuStrip = _trayMenu,
                    Visible = true
                };
                _trayIcon.MouseClick += (s, e) =>
                {
                    if (e.Button == WinForms.MouseButtons.Left)
                    {
                        Dispatcher.BeginInvoke(new Action(RecallCapsuleFromTray));
                    }
                };
                _trayIcon.DoubleClick += (s, e) =>
                {
                    Dispatcher.BeginInvoke(new Action(RecallCapsuleFromTray));
                };
                UpdateTrayTooltip();
            }
            catch
            {
            }
        }

        // 根据实时剩余额度百分比（0~100，-1 表示待机/加载中）动态绘制抗锯齿托盘进度圆环
        private Drawing.Icon CreateCapsuleTrayIcon(int percent, out IntPtr iconHandle)
        {
            using (var bmp = new Drawing.Bitmap(32, 32, Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (var g = Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Drawing.Color.Transparent);

                // 深色半透明底圆，确保在浅色与深色 Windows 任务栏上都清晰锐利
                using (var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(238, 17, 22, 30)))
                {
                    g.FillEllipse(bgBrush, 2, 2, 28, 28);
                }

                // 外圈低饱和微光轨道
                using (var trackPen = new Drawing.Pen(Drawing.Color.FromArgb(85, 148, 163, 184), 2.8f))
                {
                    g.DrawEllipse(trackPen, 5, 5, 22, 22);
                }

                Drawing.Color arcColor;
                Drawing.Color dotColor;
                if (percent < 0)
                {
                    // 待机/加载中：柔和天蓝色
                    arcColor = Drawing.Color.FromArgb(220, 96, 165, 250);
                    dotColor = Drawing.Color.FromArgb(255, 148, 163, 184);
                }
                else if (percent < 20)
                {
                    // 告急 (<20%)：暖珊瑚红
                    arcColor = Drawing.Color.FromArgb(255, 248, 113, 113);
                    dotColor = Drawing.Color.FromArgb(255, 248, 113, 113);
                }
                else if (percent < 50)
                {
                    // 偏低 (20%~49%)：琥珀黄
                    arcColor = Drawing.Color.FromArgb(255, 251, 191, 36);
                    dotColor = Drawing.Color.FromArgb(255, 251, 191, 36);
                }
                else
                {
                    // 充裕 (>=50%)：翡翠绿 + 中心柔蓝星点
                    arcColor = Drawing.Color.FromArgb(255, 52, 211, 153);
                    dotColor = Drawing.Color.FromArgb(255, 96, 165, 250);
                }

                if (percent < 0 || percent >= 100)
                {
                    using (var fullPen = new Drawing.Pen(arcColor, 3.0f))
                    {
                        g.DrawEllipse(fullPen, 5, 5, 22, 22);
                    }
                }
                else if (percent > 0)
                {
                    float sweep = Math.Max(6f, Math.Min(354f, percent * 3.6f));
                    using (var arcPen = new Drawing.Pen(arcColor, 3.0f))
                    {
                        arcPen.StartCap = Drawing.Drawing2D.LineCap.Round;
                        arcPen.EndCap = Drawing.Drawing2D.LineCap.Round;
                        g.DrawArc(arcPen, 5, 5, 22, 22, -90f, sweep);
                    }
                }

                // 中心状态星点
                using (var dotBrush = new Drawing.SolidBrush(dotColor))
                {
                    g.FillEllipse(dotBrush, 12.5f, 12.5f, 7f, 7f);
                }

                iconHandle = bmp.GetHicon();
                return Drawing.Icon.FromHandle(iconHandle);
            }
        }

        private void UpdateTrayIconForPercent(int percent)
        {
            if (_trayIcon == null) return;
            int clamped = percent < 0 ? -1 : Math.Max(0, Math.Min(100, percent));
            if (clamped == _lastTrayIconPercent) return;
            try
            {
                IntPtr newHandle;
                Drawing.Icon newIcon = CreateCapsuleTrayIcon(clamped, out newHandle);
                Drawing.Icon oldIcon = _trayIcon.Icon;
                IntPtr oldHandle = _trayIconHandle;

                _trayIcon.Icon = newIcon;
                _trayIconHandle = newHandle;
                _lastTrayIconPercent = clamped;

                if (oldIcon != null)
                {
                    try { oldIcon.Dispose(); } catch { }
                }
                if (oldHandle != IntPtr.Zero)
                {
                    try { NativeMethods.DestroyIcon(oldHandle); } catch { }
                }
            }
            catch
            {
            }
        }

        private WinForms.ContextMenuStrip BuildTrayContextMenu()
        {
            var menu = new WinForms.ContextMenuStrip();

            var locateItem = new WinForms.ToolStripMenuItem(I18n.T("召回并重置胶囊位置", "Locate & Reset Capsule"));
            locateItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(RecallCapsuleFromTray));

            var refreshItem = new WinForms.ToolStripMenuItem(I18n.T("立即刷新额度", "Refresh Now"));
            refreshItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
            {
                ThreadPool.QueueUserWorkItem(_ => _codexLiveClient.ResetProcess());
                _agPollSignal.Set();
                _codexPollSignal.Set();
                _claudePollSignal.Set();
                _copilotPollSignal.Set();
            }));

            var styleMenu = new WinForms.ToolStripMenuItem(I18n.T("外观风格", "Appearance"));
            var ghostItem = new WinForms.ToolStripMenuItem(I18n.T("无界融屏 (Ghost)", "Ghost HUD"));
            var mechItem = new WinForms.ToolStripMenuItem(I18n.T("精密刻度 (Mechanical)", "Mechanical LED"));
            var glassItem = new WinForms.ToolStripMenuItem(I18n.T("苹果玻璃 (Apple Glass)", "Apple Glass"));
            var termItem = new WinForms.ToolStripMenuItem(I18n.T("极客终端 (Terminal)", "Retro Terminal"));
            var microItem = new WinForms.ToolStripMenuItem(I18n.T("极微圆环 (Micro Rings)", "Micro Rings"));

            ghostItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchVisualStyleAnimated("ghost")));
            mechItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchVisualStyleAnimated("mechanical")));
            glassItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchVisualStyleAnimated("glass")));
            termItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchVisualStyleAnimated("terminal")));
            microItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchVisualStyleAnimated("micro")));

            styleMenu.DropDownItems.Add(ghostItem);
            styleMenu.DropDownItems.Add(mechItem);
            styleMenu.DropDownItems.Add(glassItem);
            styleMenu.DropDownItems.Add(termItem);
            styleMenu.DropDownItems.Add(microItem);

            var langMenu = new WinForms.ToolStripMenuItem(I18n.T("语言 (Language)", "Language"));
            var langAutoItem = new WinForms.ToolStripMenuItem(I18n.T("跟随系统 (Auto)", "Auto (System)"));
            var langZhItem = new WinForms.ToolStripMenuItem("简体中文");
            var langEnItem = new WinForms.ToolStripMenuItem("English");
            langAutoItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchLanguagePreference("auto")));
            langZhItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchLanguagePreference("zh")));
            langEnItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => SwitchLanguagePreference("en")));
            langMenu.DropDownItems.Add(langAutoItem);
            langMenu.DropDownItems.Add(langZhItem);
            langMenu.DropDownItems.Add(langEnItem);

            var subMenu = new WinForms.ToolStripMenuItem(I18n.T("订阅到期设置", "Subscription Expiry"));
            var subAgTray = new WinForms.ToolStripMenuItem("Antigravity");
            var subCodexTray = new WinForms.ToolStripMenuItem("Codex");
            var subCopilotTray = new WinForms.ToolStripMenuItem("Copilot");
            var subClaudeTray = new WinForms.ToolStripMenuItem("Claude Code");
            subAgTray.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => ShowSubscriptionExpiryDialog(HostClient.Antigravity)));
            subCodexTray.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => ShowSubscriptionExpiryDialog(HostClient.Codex)));
            subCopilotTray.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => ShowSubscriptionExpiryDialog(HostClient.Copilot)));
            subClaudeTray.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() => ShowSubscriptionExpiryDialog(HostClient.ClaudeCode)));
            subMenu.DropDownItems.Add(subAgTray);
            subMenu.DropDownItems.Add(subCodexTray);
            subMenu.DropDownItems.Add(subCopilotTray);
            subMenu.DropDownItems.Add(subClaudeTray);

            var alwaysShowItem = new WinForms.ToolStripMenuItem(I18n.T("始终显示（切软件不隐藏）", "Always Visible"));
            alwaysShowItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
            {
                _prefs.AlwaysShow = !_prefs.AlwaysShow;
                SavePrefs();
                SyncWindowVisibilityAndPosition();
            }));

            var guideItem = new WinForms.ToolStripMenuItem(I18n.T("显示使用指引", "Show Quick Guide"));
            guideItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
            {
                RecallCapsuleFromTray();
                ShowOnboardingCard();
            }));

            var updateItem = new WinForms.ToolStripMenuItem(I18n.T("检查更新 (v", "Check for Updates (v") + UpdateChecker.CurrentVersion + ")");
            updateItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(HandleUpdateMenuClick));

            var feedbackItem = new WinForms.ToolStripMenuItem(I18n.T("GitHub 反馈与主页", "GitHub Feedback"));
            feedbackItem.Click += (s, e) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "https://github.com/imgold2023-dot/quota-capsule/issues",
                        UseShellExecute = true
                    });
                }
                catch { }
            };

            var exitItem = new WinForms.ToolStripMenuItem(I18n.T("退出额度胶囊", "Quit Quota Capsule"));
            exitItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
            {
                ManualExitGuard.RecordManualExit();
                Application.Current.Shutdown();
            }));

            menu.Opening += (s, e) =>
            {
                string cur = GetCurrentVisualStyle();
                ghostItem.Checked = cur == "ghost";
                mechItem.Checked = cur == "mechanical";
                glassItem.Checked = cur == "glass";
                termItem.Checked = cur == "terminal";
                microItem.Checked = cur == "micro";
                string lp = I18n.NormalizePreference(_prefs != null ? _prefs.LanguagePreference : null);
                langAutoItem.Checked = lp == "auto";
                langZhItem.Checked = lp == "zh";
                langEnItem.Checked = lp == "en";
                alwaysShowItem.Checked = _prefs.AlwaysShow;
                subAgTray.Text = FormatSubscriptionMenuLabel(HostClient.Antigravity);
                subCodexTray.Text = FormatSubscriptionMenuLabel(HostClient.Codex);
                subCopilotTray.Text = FormatSubscriptionMenuLabel(HostClient.Copilot);
                subClaudeTray.Text = FormatSubscriptionMenuLabel(HostClient.ClaudeCode);
            };

            menu.Items.Add(locateItem);
            menu.Items.Add(refreshItem);
            menu.Items.Add(styleMenu);
            menu.Items.Add(subMenu);
            menu.Items.Add(langMenu);
            menu.Items.Add(alwaysShowItem);
            menu.Items.Add(guideItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(updateItem);
            menu.Items.Add(feedbackItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(exitItem);

            return menu;
        }

        private void RecallCapsuleFromTray()
        {
            try
            {
                ResetCurrentClientPosition();
                if (Visibility != Visibility.Visible)
                {
                    Visibility = Visibility.Visible;
                }
                // 如果当前未打开任何宿主窗口，把胶囊放到主屏右上安全区并提示一次，避免用户点击托盘后仍然看不到
                if (!_hasLastTargetRect)
                {
                    Rect work = SystemParameters.WorkArea;
                    UpdateLayout();
                    double w = ActualWidth > 10 ? ActualWidth : 220;
                    Left = Math.Max(work.Left + 16, work.Right - w - 120);
                    Top = work.Top + 12;
                }
                Topmost = true;
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    NativeMethods.SetWindowPos(
                        hwnd,
                        NativeMethods.HWND_TOPMOST,
                        0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
                }

                // 轻柔脉冲高亮一下，让视线瞬间锁定胶囊位置
                if (_capsuleBorder != null)
                {
                    var pulse = new DoubleAnimation(0.35, 1.0, TimeSpan.FromMilliseconds(320))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, pulse);
                }
            }
            catch
            {
            }
        }

        private void UpdateTrayTooltip()
        {
            if (_trayIcon == null) return;
            try
            {
                string tip = "Quota Capsule v" + UpdateChecker.CurrentVersion;
                int minPct = -1;
                QuotaSnapshot snap = GetSnapshotForClient(_activeClient);
                if (snap != null && snap.Ok && snap.Pools != null && snap.Pools.Count > 0)
                {
                    var sb = new StringBuilder();
                    sb.Append("Quota Capsule · ");
                    for (int i = 0; i < snap.Pools.Count; i++)
                    {
                        int pct = snap.Pools[i].RemainingPercent;
                        if (minPct < 0 || pct < minPct) minPct = pct;
                        if (i < 2)
                        {
                            if (i > 0) sb.Append(" | ");
                            sb.Append(snap.Pools[i].Name).Append(" ").Append(pct).Append("%");
                        }
                    }
                    tip = sb.ToString();
                }
                // NotifyIcon.Text 最长限制 63 字符
                if (tip.Length > 63) tip = tip.Substring(0, 60) + "...";
                _trayIcon.Text = tip;
                UpdateTrayIconForPercent(minPct);
            }
            catch
            {
            }
        }

        private void DisposeTrayIcon()
        {
            try
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
                if (_trayMenu != null)
                {
                    _trayMenu.Dispose();
                    _trayMenu = null;
                }
                if (_trayIconHandle != IntPtr.Zero)
                {
                    NativeMethods.DestroyIcon(_trayIconHandle);
                    _trayIconHandle = IntPtr.Zero;
                }
            }
            catch
            {
            }
        }

        // ========== 首次启动轻引导卡（3 条手势亮点，仅弹一次，零打扰自动淡出） ==========
        private void BuildOnboardingPopup()
        {
            _onboardingTranslate = new TranslateTransform(0, 0);
            _onboardingContent = new StackPanel { Orientation = Orientation.Vertical };

            _onboardingBorder = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 10, 13, 10),
                MaxWidth = 312,
                Margin = new Thickness(6, 4, 6, 8),
                SnapsToDevicePixels = true,
                RenderTransform = _onboardingTranslate,
                Child = _onboardingContent,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 16,
                    ShadowDepth = 4,
                    Opacity = 0.34,
                    Direction = 270
                }
            };

            _onboardingPopup = new Popup
            {
                Child = _onboardingBorder,
                PlacementTarget = _capsuleBorder,
                Placement = PlacementMode.Bottom,
                VerticalOffset = 8,
                AllowsTransparency = true,
                Focusable = false,
                StaysOpen = true,
                PopupAnimation = PopupAnimation.None
            };
            if (_outerGrid != null)
            {
                _outerGrid.Children.Add(_onboardingPopup);
            }

            _onboardingDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            _onboardingDelayTimer.Tick += (s, e) =>
            {
                _onboardingDelayTimer.Stop();
                if (!_onboardingShownThisSession && Visibility == Visibility.Visible)
                {
                    ShowOnboardingCard();
                }
            };

            _onboardingAutoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            _onboardingAutoHideTimer.Tick += (s, e) =>
            {
                _onboardingAutoHideTimer.Stop();
                DismissOnboardingCard(persist: true);
            };
        }

        private void ScheduleOnboardingIfNeeded()
        {
            if (MockSandboxConfig.ForceShowOnboarding)
            {
                if (_onboardingDelayTimer != null)
                {
                    _onboardingDelayTimer.Interval = TimeSpan.FromMilliseconds(220);
                    _onboardingDelayTimer.Start();
                }
                return;
            }
            if (MockSandboxConfig.MockHost != HostClient.None) return;
            if (_prefs != null && _prefs.HasSeenOnboarding) return;
            if (_onboardingDelayTimer != null)
            {
                _onboardingDelayTimer.Start();
            }
        }

        private void PopulateOnboardingCard()
        {
            if (_onboardingContent == null || _onboardingBorder == null) return;
            _onboardingContent.Children.Clear();

            bool dark = _isDarkTheme;
            _onboardingBorder.Background = new SolidColorBrush(dark
                ? Color.FromArgb(242, 22, 25, 32)
                : Color.FromArgb(246, 252, 253, 255));
            _onboardingBorder.BorderBrush = new SolidColorBrush(dark
                ? Color.FromArgb(72, 96, 165, 250)
                : Color.FromArgb(65, 59, 130, 246));

            var titleBrush = new SolidColorBrush(dark ? Color.FromRgb(241, 245, 249) : Color.FromRgb(15, 23, 42));
            var bodyBrush = new SolidColorBrush(dark ? Color.FromRgb(203, 213, 225) : Color.FromRgb(51, 65, 85));
            var accentBrush = new SolidColorBrush(dark ? Color.FromRgb(96, 165, 250) : Color.FromRgb(37, 99, 235));
            var subBrush = new SolidColorBrush(dark ? Color.FromRgb(148, 163, 184) : Color.FromRgb(100, 116, 139));

            var titleRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 6) };
            var verTag = new TextBlock
            {
                Text = "v" + UpdateChecker.CurrentVersion,
                FontSize = 10,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = accentBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(verTag, Dock.Right);
            titleRow.Children.Add(verTag);
            titleRow.Children.Add(new TextBlock
            {
                Text = I18n.T("✨ Quota Capsule 已就绪", "✨ Quota Capsule Ready"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = titleBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            _onboardingContent.Children.Add(titleRow);

            string[] tips = new string[]
            {
                I18n.T("• 双击胶囊：循环切换 5 套视觉风格", "• Double-click: Cycle 5 visual styles"),
                I18n.T("• 悬停 0.4s：查看满血重置倒计时与消耗预警", "• Hover 0.4s: Reset countdown & burn-rate"),
                I18n.T("• 拖边竖排：找不到时点右下角托盘图标召回", "• Drag to edge: Vertical dock · Tray to locate")
            };
            for (int i = 0; i < tips.Length; i++)
            {
                _onboardingContent.Children.Add(new TextBlock
                {
                    Text = tips[i],
                    FontSize = 10.5,
                    FontFamily = new FontFamily("Segoe UI"),
                    Foreground = bodyBrush,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, i == 0 ? 0 : 3, 0, 0)
                });
            }

            var footer = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 8, 0, 0) };
            var gotItBtn = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 3, 10, 3),
                Background = new SolidColorBrush(dark ? Color.FromArgb(46, 96, 165, 250) : Color.FromArgb(30, 37, 99, 235)),
                BorderBrush = new SolidColorBrush(dark ? Color.FromArgb(90, 96, 165, 250) : Color.FromArgb(75, 37, 99, 235)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Child = new TextBlock
                {
                    Text = I18n.T("知道了", "Got it"),
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    FontFamily = new FontFamily("Segoe UI"),
                    Foreground = accentBrush
                }
            };
            gotItBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                DismissOnboardingCard(persist: true);
            };
            DockPanel.SetDock(gotItBtn, Dock.Right);
            footer.Children.Add(gotItBtn);
            footer.Children.Add(new TextBlock
            {
                Text = I18n.T("右键胶囊可调更多设置", "Right-click for more options"),
                FontSize = 9.5,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = subBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            _onboardingContent.Children.Add(footer);
        }

        private void ShowOnboardingCard()
        {
            if (_onboardingPopup == null || _onboardingBorder == null) return;
            HideHoverCard(immediate: true);
            PopulateOnboardingCard();

            Rect workArea = SystemParameters.WorkArea;
            bool flipAbove = (Top + ActualHeight + 150) > workArea.Bottom;
            _onboardingPopup.Placement = flipAbove ? PlacementMode.Top : PlacementMode.Bottom;
            _onboardingPopup.VerticalOffset = flipAbove ? -8 : 8;

            _onboardingBorder.BeginAnimation(UIElement.OpacityProperty, null);
            _onboardingTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            _onboardingBorder.Opacity = 0.0;
            _onboardingTranslate.Y = flipAbove ? 6.0 : -6.0;
            _onboardingPopup.IsOpen = true;
            _onboardingShownThisSession = true;

            var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var slideIn = new DoubleAnimation(flipAbove ? 6.0 : -6.0, 0.0, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _onboardingBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            _onboardingTranslate.BeginAnimation(TranslateTransform.YProperty, slideIn);

            if (!MockSandboxConfig.ForceShowOnboarding && _onboardingAutoHideTimer != null)
            {
                _onboardingAutoHideTimer.Stop();
                _onboardingAutoHideTimer.Start();
            }
        }

        private void DismissOnboardingCard(bool persist)
        {
            if (_onboardingDelayTimer != null) _onboardingDelayTimer.Stop();
            if (_onboardingAutoHideTimer != null) _onboardingAutoHideTimer.Stop();
            if (persist && _prefs != null && !_prefs.HasSeenOnboarding && MockSandboxConfig.MockHost == HostClient.None)
            {
                _prefs.HasSeenOnboarding = true;
                SavePrefs();
            }
            if (_onboardingPopup != null && _onboardingPopup.IsOpen)
            {
                _onboardingPopup.IsOpen = false;
            }
        }

        private void ScheduleHoverCardShow()
        {
            if (_isDragging || (_contextMenu != null && _contextMenu.IsOpen)) return;
            if (_hoverShowTimer == null) return;
            _hoverShowTimer.Stop();
            _hoverShowTimer.Start();
        }

        private void ShowHoverCard()
        {
            if (_hoverCardPopup == null || _hoverCardBorder == null) return;
            DismissOnboardingCard(persist: true);
            PopulateHoverCard();

            _hoverCardBorder.BeginAnimation(UIElement.OpacityProperty, null);
            _hoverCardTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            _hoverCardBorder.Opacity = 0.2;
            _hoverCardTranslate.Y = -4.0;

            _hoverCardPopup.IsOpen = true;

            var popSrc = PresentationSource.FromVisual(_hoverCardBorder) as HwndSource;
            if (popSrc != null && popSrc.Handle != IntPtr.Zero)
            {
                int popEx = NativeMethods.GetWindowLong(popSrc.Handle, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLong(
                    popSrc.Handle,
                    NativeMethods.GWL_EXSTYLE,
                    popEx | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TRANSPARENT
                );
                NativeMethods.SetWindowPos(
                    popSrc.Handle,
                    NativeMethods.HWND_TOPMOST,
                    0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                );
            }

            var dur = TimeSpan.FromMilliseconds(170);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var opAnim = new DoubleAnimation(0.2, 1.0, dur) { EasingFunction = ease };
            var yAnim = new DoubleAnimation(-4.0, 0.0, dur) { EasingFunction = ease };
            opAnim.Completed += (s, e) =>
            {
                _hoverCardBorder.BeginAnimation(UIElement.OpacityProperty, null);
                _hoverCardTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                _hoverCardBorder.Opacity = 1.0;
                _hoverCardTranslate.Y = 0.0;
            };
            _hoverCardBorder.BeginAnimation(UIElement.OpacityProperty, opAnim);
            _hoverCardTranslate.BeginAnimation(TranslateTransform.YProperty, yAnim);
        }

        private void HideHoverCard(bool immediate)
        {
            if (_hoverShowTimer != null) _hoverShowTimer.Stop();
            if (_hoverCardPopup == null || !_hoverCardPopup.IsOpen) return;

            if (immediate)
            {
                _hoverCardBorder.BeginAnimation(UIElement.OpacityProperty, null);
                _hoverCardTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                _hoverCardPopup.IsOpen = false;
                return;
            }

            var dur = TimeSpan.FromMilliseconds(120);
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            var fade = new DoubleAnimation(_hoverCardBorder.Opacity, 0.0, dur) { EasingFunction = ease };
            fade.Completed += (s, e) =>
            {
                if (!_isHovered && _hoverCardPopup != null)
                {
                    _hoverCardPopup.IsOpen = false;
                }
            };
            _hoverCardBorder.BeginAnimation(UIElement.OpacityProperty, fade);
            _hoverCardTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(_hoverCardTranslate.Y, -3.0, dur) { EasingFunction = ease });
        }

        private void PopulateHoverCard()
        {
            _hoverCardContent.Children.Clear();

            _hoverCardBorder.Background = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(246, 24, 25, 30)
                : Color.FromArgb(250, 252, 252, 254));
            _hoverCardBorder.BorderBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(40, 255, 255, 255)
                : Color.FromArgb(28, 0, 0, 0));

            var titleBrush = new SolidColorBrush(_isDarkTheme ? Color.FromRgb(166, 170, 184) : Color.FromRgb(92, 96, 108));
            var mutedBrush = new SolidColorBrush(_isDarkTheme ? Color.FromRgb(112, 116, 130) : Color.FromRgb(140, 144, 158));
            var nameBrush = new SolidColorBrush(_isDarkTheme ? Color.FromRgb(234, 236, 242) : Color.FromRgb(26, 28, 34));
            var sepBrush = new SolidColorBrush(_isDarkTheme ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(18, 0, 0, 0));
            var badgeBg = new SolidColorBrush(_isDarkTheme ? Color.FromArgb(18, 255, 255, 255) : Color.FromArgb(12, 0, 0, 0));

            QuotaSnapshot snap = GetSnapshotForClient(_activeClient);
            DateTime lastSync = GetLastPollUtcForClient(_activeClient);

            // 顶行：客户端名 + 同步时间
            var topGrid = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string clientHeaderText;
            if (_activeClient == HostClient.Codex) clientHeaderText = I18n.T("CODEX 额度详情", "CODEX QUOTA");
            else if (_activeClient == HostClient.ClaudeCode) clientHeaderText = I18n.T("CLAUDE CODE 额度详情", "CLAUDE CODE QUOTA");
            else if (_activeClient == HostClient.Copilot)
            {
                bool multiVsCode = MockSandboxConfig.MockHost != HostClient.Copilot && (_vsCodeHasCodexExt || _vsCodeHasClaudeExt);
                clientHeaderText = multiVsCode
                    ? I18n.T("VS CODE 额度详情", "VS CODE QUOTA")
                    : I18n.T("GITHUB COPILOT 额度详情", "GITHUB COPILOT QUOTA");
            }
            else clientHeaderText = I18n.T("ANTIGRAVITY 额度详情", "ANTIGRAVITY QUOTA");

            var clientTitle = new TextBlock
            {
                Text = clientHeaderText,
                FontFamily = UiFont,
                FontSize = 10.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = titleBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(clientTitle, 0);
            topGrid.Children.Add(clientTitle);

            var syncTb = new TextBlock
            {
                Text = FormatSyncAgo(lastSync, snap != null ? snap.FetchedAt : null),
                FontFamily = UiFont,
                FontSize = 9.8,
                Foreground = mutedBrush,
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(syncTb, 1);
            topGrid.Children.Add(syncTb);
            _hoverCardContent.Children.Add(topGrid);

            _hoverCardContent.Children.Add(new Border { Height = 1, Background = sepBrush, Margin = new Thickness(0, 0, 0, 7) });

            if (snap == null || !snap.Ok || snap.Pools == null || snap.Pools.Count == 0)
            {
                _hoverCardContent.Children.Add(new TextBlock
                {
                    Text = I18n.T("正在从官方通道同步实时额度与重置时间…", "Syncing live quota and reset schedule…"),
                    FontFamily = UiFont,
                    FontSize = 11,
                    Foreground = mutedBrush
                });
                AppendHoverCardSubscriptionSection(titleBrush, mutedBrush, nameBrush, sepBrush, badgeBg);
                return;
            }

            for (int i = 0; i < snap.Pools.Count; i++)
            {
                QuotaPool pool = snap.Pools[i];
                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                Color accent = GetAccentColor(pool.Status);
                string poolName = string.IsNullOrWhiteSpace(pool.Name) ? "Model" : pool.Name.Trim();

                var itemStack = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Margin = new Thickness(0, i == 0 ? 0 : 7, 0, 0)
                };

                var mainGrid = new Grid();
                mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var leftRow = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var iconWrap = new Border
                {
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = CreateBrandVectorIcon(poolName, GetPoolBrandBrush(poolName))
                };
                leftRow.Children.Add(iconWrap);
                leftRow.Children.Add(new TextBlock
                {
                    Text = poolName,
                    FontFamily = UiFont,
                    FontSize = 11.8,
                    FontWeight = FontWeights.Medium,
                    Foreground = nameBrush,
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                var pctTb = new TextBlock
                {
                    Text = clamped + "%",
                    FontFamily = DisplayFont,
                    FontSize = 12.2,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(accent),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(pctTb, FontNumeralAlignment.Tabular);
                leftRow.Children.Add(pctTb);
                Grid.SetColumn(leftRow, 0);
                mainGrid.Children.Add(leftRow);

                // 右侧：满血重置倒计时胶囊标签
                string resetText = FormatResetCountdown(pool.ResetAtIso, clamped);
                var resetBadge = new Border
                {
                    Background = badgeBg,
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = resetText,
                        FontFamily = UiFont,
                        FontSize = 10.2,
                        Foreground = clamped < 20 ? new SolidColorBrush(accent) : titleBrush,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Grid.SetColumn(resetBadge, 1);
                mainGrid.Children.Add(resetBadge);
                itemStack.Children.Add(mainGrid);

                // 次级窗口（周池或 5h 窗口补充信息与重置倒计时）
                if (!string.IsNullOrWhiteSpace(pool.SecondaryLabel) || !string.IsNullOrWhiteSpace(pool.SecondaryNote) || !string.IsNullOrWhiteSpace(pool.SecondaryResetAtIso))
                {
                    string secReset = !string.IsNullOrWhiteSpace(pool.SecondaryResetAtIso)
                        ? FormatResetCountdown(pool.SecondaryResetAtIso, 0)
                        : "";
                    string secLine;
                    if (!string.IsNullOrWhiteSpace(pool.SecondaryLabel))
                    {
                        secLine = !string.IsNullOrEmpty(secReset)
                            ? (pool.SecondaryLabel + " · " + secReset)
                            : pool.SecondaryLabel;
                    }
                    else
                    {
                        string secPctStr = !string.IsNullOrWhiteSpace(pool.SecondaryNote)
                            ? pool.SecondaryNote.TrimStart('/')
                            : "";
                        secLine = !string.IsNullOrEmpty(secPctStr) && !string.IsNullOrEmpty(secReset)
                            ? (I18n.T("周池剩余 ", "Weekly ") + secPctStr + " · " + secReset)
                            : (!string.IsNullOrEmpty(secReset)
                                ? (I18n.T("周池 · ", "Weekly · ") + secReset)
                                : (I18n.T("周期 ", "Window ") + secPctStr));
                    }

                    itemStack.Children.Add(new TextBlock
                    {
                        Text = secLine,
                        FontFamily = UiFont,
                        FontSize = 9.8,
                        Foreground = mutedBrush,
                        Margin = new Thickness(17, 2.5, 0, 0)
                    });
                }

                // 实时消耗速率预测（Burn Rate）
                bool warnBeforeReset;
                string burnLine = TryFormatBurnRateForecast(_activeClient, pool, i, out warnBeforeReset);
                if (!string.IsNullOrEmpty(burnLine))
                {
                    Brush burnBrush = warnBeforeReset
                        ? new SolidColorBrush(_isDarkTheme ? Color.FromRgb(245, 186, 84) : Color.FromRgb(196, 124, 14))
                        : mutedBrush;
                    itemStack.Children.Add(new TextBlock
                    {
                        Text = burnLine,
                        FontFamily = UiFont,
                        FontSize = 9.7,
                        FontWeight = warnBeforeReset ? FontWeights.Medium : FontWeights.Normal,
                        Foreground = burnBrush,
                        Margin = new Thickness(17, 2.2, 0, 0)
                    });
                }

                _hoverCardContent.Children.Add(itemStack);
            }

            AppendHoverCardSubscriptionSection(titleBrush, mutedBrush, nameBrush, sepBrush, badgeBg);

            _hoverCardContent.Children.Add(new Border { Height = 1, Background = sepBrush, Margin = new Thickness(0, 8, 0, 5) });
            _hoverCardContent.Children.Add(new TextBlock
            {
                Text = I18n.T("左键拖拽贴边 · 双击切风格 · 右键更多", "Drag to snap · Double-click style · Right-click menu"),
                FontFamily = UiFont,
                FontSize = 9.4,
                Foreground = mutedBrush
            });
        }

        private QuotaSnapshot GetRawSnapshotForClient(HostClient client)
        {
            if (client == HostClient.Codex) return _codexSnapshot;
            if (client == HostClient.ClaudeCode) return _claudeSnapshot;
            if (client == HostClient.Copilot) return _copilotSnapshot;
            return _antigravitySnapshot;
        }

        private List<HostClient> GetEffectiveClientsForActiveHost()
        {
            var list = new List<HostClient>();
            if (_activeClient == HostClient.Copilot && MockSandboxConfig.MockHost != HostClient.Copilot && (_vsCodeHasCodexExt || _vsCodeHasClaudeExt))
            {
                if (_vsCodeHasCodexExt) list.Add(HostClient.Codex);
                if (_vsCodeHasClaudeExt) list.Add(HostClient.ClaudeCode);
                if (_vsCodeHasCopilotExt || list.Count == 0) list.Add(HostClient.Copilot);
                return list;
            }
            list.Add(_activeClient == HostClient.None ? HostClient.Antigravity : _activeClient);
            return list;
        }

        private SubscriptionExpiryInfo EvaluateClientSubscription(HostClient client)
        {
            return SubscriptionExpiryService.Evaluate(client, GetRawSnapshotForClient(client), _prefs, DateTime.Now);
        }

        private SubscriptionExpiryInfo GetUrgentSubscriptionForActiveClient()
        {
            List<HostClient> clients = GetEffectiveClientsForActiveHost();
            SubscriptionExpiryInfo best = null;
            for (int i = 0; i < clients.Count; i++)
            {
                SubscriptionExpiryInfo info = EvaluateClientSubscription(clients[i]);
                if (info != null && info.ShowCapsuleBadge)
                {
                    if (best == null || info.DaysRemaining < best.DaysRemaining)
                    {
                        best = info;
                    }
                }
            }
            return best;
        }

        private void AppendHoverCardSubscriptionSection(
            Brush titleBrush,
            Brush mutedBrush,
            Brush nameBrush,
            Brush sepBrush,
            Brush badgeBg)
        {
            List<HostClient> clients = GetEffectiveClientsForActiveHost();
            bool multiClient = clients.Count > 1;
            var configured = new List<SubscriptionExpiryInfo>();
            for (int i = 0; i < clients.Count; i++)
            {
                SubscriptionExpiryInfo info = EvaluateClientSubscription(clients[i]);
                if (info != null && info.HasExpiry)
                {
                    configured.Add(info);
                }
            }

            _hoverCardContent.Children.Add(new Border { Height = 1, Background = sepBrush, Margin = new Thickness(0, 8, 0, 6) });

            if (configured.Count == 0)
            {
                string planHint = "";
                if (!multiClient && clients.Count == 1)
                {
                    SubscriptionExpiryInfo single = EvaluateClientSubscription(clients[0]);
                    if (single != null && !string.IsNullOrWhiteSpace(single.PlanName) && !string.Equals(single.PlanName, "Free", StringComparison.OrdinalIgnoreCase))
                    {
                        planHint = " (" + single.PlanName + ")";
                    }
                }
                _hoverCardContent.Children.Add(new TextBlock
                {
                    Text = I18n.T("订阅到期日" + planHint + " · 右键菜单可设置", "Subscription expiry" + planHint + " · Right-click to set"),
                    FontFamily = UiFont,
                    FontSize = 9.7,
                    Foreground = mutedBrush
                });
                return;
            }

            for (int i = 0; i < configured.Count; i++)
            {
                SubscriptionExpiryInfo info = configured[i];
                var rowGrid = new Grid { Margin = new Thickness(0, i == 0 ? 0 : 5, 0, 0) };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                string leftTitle = multiClient
                    ? (SubscriptionExpiryService.GetClientShortTitle(info.Client) + I18n.T(" 订阅", " Sub"))
                    : I18n.T("订阅有效期", "Subscription");

                if (!string.IsNullOrWhiteSpace(info.PlanName) && !string.Equals(info.PlanName, "Free", StringComparison.OrdinalIgnoreCase))
                {
                    leftTitle += " · " + info.PlanName;
                }
                if (info.IsManual && info.MonthlyAutoRoll)
                {
                    leftTitle += I18n.T(" (按月)", " (Monthly)");
                }

                var leftTb = new TextBlock
                {
                    Text = leftTitle,
                    FontFamily = UiFont,
                    FontSize = 10.2,
                    Foreground = titleBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(leftTb, 0);
                rowGrid.Children.Add(leftTb);

                Brush pillFg;
                Brush pillBg;
                Brush pillBorder;
                if (string.Equals(info.Severity, "critical", StringComparison.Ordinal))
                {
                    Color c = GetAccentColor("critical");
                    pillFg = new SolidColorBrush(c);
                    pillBg = new SolidColorBrush(Color.FromArgb(_isDarkTheme ? (byte)36 : (byte)24, c.R, c.G, c.B));
                    pillBorder = new SolidColorBrush(Color.FromArgb(_isDarkTheme ? (byte)96 : (byte)76, c.R, c.G, c.B));
                }
                else if (string.Equals(info.Severity, "warning", StringComparison.Ordinal))
                {
                    Color w = GetAccentColor("warning");
                    pillFg = new SolidColorBrush(w);
                    pillBg = new SolidColorBrush(Color.FromArgb(_isDarkTheme ? (byte)34 : (byte)24, w.R, w.G, w.B));
                    pillBorder = new SolidColorBrush(Color.FromArgb(_isDarkTheme ? (byte)92 : (byte)72, w.R, w.G, w.B));
                }
                else
                {
                    pillFg = nameBrush;
                    pillBg = badgeBg;
                    pillBorder = Brushes.Transparent;
                }

                var pill = new Border
                {
                    Background = pillBg,
                    BorderBrush = pillBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(6, 1.8, 6, 1.8),
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = info.DetailText,
                        FontFamily = UiFont,
                        FontSize = 10.0,
                        FontWeight = info.ShowCapsuleBadge ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = pillFg,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Grid.SetColumn(pill, 1);
                rowGrid.Children.Add(pill);
                _hoverCardContent.Children.Add(rowGrid);
            }
        }

        private string FormatSubscriptionMenuLabel(HostClient client)
        {
            string baseName = SubscriptionExpiryService.GetClientShortTitle(client);
            SubscriptionExpiryInfo info = EvaluateClientSubscription(client);
            if (info != null && info.HasExpiry)
            {
                string src = info.IsManual
                    ? (info.MonthlyAutoRoll ? I18n.T("按月", "Monthly") : I18n.T("手动", "Manual"))
                    : I18n.T("自动", "Auto");
                return baseName + " (" + info.DetailText + " · " + src + ")";
            }
            return baseName + I18n.T(" (点击设置…)", " (Set expiry…)");
        }

        private void ShowSubscriptionExpiryDialog(HostClient targetClient)
        {
            if (_isExpiryDialogOpen) return;
            _isExpiryDialogOpen = true;
            HideHoverCard(immediate: true);
            DismissOnboardingCard(persist: true);
            if (_contextMenu != null && _contextMenu.IsOpen) _contextMenu.IsOpen = false;

            try
            {
                bool dark = _isDarkTheme;
                Color winBgColor = dark ? Color.FromRgb(22, 24, 30) : Color.FromRgb(250, 251, 254);
                Color borderColor = dark ? Color.FromArgb(62, 255, 255, 255) : Color.FromArgb(38, 15, 23, 42);
                var titleBrush = new SolidColorBrush(dark ? Color.FromRgb(241, 245, 249) : Color.FromRgb(15, 23, 42));
                var subBrush = new SolidColorBrush(dark ? Color.FromRgb(148, 163, 184) : Color.FromRgb(100, 116, 139));
                var inputBg = new SolidColorBrush(dark ? Color.FromRgb(32, 35, 44) : Color.FromRgb(255, 255, 255));
                var inputBorder = new SolidColorBrush(dark ? Color.FromArgb(64, 255, 255, 255) : Color.FromArgb(52, 15, 23, 42));
                var accentColor = dark ? Color.FromRgb(56, 189, 248) : Color.FromRgb(37, 99, 235);
                var accentBrush = new SolidColorBrush(accentColor);

                string clientTitle = SubscriptionExpiryService.GetClientShortTitle(targetClient);
                ManualSubscriptionEntry existingManual = SubscriptionExpiryService.GetManualEntry(_prefs, targetClient);
                QuotaSnapshot rawSnap = GetRawSnapshotForClient(targetClient);

                // 检查是否存在官方自动读取到的到期状态（供提示和默认初值参考）
                CapsulePrefs emptyPrefs = new CapsulePrefs();
                SubscriptionExpiryInfo autoInfo = SubscriptionExpiryService.Evaluate(targetClient, rawSnap, emptyPrefs, DateTime.Now);

                DateTime initialDate = DateTime.Now.Date.AddMonths(1);
                bool initialMonthly = true;
                DateTime parsedManual;
                if (existingManual != null && SubscriptionExpiryService.TryParseLocalCalendarDate(existingManual.ExpiryDate, out parsedManual))
                {
                    initialDate = existingManual.MonthlyAutoRoll
                        ? SubscriptionExpiryService.RollForwardMonthly(parsedManual, DateTime.Now.Date)
                        : parsedManual;
                    initialMonthly = existingManual.MonthlyAutoRoll;
                }
                else if (autoInfo != null && autoInfo.HasExpiry)
                {
                    initialDate = autoInfo.TargetDateLocal;
                }

                var dlg = new Window
                {
                    Title = I18n.T("订阅到期设置 - ", "Subscription Expiry - ") + clientTitle,
                    Width = 344,
                    SizeToContent = SizeToContent.Height,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    ResizeMode = ResizeMode.NoResize,
                    Topmost = true,
                    ShowInTaskbar = false,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                var rootBorder = new Border
                {
                    CornerRadius = new CornerRadius(13),
                    Background = new SolidColorBrush(winBgColor),
                    BorderBrush = new SolidColorBrush(borderColor),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(14),
                    Padding = new Thickness(18, 15, 18, 15),
                    SnapsToDevicePixels = true,
                    Effect = new DropShadowEffect
                    {
                        Color = Colors.Black,
                        BlurRadius = 22,
                        ShadowDepth = 6,
                        Opacity = dark ? 0.55 : 0.22,
                        Direction = 270
                    }
                };

                var stack = new StackPanel { Orientation = Orientation.Vertical };

                // 顶部标题栏（支持拖动）
                var headerBar = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent };
                headerBar.MouseLeftButtonDown += (s, e) => { try { dlg.DragMove(); } catch { } };
                var closeLbl = new TextBlock
                {
                    Text = "✕",
                    FontFamily = UiFont,
                    FontSize = 12,
                    Foreground = subBrush,
                    Cursor = Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(4, 0, 0, 0)
                };
                closeLbl.MouseLeftButtonDown += (s, e) => { e.Handled = true; dlg.Close(); };
                DockPanel.SetDock(closeLbl, Dock.Right);
                headerBar.Children.Add(closeLbl);
                headerBar.Children.Add(new TextBlock
                {
                    Text = clientTitle + " · " + I18n.T("订阅到期日", "Subscription Expiry"),
                    FontFamily = UiFont,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = titleBrush,
                    VerticalAlignment = VerticalAlignment.Center
                });
                stack.Children.Add(headerBar);

                if (autoInfo != null && autoInfo.HasExpiry)
                {
                    stack.Children.Add(new Border
                    {
                        CornerRadius = new CornerRadius(7),
                        Background = new SolidColorBrush(dark ? Color.FromArgb(26, 56, 189, 248) : Color.FromArgb(18, 37, 99, 235)),
                        Padding = new Thickness(9, 6, 9, 6),
                        Margin = new Thickness(0, 0, 0, 10),
                        Child = new TextBlock
                        {
                            Text = I18n.T(
                                "已自动识别官方订阅：" + autoInfo.DetailText + "。手动保存将优先使用你的设定。",
                                "Auto-detected official status: " + autoInfo.DetailText + ". Saving overrides it."),
                            FontFamily = UiFont,
                            FontSize = 10.2,
                            Foreground = accentBrush,
                            TextWrapping = TextWrapping.Wrap
                        }
                    });
                }

                stack.Children.Add(new TextBlock
                {
                    Text = I18n.T("到期日期 (YYYY-MM-DD)", "Expiry Date (YYYY-MM-DD)"),
                    FontFamily = UiFont,
                    FontSize = 10.5,
                    Foreground = subBrush,
                    Margin = new Thickness(0, 0, 0, 5)
                });

                var inputRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var dateBox = new TextBox
                {
                    Text = initialDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    FontFamily = MonoFont,
                    FontSize = 12,
                    Foreground = titleBrush,
                    Background = inputBg,
                    BorderBrush = inputBorder,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(8, 5, 8, 5),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(dateBox, 0);
                inputRow.Children.Add(dateBox);

                var picker = new DatePicker
                {
                    SelectedDate = initialDate,
                    Width = 30,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = I18n.T("从日历选择", "Pick from calendar")
                };
                Grid.SetColumn(picker, 1);
                inputRow.Children.Add(picker);
                stack.Children.Add(inputRow);

                // 快捷填充芯片：+7 天 / +1 个月 / +1 年
                var quickPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
                Tuple<string, Func<DateTime>>[] quickActions = new Tuple<string, Func<DateTime>>[]
                {
                    Tuple.Create(I18n.T("+7 天", "+7d"), (Func<DateTime>)(() => DateTime.Now.Date.AddDays(7))),
                    Tuple.Create(I18n.T("+1 个月", "+1 mo"), (Func<DateTime>)(() => DateTime.Now.Date.AddMonths(1))),
                    Tuple.Create(I18n.T("+1 年", "+1 yr"), (Func<DateTime>)(() => DateTime.Now.Date.AddYears(1)))
                };
                for (int q = 0; q < quickActions.Length; q++)
                {
                    var qa = quickActions[q];
                    var chip = new Border
                    {
                        CornerRadius = new CornerRadius(5),
                        Background = new SolidColorBrush(dark ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(14, 15, 23, 42)),
                        BorderBrush = inputBorder,
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(8, 3, 8, 3),
                        Margin = new Thickness(q == 0 ? 0 : 6, 0, 0, 0),
                        Cursor = Cursors.Hand,
                        Child = new TextBlock
                        {
                            Text = qa.Item1,
                            FontFamily = UiFont,
                            FontSize = 10.2,
                            Foreground = titleBrush
                        }
                    };
                    chip.MouseLeftButtonDown += (s, e) =>
                    {
                        e.Handled = true;
                        DateTime d = qa.Item2();
                        dateBox.Text = d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    };
                    quickPanel.Children.Add(chip);
                }
                stack.Children.Add(quickPanel);

                var monthlyCheck = new CheckBox
                {
                    IsChecked = initialMonthly,
                    Margin = new Thickness(0, 0, 0, 8),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    Content = new TextBlock
                    {
                        Text = I18n.T("到期后按月自动顺延（包月自动续费推荐）", "Auto-roll monthly after expiry"),
                        FontFamily = UiFont,
                        FontSize = 10.8,
                        Foreground = titleBrush
                    }
                };
                stack.Children.Add(monthlyCheck);

                var previewTb = new TextBlock
                {
                    FontFamily = UiFont,
                    FontSize = 10.6,
                    FontWeight = FontWeights.Medium,
                    Foreground = accentBrush,
                    Margin = new Thickness(0, 0, 0, 12)
                };
                stack.Children.Add(previewTb);

                bool syncingDate = false;
                Action updatePreview = () =>
                {
                    DateTime d;
                    if (!SubscriptionExpiryService.TryParseLocalCalendarDate(dateBox.Text, out d))
                    {
                        previewTb.Text = I18n.T("请输入有效日期，例如 2027-01-15", "Enter a valid date, e.g. 2027-01-15");
                        previewTb.Foreground = new SolidColorBrush(GetAccentColor("critical"));
                        return;
                    }
                    bool roll = monthlyCheck.IsChecked == true;
                    DateTime eff = roll ? SubscriptionExpiryService.RollForwardMonthly(d, DateTime.Now.Date) : d.Date;
                    int days = (eff - DateTime.Now.Date).Days;
                    previewTb.Text = I18n.T("展示预览：", "Preview: ") + SubscriptionExpiryService.FormatRemainingDaysText(days);
                    previewTb.Foreground = days <= 0
                        ? new SolidColorBrush(GetAccentColor("critical"))
                        : (days <= 3 ? new SolidColorBrush(GetAccentColor("warning")) : accentBrush);
                };

                dateBox.TextChanged += (s, e) =>
                {
                    if (syncingDate) return;
                    DateTime d;
                    if (SubscriptionExpiryService.TryParseLocalCalendarDate(dateBox.Text, out d))
                    {
                        syncingDate = true;
                        picker.SelectedDate = d;
                        syncingDate = false;
                    }
                    updatePreview();
                };
                picker.SelectedDateChanged += (s, e) =>
                {
                    if (syncingDate || !picker.SelectedDate.HasValue) return;
                    syncingDate = true;
                    dateBox.Text = picker.SelectedDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    syncingDate = false;
                    updatePreview();
                };
                monthlyCheck.Checked += (s, e) => updatePreview();
                monthlyCheck.Unchecked += (s, e) => updatePreview();
                updatePreview();

                // 底部操作栏
                var btnRow = new DockPanel { LastChildFill = false };
                if (existingManual != null)
                {
                    var clearBtn = new Border
                    {
                        CornerRadius = new CornerRadius(6),
                        Background = Brushes.Transparent,
                        BorderBrush = new SolidColorBrush(Color.FromArgb(80, 240, 106, 111)),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(9, 4.5, 9, 4.5),
                        Cursor = Cursors.Hand,
                        Child = new TextBlock
                        {
                            Text = autoInfo != null && autoInfo.HasExpiry
                                ? I18n.T("恢复自动", "Use Auto")
                                : I18n.T("清除", "Clear"),
                            FontFamily = UiFont,
                            FontSize = 10.6,
                            Foreground = new SolidColorBrush(GetAccentColor("critical"))
                        }
                    };
                    clearBtn.MouseLeftButtonDown += (s, e) =>
                    {
                        e.Handled = true;
                        SubscriptionExpiryService.RemoveManualEntry(_prefs, targetClient);
                        SavePrefs();
                        RenderPools(force: true);
                        dlg.Close();
                    };
                    DockPanel.SetDock(clearBtn, Dock.Left);
                    btnRow.Children.Add(clearBtn);
                }

                var saveBtn = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(accentColor),
                    Padding = new Thickness(14, 5, 14, 5),
                    Margin = new Thickness(8, 0, 0, 0),
                    Cursor = Cursors.Hand,
                    Child = new TextBlock
                    {
                        Text = I18n.T("保存", "Save"),
                        FontFamily = UiFont,
                        FontSize = 10.8,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = Brushes.White
                    }
                };
                Action trySave = () =>
                {
                    DateTime d;
                    if (!SubscriptionExpiryService.TryParseLocalCalendarDate(dateBox.Text, out d))
                    {
                        updatePreview();
                        return;
                    }
                    SubscriptionExpiryService.SetManualEntry(_prefs, targetClient, d, monthlyCheck.IsChecked == true);
                    SavePrefs();
                    RenderPools(force: true);
                    dlg.Close();
                };
                saveBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; trySave(); };
                DockPanel.SetDock(saveBtn, Dock.Right);
                btnRow.Children.Add(saveBtn);

                var cancelBtn = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(dark ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(14, 15, 23, 42)),
                    Padding = new Thickness(12, 5, 12, 5),
                    Cursor = Cursors.Hand,
                    Child = new TextBlock
                    {
                        Text = I18n.T("取消", "Cancel"),
                        FontFamily = UiFont,
                        FontSize = 10.8,
                        Foreground = titleBrush
                    }
                };
                cancelBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; dlg.Close(); };
                DockPanel.SetDock(cancelBtn, Dock.Right);
                btnRow.Children.Add(cancelBtn);

                stack.Children.Add(btnRow);
                rootBorder.Child = stack;
                dlg.Content = rootBorder;

                dlg.KeyDown += (s, e) =>
                {
                    if (e.Key == Key.Escape) { e.Handled = true; dlg.Close(); }
                    else if (e.Key == Key.Enter) { e.Handled = true; trySave(); }
                };
                dlg.Closed += (s, e) =>
                {
                    _isExpiryDialogOpen = false;
                    SyncWindowVisibilityAndPosition();
                };
                dlg.Show();
                dlg.Activate();
                dateBox.Focus();
                dateBox.SelectAll();
            }
            catch
            {
                _isExpiryDialogOpen = false;
            }
        }

        private static string FormatResetCountdown(string isoTime, int currentPct)
        {
            if (string.IsNullOrWhiteSpace(isoTime))
            {
                return currentPct >= 100
                    ? I18n.T("已满血 100%", "Full 100%")
                    : I18n.T("实时监控中", "Live");
            }

            DateTime resetUtc;
            if (!DateTime.TryParse(isoTime, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out resetUtc))
            {
                return currentPct >= 100
                    ? I18n.T("已满血 100%", "Full 100%")
                    : I18n.T("实时监控中", "Live");
            }

            TimeSpan rem = resetUtc - DateTime.UtcNow;
            if (rem.TotalSeconds <= 30)
            {
                return currentPct >= 100
                    ? I18n.T("已满血 100%", "Full 100%")
                    : I18n.T("即将满血恢复", "Resetting soon");
            }
            if (rem.TotalDays >= 1.0)
            {
                int d = (int)rem.TotalDays;
                int h = rem.Hours;
                if (I18n.IsChinese)
                {
                    return h > 0 ? (d + "天 " + h + "h 后恢复") : (d + "天 后恢复");
                }
                return h > 0 ? ("Resets in " + d + "d " + h + "h") : ("Resets in " + d + "d");
            }
            if (rem.TotalHours >= 1.0)
            {
                int h = (int)rem.TotalHours;
                int m = rem.Minutes;
                if (I18n.IsChinese)
                {
                    return m > 0 ? (h + "h " + m + "m 后恢复") : (h + "h 后恢复");
                }
                return m > 0 ? ("Resets in " + h + "h " + m + "m") : ("Resets in " + h + "h");
            }
            int mins = Math.Max(1, (int)Math.Ceiling(rem.TotalMinutes));
            return I18n.IsChinese ? (mins + "m 后恢复") : ("Resets in " + mins + "m");
        }

        private static string FormatSyncAgo(DateTime lastPollUtc, string fetchedAtIso)
        {
            DateTime refUtc = lastPollUtc;
            if (refUtc == DateTime.MinValue && !string.IsNullOrWhiteSpace(fetchedAtIso))
            {
                DateTime parsed;
                if (DateTime.TryParse(fetchedAtIso, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out parsed))
                {
                    refUtc = parsed;
                }
            }
            if (refUtc == DateTime.MinValue) return I18n.T("同步中", "Syncing");
            double secs = Math.Max(0, (DateTime.UtcNow - refUtc).TotalSeconds);
            if (secs < 8) return I18n.T("刚刚同步", "Just now");
            if (secs < 60) return ((int)secs) + I18n.T("s 前同步", "s ago");
            if (secs < 3600) return ((int)(secs / 60)) + I18n.T("m 前同步", "m ago");
            return ((int)(secs / 3600)) + I18n.T("h 前同步", "h ago");
        }

        // 低额度（< 20%）温和呼吸微光提醒：1.7s 正弦缓动往复，克制柔和不打扰
        private static void ApplyBreathingGlow(UIElement element, Color glowColor, double blurRadius, double minGlowOp, double maxGlowOp)
        {
            if (element == null) return;
            var glow = new DropShadowEffect
            {
                Color = glowColor,
                BlurRadius = blurRadius,
                ShadowDepth = 0,
                Opacity = maxGlowOp
            };
            element.Effect = glow;

            var sine = new SineEase { EasingMode = EasingMode.EaseInOut };
            var glowAnim = new DoubleAnimation(minGlowOp, maxGlowOp, TimeSpan.FromMilliseconds(1650))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = sine
            };
            glow.BeginAnimation(DropShadowEffect.OpacityProperty, glowAnim);

            var opAnim = new DoubleAnimation(0.76, 1.0, TimeSpan.FromMilliseconds(1650))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = sine
            };
            element.BeginAnimation(UIElement.OpacityProperty, opAnim);
        }

        private void SwitchVisualStyleAnimated(string targetStyle)
        {
            string normalized = NormalizeVisualStyle(targetStyle);
            if (_isStyleAnimating) return;
            if (string.Equals(GetCurrentVisualStyle(), normalized, StringComparison.OrdinalIgnoreCase)) return;

            _isStyleAnimating = true;

            var fadeOutDur = TimeSpan.FromMilliseconds(115);
            var easeIn = new CubicEase { EasingMode = EasingMode.EaseIn };

            var outOpacity = new DoubleAnimation(1.0, 0.0, fadeOutDur) { EasingFunction = easeIn };
            var outScale = new DoubleAnimation(1.0, 0.94, fadeOutDur) { EasingFunction = easeIn };
            var outY = new DoubleAnimation(0.0, -2.0, fadeOutDur) { EasingFunction = easeIn };

            outOpacity.Completed += (s, e) =>
            {
                bool wantMicro = normalized == "micro";
                _prefs.VisualStyle = normalized;
                _prefs.ForceMicroMode = wantMicro;
                _displayDensity = wantMicro ? DisplayDensity.Micro : DisplayDensity.Full;
                _lastDensityChangeUtc = DateTime.UtcNow;
                _lastHeaderScanUtc = DateTime.MinValue;
                _lastAutoDodgeUtc = DateTime.MinValue;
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

        private void ResetCurrentClientPosition()
        {
            if (_activeClient == HostClient.Codex)
            {
                _prefs.CodexOffsetFromRight = 160;
                _prefs.CodexOffsetFromTop = 6;
                _prefs.HasCodexOffset = true;
                _prefs.CodexDockEdgeName = "Top";
            }
            else if (_activeClient == HostClient.ClaudeCode)
            {
                _prefs.ClaudeOffsetFromRight = 160;
                _prefs.ClaudeOffsetFromTop = 6;
                _prefs.HasClaudeOffset = true;
                _prefs.ClaudeDockEdgeName = "Top";
            }
            else if (_activeClient == HostClient.Copilot)
            {
                _prefs.CopilotOffsetFromRight = 160;
                _prefs.CopilotOffsetFromTop = 6;
                _prefs.HasCopilotOffset = true;
                _prefs.CopilotDockEdgeName = "Top";
            }
            else
            {
                _prefs.OffsetFromRight = 160;
                _prefs.OffsetFromTop = 6;
                _prefs.DockEdgeName = "Top";
            }
            SetVerticalLayout(false, animate: false);
            _hasAutoDodgeTarget = false;
            _hasAutoDodgeTargetY = false;
            _needsSolidBackdrop = false;
            _consecutiveDodges = 0;
            _lastHeaderScanUtc = DateTime.MinValue;
            _lastAutoDodgeUtc = DateTime.MinValue;
            _lastDensityChangeUtc = DateTime.MinValue;
            _lastManualDragUtc = DateTime.MinValue;
            SetDisplayDensity(_prefs.ForceMicroMode ? DisplayDensity.Micro : DisplayDensity.Full, animate: false);
            UpdateLayout();
            SavePrefs();
            SyncWindowVisibilityAndPosition();

            // 右键菜单或托盘菜单完全收起后，强制立即执行一次无冷却顶栏避让扫描，
            // 确保重置后的默认位置若落入标题/按钮区能瞬间自动滑入干净空白区或切极微圆环
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                _lastHeaderScanUtc = DateTime.MinValue;
                _lastAutoDodgeUtc = DateTime.MinValue;
                SyncWindowVisibilityAndPosition();
            }));
        }

        private void SwitchLanguagePreference(string pref)
        {
            string normalized = I18n.NormalizePreference(pref);
            _prefs.LanguagePreference = normalized;
            SavePrefs();
            I18n.ApplyPreference(normalized, fromUserClick: true);

            // 实时热刷新胶囊菜单、托盘菜单、托盘提示与当前额度显示（零重启生效）
            BuildContextMenu();
            if (_trayIcon != null)
            {
                try
                {
                    var oldMenu = _trayMenu;
                    _trayMenu = BuildTrayContextMenu();
                    _trayIcon.ContextMenuStrip = _trayMenu;
                    if (oldMenu != null) oldMenu.Dispose();
                }
                catch { }
            }
            UpdateTrayTooltip();
            RenderPools(force: true);
            _agPollSignal.Set();
            _codexPollSignal.Set();
            _claudePollSignal.Set();
            _copilotPollSignal.Set();
        }

        private void BuildContextMenu()
        {
            var menu = new ContextMenu
            {
                Style = CreateModernContextMenuStyle()
            };

            var itemStyle = CreateModernMenuItemStyle();

            var refreshNowItem = new MenuItem { Header = I18n.T("立即刷新额度", "Refresh Now"), Style = itemStyle };
            refreshNowItem.Click += (s, e) =>
            {
                ThreadPool.QueueUserWorkItem(_ => _codexLiveClient.ResetProcess());
                _agPollSignal.Set();
                _codexPollSignal.Set();
                _claudePollSignal.Set();
                _copilotPollSignal.Set();
            };

            _installAgyMenuItem = new MenuItem
            {
                Header = I18n.T("安装 Antigravity CLI (agy)", "Install Antigravity CLI (agy)"),
                Style = itemStyle,
                Visibility = string.IsNullOrEmpty(AntigravityLiveClient.FindAgyExecutable())
                    ? Visibility.Visible
                    : Visibility.Collapsed
            };
            _installAgyMenuItem.Click += (s, e) => LaunchOfficialAgyInstaller();

            _loginAgyMenuItem = new MenuItem
            {
                Header = I18n.T("打开 agy 登录账号", "Sign in with agy"),
                Style = itemStyle,
                Visibility = Visibility.Collapsed
            };
            _loginAgyMenuItem.Click += (s, e) => LaunchAgyLogin();

            string curStyle = GetCurrentVisualStyle();

            _styleGhostMenuItem = new MenuItem
            {
                Header = I18n.T("无界融屏 (Ghost)", "Ghost HUD"),
                IsCheckable = true,
                IsChecked = curStyle == "ghost",
                Style = itemStyle
            };
            _styleGhostMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("ghost");

            _styleMechMenuItem = new MenuItem
            {
                Header = I18n.T("精密刻度 (Mechanical)", "Mechanical LED"),
                IsCheckable = true,
                IsChecked = curStyle == "mechanical",
                Style = itemStyle
            };
            _styleMechMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("mechanical");

            _styleGlassMenuItem = new MenuItem
            {
                Header = I18n.T("苹果玻璃 (Apple Glass)", "Apple Glass"),
                IsCheckable = true,
                IsChecked = curStyle == "glass",
                Style = itemStyle
            };
            _styleGlassMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("glass");

            _styleTerminalMenuItem = new MenuItem
            {
                Header = I18n.T("极客终端 (Terminal)", "Retro Terminal"),
                IsCheckable = true,
                IsChecked = curStyle == "terminal",
                Style = itemStyle
            };
            _styleTerminalMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("terminal");

            _microModeMenuItem = new MenuItem
            {
                Header = I18n.T("极微圆环 (Micro Rings)", "Micro Rings"),
                IsCheckable = true,
                IsChecked = curStyle == "micro",
                Style = itemStyle
            };
            _microModeMenuItem.Click += (s, e) => SwitchVisualStyleAnimated("micro");

            _styleParentMenuItem = new MenuItem
            {
                Header = I18n.T("外观风格", "Appearance"),
                Style = itemStyle
            };
            _styleParentMenuItem.Items.Add(_styleGhostMenuItem);
            _styleParentMenuItem.Items.Add(_styleMechMenuItem);
            _styleParentMenuItem.Items.Add(_styleGlassMenuItem);
            _styleParentMenuItem.Items.Add(_styleTerminalMenuItem);
            _styleParentMenuItem.Items.Add(_microModeMenuItem);

            string curLangPref = I18n.NormalizePreference(_prefs != null ? _prefs.LanguagePreference : null);
            _langAutoMenuItem = new MenuItem
            {
                Header = I18n.T("跟随系统 (Auto)", "Auto (System)"),
                IsCheckable = true,
                IsChecked = curLangPref == "auto",
                Style = itemStyle
            };
            _langAutoMenuItem.Click += (s, e) => SwitchLanguagePreference("auto");

            _langZhMenuItem = new MenuItem
            {
                Header = "简体中文",
                IsCheckable = true,
                IsChecked = curLangPref == "zh",
                Style = itemStyle
            };
            _langZhMenuItem.Click += (s, e) => SwitchLanguagePreference("zh");

            _langEnMenuItem = new MenuItem
            {
                Header = "English",
                IsCheckable = true,
                IsChecked = curLangPref == "en",
                Style = itemStyle
            };
            _langEnMenuItem.Click += (s, e) => SwitchLanguagePreference("en");

            _langParentMenuItem = new MenuItem
            {
                Header = I18n.T("语言 (Language)", "Language"),
                Style = itemStyle
            };
            _langParentMenuItem.Items.Add(_langAutoMenuItem);
            _langParentMenuItem.Items.Add(_langZhMenuItem);
            _langParentMenuItem.Items.Add(_langEnMenuItem);

            _subAgMenuItem = new MenuItem { Header = FormatSubscriptionMenuLabel(HostClient.Antigravity), Style = itemStyle };
            _subAgMenuItem.Click += (s, e) => ShowSubscriptionExpiryDialog(HostClient.Antigravity);

            _subCodexMenuItem = new MenuItem { Header = FormatSubscriptionMenuLabel(HostClient.Codex), Style = itemStyle };
            _subCodexMenuItem.Click += (s, e) => ShowSubscriptionExpiryDialog(HostClient.Codex);

            _subCopilotMenuItem = new MenuItem { Header = FormatSubscriptionMenuLabel(HostClient.Copilot), Style = itemStyle };
            _subCopilotMenuItem.Click += (s, e) => ShowSubscriptionExpiryDialog(HostClient.Copilot);

            _subClaudeMenuItem = new MenuItem { Header = FormatSubscriptionMenuLabel(HostClient.ClaudeCode), Style = itemStyle };
            _subClaudeMenuItem.Click += (s, e) => ShowSubscriptionExpiryDialog(HostClient.ClaudeCode);

            _subExpiryParentMenuItem = new MenuItem
            {
                Header = I18n.T("订阅到期设置", "Subscription Expiry"),
                Style = itemStyle
            };
            _subExpiryParentMenuItem.Items.Add(_subAgMenuItem);
            _subExpiryParentMenuItem.Items.Add(_subCodexMenuItem);
            _subExpiryParentMenuItem.Items.Add(_subCopilotMenuItem);
            _subExpiryParentMenuItem.Items.Add(_subClaudeMenuItem);

            var alwaysShowItem = new MenuItem
            {
                Header = I18n.T("始终显示（切软件不隐藏）", "Always Visible"),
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

            var resetPosItem = new MenuItem { Header = I18n.T("重置当前窗口位置", "Reset Position"), Style = itemStyle };
            resetPosItem.Click += (s, e) => ResetCurrentClientPosition();

            _updateMenuItem = new MenuItem
            {
                Header = I18n.T("检查更新（v", "Check for Updates (v") + UpdateChecker.CurrentVersion + I18n.T("）", ")"),
                Style = itemStyle
            };
            _updateMenuItem.Click += (s, e) => HandleUpdateMenuClick();

            var exitItem = new MenuItem { Header = I18n.T("退出额度胶囊", "Quit Quota Capsule"), Style = itemStyle };
            exitItem.Click += (s, e) =>
            {
                ManualExitGuard.RecordManualExit();
                Application.Current.Shutdown();
            };

            menu.Items.Add(refreshNowItem);
            menu.Items.Add(_installAgyMenuItem);
            menu.Items.Add(_loginAgyMenuItem);
            menu.Items.Add(_styleParentMenuItem);
            menu.Items.Add(_subExpiryParentMenuItem);
            menu.Items.Add(_langParentMenuItem);
            menu.Items.Add(alwaysShowItem);
            menu.Items.Add(resetPosItem);
            menu.Items.Add(_updateMenuItem);
            menu.Items.Add(CreateModernSeparator());
            menu.Items.Add(exitItem);

            menu.Opened += (s, e) =>
            {
                HideHoverCard(immediate: true);
                DismissOnboardingCard(persist: true);
                bool hasAgy = !string.IsNullOrEmpty(AntigravityLiveClient.FindAgyExecutable());
                _installAgyMenuItem.Visibility = hasAgy ? Visibility.Collapsed : Visibility.Visible;
                QuotaSnapshot agSnap = _antigravitySnapshot;
                bool needLogin = hasAgy && agSnap != null && !agSnap.Ok &&
                                 string.Equals(agSnap.Error, "AGY_AUTH_REQUIRED", StringComparison.Ordinal);
                _loginAgyMenuItem.Visibility = needLogin ? Visibility.Visible : Visibility.Collapsed;

                string openStyle = GetCurrentVisualStyle();
                _styleGhostMenuItem.IsChecked = openStyle == "ghost";
                _styleMechMenuItem.IsChecked = openStyle == "mechanical";
                if (_styleGlassMenuItem != null) _styleGlassMenuItem.IsChecked = openStyle == "glass";
                if (_styleTerminalMenuItem != null) _styleTerminalMenuItem.IsChecked = openStyle == "terminal";
                if (_microModeMenuItem != null) _microModeMenuItem.IsChecked = openStyle == "micro";
                string openLang = I18n.NormalizePreference(_prefs != null ? _prefs.LanguagePreference : null);
                if (_langAutoMenuItem != null) _langAutoMenuItem.IsChecked = openLang == "auto";
                if (_langZhMenuItem != null) _langZhMenuItem.IsChecked = openLang == "zh";
                if (_langEnMenuItem != null) _langEnMenuItem.IsChecked = openLang == "en";
                if (_subAgMenuItem != null) _subAgMenuItem.Header = FormatSubscriptionMenuLabel(HostClient.Antigravity);
                if (_subCodexMenuItem != null) _subCodexMenuItem.Header = FormatSubscriptionMenuLabel(HostClient.Codex);
                if (_subCopilotMenuItem != null) _subCopilotMenuItem.Header = FormatSubscriptionMenuLabel(HostClient.Copilot);
                if (_subClaudeMenuItem != null) _subClaudeMenuItem.Header = FormatSubscriptionMenuLabel(HostClient.ClaudeCode);

                if (_isUpdating)
                {
                    _updateMenuItem.Header = I18n.T("正在静默更新中…", "Updating silently…");
                    _updateMenuItem.IsEnabled = false;
                }
                else
                {
                    _updateMenuItem.Header = I18n.T("检查更新（v", "Check for Updates (v") + UpdateChecker.CurrentVersion + I18n.T("）", ")");
                    _updateMenuItem.IsEnabled = true;
                }

                // 主动确保右键菜单 Popup 位于飘窗上方（防止被 HWND_TOPMOST 飘窗穿透遮挡）
                var menuSrc = PresentationSource.FromVisual(menu) as HwndSource;
                if (menuSrc != null && menuSrc.Handle != IntPtr.Zero)
                {
                    NativeMethods.SetWindowPos(
                        menuSrc.Handle,
                        NativeMethods.HWND_TOPMOST,
                        0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                    );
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
                            MessageBox.Show(
                                I18n.T("当前已是最新版本（v", "You're up to date (v") + UpdateChecker.CurrentVersion + I18n.T("）。", ")."),
                                "Quota Capsule",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information)));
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
                string loginPrompt = I18n.T(
                    "请在下方完成 Antigravity CLI 登录，登录成功后输入 /exit 退出，悬浮胶囊将自动刷新...",
                    "Please complete Antigravity CLI sign-in below. Type /exit once signed in to auto-refresh Quota Capsule..."
                );
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Write-Host '" + loginPrompt + "' -ForegroundColor Cyan; & '" + agyPath.Replace("'", "''") + "'\"",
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
                MessageBox.Show(
                    I18n.T("启动 agy 登录窗口失败：", "Failed to open agy sign-in terminal: ") + ex.Message,
                    I18n.T("登录 Antigravity CLI", "Sign in to Antigravity CLI"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void LaunchOfficialAgyInstaller()
        {
            MessageBoxResult confirm = MessageBox.Show(
                I18n.T(
                    "即将运行官方安装命令安装 Antigravity CLI (agy)：\n\nirm https://antigravity.google/cli/install.ps1 | iex\n\n安装完成后悬浮胶囊会自动切换为实时同步，无需重启。是否继续？",
                    "This will run the official command to install Antigravity CLI (agy):\n\nirm https://antigravity.google/cli/install.ps1 | iex\n\nQuota Capsule will start syncing automatically once installed. Continue?"
                ),
                I18n.T("安装 Antigravity CLI", "Install Antigravity CLI"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Information
            );
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                string instStart = I18n.T("正在安装官方 Antigravity CLI (agy)...", "Installing official Antigravity CLI (agy)...");
                string instDone = I18n.T("安装完成，悬浮胶囊将自动开始实时同步。按任意键关闭此窗口...", "Installation complete! Quota Capsule will start live sync automatically. Press any key to close...");
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Write-Host '" + instStart + "' -ForegroundColor Cyan; irm https://antigravity.google/cli/install.ps1 | iex; Write-Host ''; Write-Host '" + instDone + "' -ForegroundColor Green; $null = $Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown')\"",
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
                MessageBox.Show(
                    I18n.T("启动安装窗口失败：", "Failed to start installer terminal: ") + ex.Message,
                    I18n.T("安装 Antigravity CLI", "Install Antigravity CLI"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void ApplyTheme()
        {
            if (_capsuleBorder == null) return;

            bool isMicro = _displayDensity == DisplayDensity.Micro;

            if (IsGlassStyle())
            {
                // Apple Glass（苹果液态霜化玻璃）：顶部镜面高光反光层 + 冷雾半透明药丸基底 + 三色斜向折射描边
                _capsuleBorder.CornerRadius = new CornerRadius(isMicro ? 14 : (_isVerticalLayout ? 14 : 18));
                _capsuleBorder.Padding = isMicro
                    ? new Thickness(6, 4, 6, 4)
                    : (_isVerticalLayout ? new Thickness(12, 9, 12, 9) : new Thickness(15, 6.5, 15, 6.5));
                _capsuleBorder.BorderThickness = new Thickness(1);
                if (_isDarkTheme)
                {
                    var glassBg = new LinearGradientBrush
                    {
                        StartPoint = new Point(0.5, 0),
                        EndPoint = new Point(0.5, 1)
                    };
                    glassBg.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)118 : (byte)96, 232, 240, 255), 0.0));
                    glassBg.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)162 : (byte)142, 48, 60, 84), 0.42));
                    glassBg.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)204 : (byte)184, 18, 22, 34), 1.0));
                    _capsuleBorder.Background = glassBg;

                    var glassBorder = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 0),
                        EndPoint = new Point(1, 1)
                    };
                    glassBorder.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)190 : (byte)158, 255, 255, 255), 0.0));
                    glassBorder.GradientStops.Add(new GradientStop(Color.FromArgb(46, 255, 255, 255), 0.50));
                    glassBorder.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)135 : (byte)102, 56, 189, 248), 1.0));
                    _capsuleBorder.BorderBrush = glassBorder;
                    if (_mechanicalShadow != null) _mechanicalShadow.Opacity = 0.34;
                }
                else
                {
                    var glassBg = new LinearGradientBrush
                    {
                        StartPoint = new Point(0.5, 0),
                        EndPoint = new Point(0.5, 1)
                    };
                    glassBg.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)242 : (byte)228, 255, 255, 255), 0.0));
                    glassBg.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)226 : (byte)208, 238, 244, 255), 0.52));
                    glassBg.GradientStops.Add(new GradientStop(Color.FromArgb(_isHovered ? (byte)216 : (byte)196, 224, 234, 248), 1.0));
                    _capsuleBorder.Background = glassBg;

                    var glassBorder = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 0),
                        EndPoint = new Point(1, 1)
                    };
                    glassBorder.GradientStops.Add(new GradientStop(Color.FromArgb(220, 255, 255, 255), 0.0));
                    glassBorder.GradientStops.Add(new GradientStop(Color.FromArgb(54, 148, 163, 184), 0.52));
                    glassBorder.GradientStops.Add(new GradientStop(Color.FromArgb(95, 56, 189, 248), 1.0));
                    _capsuleBorder.BorderBrush = glassBorder;
                    if (_mechanicalShadow != null) _mechanicalShadow.Opacity = 0.14;
                }
                _capsuleBorder.Effect = _mechanicalShadow;
                return;
            }

            if (IsTerminalStyle())
            {
                // 极客终端（Retro Terminal）：CRT 锐利微边框 + 深黑磷光底板
                _capsuleBorder.CornerRadius = new CornerRadius(isMicro ? 10 : 4);
                _capsuleBorder.Padding = isMicro
                    ? new Thickness(6, 4, 6, 4)
                    : (_isVerticalLayout ? new Thickness(9, 7, 9, 7) : new Thickness(10, 4.5, 10, 4.5));
                if (_isDarkTheme)
                {
                    _capsuleBorder.Background = new SolidColorBrush(Color.FromArgb(242, 9, 13, 11));
                    _capsuleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(_isHovered ? (byte)150 : (byte)92, 52, 211, 153));
                    if (_mechanicalShadow != null) _mechanicalShadow.Opacity = 0.24;
                }
                else
                {
                    _capsuleBorder.Background = new SolidColorBrush(Color.FromArgb(245, 242, 246, 243));
                    _capsuleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(_isHovered ? (byte)145 : (byte)96, 16, 128, 86));
                    if (_mechanicalShadow != null) _mechanicalShadow.Opacity = 0.08;
                }
                _capsuleBorder.Effect = _mechanicalShadow;
                return;
            }

            if (IsMechanicalStyle())
            {
                // 方案 B（精密机械刻度）：哑光金属铭牌 + 1px 蚀刻边框 + 柔和贴地阴影
                _capsuleBorder.CornerRadius = new CornerRadius(isMicro ? 12 : (_isVerticalLayout ? 9 : 7));
                _capsuleBorder.Padding = isMicro
                    ? new Thickness(6, 4, 6, 4)
                    : (_isVerticalLayout ? new Thickness(10, 8, 10, 8) : new Thickness(11, 5, 11, 5));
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
            _capsuleBorder.CornerRadius = new CornerRadius(isMicro ? 12 : (_isVerticalLayout ? 9 : 8));
            _capsuleBorder.Padding = isMicro
                ? new Thickness(5, 3, 5, 3)
                : (_isVerticalLayout ? new Thickness(9, 7, 9, 7) : new Thickness(10, 4, 10, 4));
            _capsuleBorder.Effect = null;

            if (_isHovered || _isDragging)
            {
                if (_isDragging && _latchedEdge != DockEdge.None)
                {
                    Color acc = GetPrimaryStatusAccentColor();
                    _capsuleBorder.Background = new SolidColorBrush(_isDarkTheme
                        ? Color.FromArgb(38, 255, 255, 255)
                        : Color.FromArgb(24, 16, 20, 28));
                    _capsuleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(145, acc.R, acc.G, acc.B));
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
            else if (_needsSolidBackdrop)
            {
                // 顶栏无足够空白区时自动启用与顶栏同色的防重影底板，彻底杜绝文字重叠看不清
                _capsuleBorder.Background = new SolidColorBrush(Color.FromArgb(240, _sampledHeaderBgColor.R, _sampledHeaderBgColor.G, _sampledHeaderBgColor.B));
                _capsuleBorder.BorderBrush = new SolidColorBrush(_isDarkTheme
                    ? Color.FromArgb(30, 255, 255, 255)
                    : Color.FromArgb(24, 0, 0, 0));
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
            if (poolName.IndexOf("Codex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                poolName.IndexOf("GPT", StringComparison.OrdinalIgnoreCase) >= 0) return "◈";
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
                // 超过 15 分钟的陈旧缓存不再显示，避免重启瞬间闪出过时的旧百分比
                DateTime lastWriteUtc = File.GetLastWriteTimeUtc(_antigravitySnapshotPath);
                if ((DateTime.UtcNow - lastWriteUtc).TotalMinutes > 15) return;

                string json = File.ReadAllText(_antigravitySnapshotPath, Encoding.UTF8);
                var serializer = new DataContractJsonSerializer(typeof(QuotaSnapshot));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    var loaded = (QuotaSnapshot)serializer.ReadObject(ms);
                    if (loaded != null && loaded.Ok) _antigravitySnapshot = loaded;
                }
            }
            catch
            {
            }
        }

        private void SaveAntigravityCache(QuotaSnapshot snap)
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(_antigravitySnapshotPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var serializer = new DataContractJsonSerializer(typeof(QuotaSnapshot));
                using (var ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, snap);
                    File.WriteAllText(_antigravitySnapshotPath, Encoding.UTF8.GetString(ms.ToArray()), Encoding.UTF8);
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
              .Append(GetCurrentVisualStyle()).Append('|')
              .Append(_isVerticalLayout ? "V" : "H").Append('|')
              .Append((int)_displayDensity).Append('|');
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
            SubscriptionExpiryInfo urgent = GetUrgentSubscriptionForActiveClient();
            if (urgent != null && urgent.ShowCapsuleBadge)
            {
                sb.Append("|SUB:").Append(urgent.DaysRemaining).Append(':').Append(I18n.IsChinese ? "Z" : "E");
            }
            return sb.ToString();
        }

        private void RenderPools(bool force)
        {
            QuotaSnapshot snapshot = GetSnapshotForClient(_activeClient);
            string sig = ComputeSignature(_activeClient, snapshot);
            if (!force && _lastRenderedClient == _activeClient && sig == _lastRenderedSignature)
            {
                return;
            }
            _lastRenderedClient = _activeClient;
            _lastRenderedSignature = sig;
            UpdateTrayTooltip();

            _poolsPanel.Children.Clear();
            _poolsPanel.Orientation = _isVerticalLayout ? Orientation.Vertical : Orientation.Horizontal;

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
                bool claudeNeedLogin = _activeClient == HostClient.ClaudeCode &&
                                       snapshot != null && string.Equals(snapshot.Error, "CLAUDE_AUTH_REQUIRED", StringComparison.Ordinal);
                bool copilotNeedLogin = _activeClient == HostClient.Copilot &&
                                        snapshot != null && string.Equals(snapshot.Error, "COPILOT_AUTH_REQUIRED", StringComparison.Ordinal);

                bool isWarn = missingAgy || needLogin || claudeNeedLogin || copilotNeedLogin;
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
                if (missingAgy) waitText = I18n.T("需安装 agy · 右键安装", "Install agy · Right-click");
                else if (needLogin) waitText = I18n.T("需登录 agy · 右键登录", "Sign in to agy · Right-click");
                else if (apiKeyMode) waitText = I18n.T("API Key 模式不支持额度", "Quota N/A in API Key mode");
                else if (claudeNeedLogin) waitText = I18n.T("需登录 Claude Code", "Sign in to Claude Code");
                else if (copilotNeedLogin) waitText = I18n.T("需登录 GitHub Copilot", "Sign in to GitHub Copilot");
                else if (_activeClient == HostClient.Codex) waitText = I18n.T("Codex 同步中…", "Syncing Codex…");
                else if (_activeClient == HostClient.ClaudeCode) waitText = I18n.T("Claude Code 同步中…", "Syncing Claude Code…");
                else if (_activeClient == HostClient.Copilot) waitText = I18n.T("Copilot 同步中…", "Syncing Copilot…");
                else waitText = I18n.T("同步中…", "Syncing…");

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

            if (_displayDensity == DisplayDensity.Micro)
            {
                RenderMicroRingPools(snapshot);
                AppendCapsuleExpiryBadgeIfNeeded(isMicroMode: true);
                return;
            }

            if (IsMechanicalStyle())
            {
                RenderMechanicalPools(snapshot, labelBrush, mutedBrush, valueDefaultBrush);
                AppendCapsuleExpiryBadgeIfNeeded(isMicroMode: false);
                return;
            }

            if (IsGlassStyle())
            {
                RenderGlassPools(snapshot, labelBrush, mutedBrush, valueDefaultBrush);
                AppendCapsuleExpiryBadgeIfNeeded(isMicroMode: false);
                return;
            }

            if (IsTerminalStyle())
            {
                RenderTerminalPools(snapshot, mutedBrush);
                AppendCapsuleExpiryBadgeIfNeeded(isMicroMode: false);
                return;
            }

            for (int i = 0; i < snapshot.Pools.Count; i++)
            {
                QuotaPool pool = snapshot.Pools[i];

                if (i > 0)
                {
                    if (_isVerticalLayout)
                    {
                        _poolsPanel.Children.Add(new Border
                        {
                            Height = 1,
                            Background = underlineTrackBrush,
                            Margin = new Thickness(0, 6, 0, 6),
                            SnapsToDevicePixels = true
                        });
                    }
                    else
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

                bool compactHoriz = (_displayDensity == DisplayDensity.Compact) && !_isVerticalLayout;

                row.Children.Add(new Border
                {
                    Margin = new Thickness(0, 0, compactHoriz ? 4.0 : 5.0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = CreateBrandVectorIcon(poolName, GetPoolBrandBrush(poolName))
                });

                if (!compactHoriz)
                {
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
                }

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

                if (!compactHoriz && !string.IsNullOrWhiteSpace(pool.SecondaryNote))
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
                    if (clamped < 20)
                    {
                        ApplyBreathingGlow(fill, accent, 7.0, 0.25, 0.92);
                    }
                    Grid.SetColumn(fill, 0);
                    barGrid.Children.Add(fill);
                    underlineTrack.Child = barGrid;
                }

                col.Children.Add(row);
                col.Children.Add(underlineTrack);
                _poolsPanel.Children.Add(col);
            }

            AppendCapsuleExpiryBadgeIfNeeded(isMicroMode: false);
        }

        // 临近到期（≤3 天、今日到期或刚逾期 3 天内）时在主胶囊旁显示轻量提醒角标
        private void AppendCapsuleExpiryBadgeIfNeeded(bool isMicroMode)
        {
            SubscriptionExpiryInfo urgent = GetUrgentSubscriptionForActiveClient();
            if (urgent == null || !urgent.ShowCapsuleBadge) return;

            bool isCrit = string.Equals(urgent.Severity, "critical", StringComparison.Ordinal);
            Color warnColor = GetAccentColor(isCrit ? "critical" : "warning");

            if (isMicroMode)
            {
                // 极微圆环模式下不增加胶囊横向宽度，仅在最后一个圆环右上角叠放 6.5px 醒目提醒小圆点
                if (_poolsPanel.Children.Count > 0)
                {
                    Grid lastRing = _poolsPanel.Children[_poolsPanel.Children.Count - 1] as Grid;
                    if (lastRing != null)
                    {
                        var dot = new Ellipse
                        {
                            Width = 6.5,
                            Height = 6.5,
                            Fill = new SolidColorBrush(warnColor),
                            Stroke = new SolidColorBrush(_isDarkTheme ? Color.FromRgb(18, 20, 26) : Color.FromRgb(248, 250, 252)),
                            StrokeThickness = 1.1,
                            HorizontalAlignment = HorizontalAlignment.Right,
                            VerticalAlignment = VerticalAlignment.Top,
                            Margin = new Thickness(0, -0.5, -0.5, 0),
                            ToolTip = urgent.DetailText
                        };
                        if (isCrit)
                        {
                            ApplyBreathingGlow(dot, warnColor, 6.0, 0.35, 1.0);
                        }
                        lastRing.Children.Add(dot);
                    }
                }
                _poolsPanel.InvalidateMeasure();
                if (_capsuleBorder != null) _capsuleBorder.InvalidateMeasure();
                return;
            }

            var badge = new Border
            {
                CornerRadius = new CornerRadius(4.5),
                Background = new SolidColorBrush(Color.FromArgb(_isDarkTheme ? (byte)36 : (byte)26, warnColor.R, warnColor.G, warnColor.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(_isDarkTheme ? (byte)112 : (byte)92, warnColor.R, warnColor.G, warnColor.B)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5, 1.2, 5, 1.2),
                Margin = _isVerticalLayout ? new Thickness(0, 6, 0, 0) : new Thickness(8, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = true,
                Child = new TextBlock
                {
                    Text = urgent.BadgeText,
                    FontFamily = IsTerminalStyle() ? MonoFont : UiFont,
                    FontSize = 9.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(warnColor),
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            if (isCrit)
            {
                ApplyBreathingGlow(badge, warnColor, 7.0, 0.30, 0.92);
            }
            _poolsPanel.Children.Add(badge);
            _poolsPanel.InvalidateMeasure();
            if (_capsuleBorder != null) _capsuleBorder.InvalidateMeasure();
        }

        // 极微圆环态（Micro）：仅保留 20x20px 抗锯齿圆环进度圈 + 居中模型图标，极小空间见缝插针
        private void RenderMicroRingPools(QuotaSnapshot snapshot)
        {
            Color trackColor = _isDarkTheme
                ? Color.FromArgb(40, 255, 255, 255)
                : Color.FromArgb(34, 0, 0, 0);

            for (int i = 0; i < snapshot.Pools.Count; i++)
            {
                QuotaPool pool = snapshot.Pools[i];
                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                Color accent = GetAccentColor(pool.Status);
                string poolName = string.IsNullOrWhiteSpace(pool.Name) ? "Model" : pool.Name.Trim();
                string tip = poolName + " " + clamped + "%" + (string.IsNullOrWhiteSpace(pool.SecondaryNote) ? "" : (" (" + pool.SecondaryNote + ")"));

                var badge = CreateIconRingBadge(poolName, clamped, accent, trackColor, tip);
                if (i > 0)
                {
                    badge.Margin = _isVerticalLayout
                        ? new Thickness(0, 6, 0, 0)
                        : new Thickness(7, 0, 0, 0);
                }
                _poolsPanel.Children.Add(badge);
            }
        }

        // 模型专属品牌原色彩（用于极微圆环居中图标，一眼辨认模型身份）
        private Brush GetPoolBrandBrush(string poolName)
        {
            if (!string.IsNullOrWhiteSpace(poolName))
            {
                if (poolName.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return new LinearGradientBrush(
                        Color.FromRgb(86, 156, 255),
                        Color.FromRgb(166, 124, 255),
                        45
                    );
                }
                if (poolName.IndexOf("Claude", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return new SolidColorBrush(_isDarkTheme
                        ? Color.FromRgb(234, 134, 94)
                        : Color.FromRgb(217, 119, 87));
                }
                if (poolName.IndexOf("Codex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    poolName.IndexOf("GPT", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return new SolidColorBrush(_isDarkTheme
                        ? Color.FromRgb(232, 236, 242)
                        : Color.FromRgb(24, 26, 32));
                }
                if (poolName.IndexOf("Copilot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    poolName.IndexOf("Chat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    poolName.IndexOf("Inline", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return new LinearGradientBrush(
                        Color.FromRgb(56, 189, 248),
                        Color.FromRgb(99, 102, 241),
                        45
                    );
                }
                if (poolName.IndexOf("Spark", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return new SolidColorBrush(Color.FromRgb(245, 183, 49));
                }
            }
            return new SolidColorBrush(_isDarkTheme ? Color.FromRgb(220, 224, 232) : Color.FromRgb(40, 44, 52));
        }

        private void FitWindowToContent()
        {
            ClearValue(WidthProperty);
            ClearValue(HeightProperty);
            SizeToContent = SizeToContent.Manual;
            SizeToContent = SizeToContent.WidthAndHeight;
            InvalidateMeasure();
            UpdateLayout();
        }

        // 纯矢量居中品牌图标（11x11px），消除不同字体字形大小不一与居中偏移
        private FrameworkElement CreateBrandVectorIcon(string poolName, Brush brandBrush)
        {
            const double iconSize = 11.0;
            var canvas = new Canvas
            {
                Width = iconSize,
                Height = iconSize,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (!string.IsNullOrWhiteSpace(poolName) && poolName.IndexOf("Claude", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                // Claude 标志性暖橙放射星芒（8 瓣精致圆头射线）
                double c = iconSize * 0.5;
                double rOut = 4.9;
                for (int k = 0; k < 4; k++)
                {
                    double ang = k * Math.PI / 4.0;
                    double dx = Math.Cos(ang) * rOut;
                    double dy = Math.Sin(ang) * rOut;
                    var line = new Line
                    {
                        X1 = c - dx,
                        Y1 = c - dy,
                        X2 = c + dx,
                        Y2 = c + dy,
                        Stroke = brandBrush,
                        StrokeThickness = 1.45,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    };
                    canvas.Children.Add(line);
                }
                return canvas;
            }

            if (!string.IsNullOrWhiteSpace(poolName) &&
                (poolName.IndexOf("Codex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 poolName.IndexOf("GPT", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                // Codex 极简圆角菱形徽标
                var geom = Geometry.Parse("M 5.5,0.8 L 10.2,5.5 L 5.5,10.2 L 0.8,5.5 Z");
                var path = new System.Windows.Shapes.Path
                {
                    Data = geom,
                    Stroke = brandBrush,
                    StrokeThickness = 1.45,
                    StrokeLineJoin = PenLineJoin.Round,
                    Fill = Brushes.Transparent
                };
                var dot = new Ellipse
                {
                    Width = 3.0,
                    Height = 3.0,
                    Fill = brandBrush
                };
                Canvas.SetLeft(dot, 4.0);
                Canvas.SetTop(dot, 4.0);
                canvas.Children.Add(path);
                canvas.Children.Add(dot);
                return canvas;
            }

            if (!string.IsNullOrWhiteSpace(poolName) &&
                (poolName.IndexOf("Copilot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 poolName.IndexOf("Chat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 poolName.IndexOf("Inline", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                // GitHub Copilot 标志性飞行员护目镜双镜框矢量图标
                var visor = Geometry.Parse("M 1.0,4.4 C 1.0,2.7 2.4,2.0 5.5,2.0 C 8.6,2.0 10.0,2.7 10.0,4.4 L 10.0,7.2 C 10.0,8.5 8.9,9.2 7.5,9.2 L 6.5,9.2 C 5.9,9.2 5.7,8.4 5.5,8.4 C 5.3,8.4 5.1,9.2 4.5,9.2 L 3.5,9.2 C 2.1,9.2 1.0,8.5 1.0,7.2 Z");
                canvas.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = visor,
                    Stroke = brandBrush,
                    StrokeThickness = 1.25,
                    StrokeLineJoin = PenLineJoin.Round,
                    Fill = Brushes.Transparent
                });
                var leftEye = new Ellipse { Width = 1.8, Height = 2.4, Fill = brandBrush };
                Canvas.SetLeft(leftEye, 3.0);
                Canvas.SetTop(leftEye, 4.5);
                var rightEye = new Ellipse { Width = 1.8, Height = 2.4, Fill = brandBrush };
                Canvas.SetLeft(rightEye, 6.2);
                Canvas.SetTop(rightEye, 4.5);
                canvas.Children.Add(leftEye);
                canvas.Children.Add(rightEye);
                return canvas;
            }

            // Gemini / Spark 标志性饱满四芒星矢量轮廓
            var starGeom = Geometry.Parse("M 5.5,0.4 C 5.8,3.6 7.4,5.2 10.6,5.5 C 7.4,5.8 5.8,7.4 5.5,10.6 C 5.2,7.4 3.6,5.8 0.4,5.5 C 3.6,5.2 5.2,3.6 5.5,0.4 Z");
            var starPath = new System.Windows.Shapes.Path
            {
                Data = starGeom,
                Fill = brandBrush
            };
            canvas.Children.Add(starPath);
            return canvas;
        }

        private FrameworkElement CreateIconRingBadge(string poolName, int percent, Color accentColor, Color trackColor, string tooltipText)
        {
            const double size = 22.0;
            const double stroke = 2.0;
            // WPF Ellipse 的 Stroke 向内绘制，外径 = size 时中心线半径正好 = (size - stroke) / 2，与 ArcSegment 完全重合
            double radius = (size - stroke) / 2.0;
            double cx = size / 2.0;
            double cy = size / 2.0;

            var grid = new Grid
            {
                Width = size,
                Height = size,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var canvas = new Canvas
            {
                Width = size,
                Height = size
            };

            var track = new Ellipse
            {
                Width = size,
                Height = size,
                Stroke = new SolidColorBrush(trackColor),
                StrokeThickness = stroke
            };
            Canvas.SetLeft(track, 0);
            Canvas.SetTop(track, 0);
            canvas.Children.Add(track);

            int clamped = Math.Max(0, Math.Min(100, percent));
            if (clamped >= 100)
            {
                var full = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Stroke = new SolidColorBrush(accentColor),
                    StrokeThickness = stroke
                };
                if (_isDarkTheme && IsMechanicalStyle())
                {
                    full.Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 4.5, ShadowDepth = 0, Opacity = 0.5 };
                }
                Canvas.SetLeft(full, 0);
                Canvas.SetTop(full, 0);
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

                var arcSeg = new ArcSegment(endPt, new Size(radius, radius), 0, isLargeArc, SweepDirection.Clockwise, true);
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
                if (clamped < 20)
                {
                    ApplyBreathingGlow(arcPath, accentColor, 7.5, 0.28, 0.92);
                }
                else if (_isDarkTheme && IsMechanicalStyle())
                {
                    arcPath.Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 4.5, ShadowDepth = 0, Opacity = 0.5 };
                }
                canvas.Children.Add(arcPath);
            }

            grid.Children.Add(canvas);
            grid.Children.Add(CreateBrandVectorIcon(poolName, GetPoolBrandBrush(poolName)));
            return grid;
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
                    if (_isVerticalLayout)
                    {
                        _poolsPanel.Children.Add(new Border
                        {
                            Height = 1,
                            Background = dividerBrush,
                            Margin = new Thickness(0, 7, 0, 7),
                            SnapsToDevicePixels = true
                        });
                    }
                    else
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
                }

                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                Color accent = GetAccentColor(pool.Status);
                var accentBrush = new SolidColorBrush(accent);
                string poolName = (string.IsNullOrWhiteSpace(pool.Name) ? "MODEL" : pool.Name.Trim()).ToUpperInvariant();
                Brush percentBrush = string.Equals(pool.Status, "healthy", StringComparison.OrdinalIgnoreCase)
                    ? valueDefaultBrush
                    : accentBrush;

                const int totalSegs = 8;
                int litSegs = clamped == 0 ? 0 : Math.Max(1, (int)Math.Round(clamped / 100.0 * totalSegs));

                if (_isVerticalLayout)
                {
                    // 侧边上下结构（精密微型仪表块）：上行标题+数值两端对齐，下行 8 格横排 LED 能量柱
                    var block = new StackPanel
                    {
                        Orientation = Orientation.Vertical,
                        MinWidth = 84
                    };

                    var headerGrid = new Grid();
                    headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var titleTb = new TextBlock
                    {
                        Text = poolName,
                        FontFamily = UiFont,
                        FontSize = 9.8,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = labelBrush,
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(titleTb, 0);
                    headerGrid.Children.Add(titleTb);

                    var valPanel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    var pctTextV = new TextBlock
                    {
                        Text = clamped + "%",
                        FontFamily = MonoFont,
                        FontSize = 11.4,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = percentBrush,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Typography.SetNumeralAlignment(pctTextV, FontNumeralAlignment.Tabular);
                    valPanel.Children.Add(pctTextV);

                    if (!string.IsNullOrWhiteSpace(pool.SecondaryNote))
                    {
                        var noteV = new TextBlock
                        {
                            Text = pool.SecondaryNote,
                            FontFamily = MonoFont,
                            FontSize = 9.5,
                            Foreground = mutedBrush,
                            Margin = new Thickness(3, 0.5, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Typography.SetNumeralAlignment(noteV, FontNumeralAlignment.Tabular);
                        valPanel.Children.Add(noteV);
                    }
                    Grid.SetColumn(valPanel, 1);
                    headerGrid.Children.Add(valPanel);

                    var segGrid = new UniformGrid
                    {
                        Rows = 1,
                        Columns = totalSegs,
                        Margin = new Thickness(0, 4.5, 0, 0)
                    };
                    for (int s = 0; s < totalSegs; s++)
                    {
                        bool lit = s < litSegs;
                        var seg = new Border
                        {
                            Height = 5.5,
                            CornerRadius = new CornerRadius(1.2),
                            Background = lit ? (Brush)accentBrush : offSegBrush,
                            Margin = new Thickness(s == 0 ? 0 : 2, 0, 0, 0),
                            SnapsToDevicePixels = true
                        };
                        if (lit && _isDarkTheme)
                        {
                            seg.Effect = new DropShadowEffect
                            {
                                Color = accent,
                                BlurRadius = 4.5,
                                ShadowDepth = 0,
                                Opacity = 0.52
                            };
                        }
                        segGrid.Children.Add(seg);
                    }

                    if (clamped < 20)
                    {
                        ApplyBreathingGlow(segGrid, accent, 7.5, 0.28, 0.92);
                    }

                    block.Children.Add(headerGrid);
                    block.Children.Add(segGrid);
                    _poolsPanel.Children.Add(block);
                    continue;
                }

                bool compactMech = (_displayDensity == DisplayDensity.Compact) && !_isVerticalLayout;
                int segCountH = compactMech ? 4 : totalSegs;
                int litSegsH = clamped == 0 ? 0 : Math.Max(1, (int)Math.Round(clamped / 100.0 * segCountH));
                string dispNameH = compactMech && poolName.Length > 1 ? poolName.Substring(0, 1) : poolName;

                var itemPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                itemPanel.Children.Add(new TextBlock
                {
                    Text = dispNameH,
                    FontFamily = UiFont,
                    FontSize = 10.2,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = labelBrush,
                    Margin = new Thickness(0, 0, compactMech ? 5 : 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });

                // 8 格分段式微型 LED 能量柱（窄屏紧凑态缩为 4 格精炼灯珠）
                var segStrip = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, compactMech ? 5 : 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                for (int s = 0; s < segCountH; s++)
                {
                    bool lit = s < litSegsH;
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
                if (clamped < 20)
                {
                    ApplyBreathingGlow(segStrip, accent, 7.5, 0.28, 0.92);
                }
                itemPanel.Children.Add(segStrip);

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

                if (!compactMech && !string.IsNullOrWhiteSpace(pool.SecondaryNote))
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

        // Apple Glass（苹果液态霜化玻璃）：发光品牌圆点 + 极简高辨识度药丸排版（低额度自动暖红呼吸）
        private void RenderGlassPools(QuotaSnapshot snapshot, Brush labelBrush, Brush mutedBrush, Brush valueDefaultBrush)
        {
            var sepDotBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(95, 255, 255, 255)
                : Color.FromArgb(72, 15, 23, 42));
            var sepLineBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(32, 255, 255, 255)
                : Color.FromArgb(26, 15, 23, 42));
            var glassLabelBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(224, 241, 245, 249)
                : Color.FromRgb(51, 65, 85));
            var glassValueBrush = new SolidColorBrush(_isDarkTheme
                ? Color.FromRgb(255, 255, 255)
                : Color.FromRgb(15, 23, 42));

            for (int i = 0; i < snapshot.Pools.Count; i++)
            {
                QuotaPool pool = snapshot.Pools[i];
                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                Color accent = GetAccentColor(pool.Status);
                string poolName = string.IsNullOrWhiteSpace(pool.Name) ? "Model" : pool.Name.Trim();

                if (i > 0)
                {
                    if (_isVerticalLayout)
                    {
                        _poolsPanel.Children.Add(new Border
                        {
                            Height = 1,
                            Background = sepLineBrush,
                            Margin = new Thickness(0, 6, 0, 6),
                            SnapsToDevicePixels = true
                        });
                    }
                    else
                    {
                        _poolsPanel.Children.Add(new Ellipse
                        {
                            Width = 3.2,
                            Height = 3.2,
                            Fill = sepDotBrush,
                            Margin = new Thickness(11, 0, 11, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    }
                }

                // 发光品牌圆点（低于 20% 时转暖珊瑚红并启动克制呼吸微光）
                Color dotColor;
                if (clamped < 20)
                {
                    dotColor = accent;
                }
                else
                {
                    var brandSolid = GetPoolBrandBrush(poolName) as SolidColorBrush;
                    dotColor = brandSolid != null ? brandSolid.Color : Color.FromRgb(96, 165, 250);
                }

                var glowDot = new Ellipse
                {
                    Width = _isVerticalLayout ? 6.5 : 7.0,
                    Height = _isVerticalLayout ? 6.5 : 7.0,
                    Fill = new SolidColorBrush(dotColor),
                    Margin = new Thickness(0, 0, 6.5, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Effect = new DropShadowEffect
                    {
                        Color = dotColor,
                        BlurRadius = 6.5,
                        ShadowDepth = 0,
                        Opacity = _isDarkTheme ? 0.85 : 0.45
                    }
                };
                if (clamped < 20)
                {
                    ApplyBreathingGlow(glowDot, accent, 9.0, 0.35, 1.0);
                }

                var pctText = new TextBlock
                {
                    Text = clamped + "%",
                    FontFamily = DisplayFont,
                    FontSize = 12.2,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = clamped < 20 ? new SolidColorBrush(accent) : glassValueBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(pctText, FontNumeralAlignment.Tabular);

                if (_isVerticalLayout)
                {
                    var topRow = new Grid();
                    topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var leftPart = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 0, 12, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    leftPart.Children.Add(glowDot);
                    leftPart.Children.Add(new TextBlock
                    {
                        Text = poolName,
                        FontFamily = UiFont,
                        FontSize = 11.2,
                        FontWeight = FontWeights.Medium,
                        Foreground = glassLabelBrush,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    Grid.SetColumn(leftPart, 0);
                    topRow.Children.Add(leftPart);

                    var rightPart = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    rightPart.Children.Add(pctText);
                    if (!string.IsNullOrWhiteSpace(pool.SecondaryNote))
                    {
                        var secTb = new TextBlock
                        {
                            Text = " " + pool.SecondaryNote.Trim(),
                            FontFamily = UiFont,
                            FontSize = 9.6,
                            Foreground = mutedBrush,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Typography.SetNumeralAlignment(secTb, FontNumeralAlignment.Tabular);
                        rightPart.Children.Add(secTb);
                    }
                    Grid.SetColumn(rightPart, 1);
                    topRow.Children.Add(rightPart);
                    _poolsPanel.Children.Add(topRow);
                }
                else
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    row.Children.Add(glowDot);
                    row.Children.Add(new TextBlock
                    {
                        Text = poolName,
                        FontFamily = UiFont,
                        FontSize = 11.4,
                        FontWeight = FontWeights.Medium,
                        Foreground = glassLabelBrush,
                        Margin = new Thickness(0, 0, 6.0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    row.Children.Add(pctText);
                    if (!string.IsNullOrWhiteSpace(pool.SecondaryNote))
                    {
                        var secTb = new TextBlock
                        {
                            Text = " " + pool.SecondaryNote.Trim(),
                            FontFamily = UiFont,
                            FontSize = 9.8,
                            Foreground = mutedBrush,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Typography.SetNumeralAlignment(secTb, FontNumeralAlignment.Tabular);
                        row.Children.Add(secTb);
                    }
                    _poolsPanel.Children.Add(row);
                }
            }
        }

        private void RenderTerminalPools(QuotaSnapshot snapshot, Brush mutedBrush)
        {
            Color termGreen = _isDarkTheme ? Color.FromRgb(52, 211, 153) : Color.FromRgb(16, 138, 92);
            Color termAmber = _isDarkTheme ? Color.FromRgb(251, 191, 36) : Color.FromRgb(194, 120, 12);
            Color termRed = _isDarkTheme ? Color.FromRgb(248, 113, 113) : Color.FromRgb(210, 52, 58);
            var labelBrush = new SolidColorBrush(_isDarkTheme ? Color.FromRgb(134, 239, 172) : Color.FromRgb(22, 101, 52));
            var sepBrush = new SolidColorBrush(_isDarkTheme ? Color.FromArgb(90, 52, 211, 153) : Color.FromArgb(90, 16, 138, 92));

            for (int i = 0; i < snapshot.Pools.Count; i++)
            {
                QuotaPool pool = snapshot.Pools[i];
                int clamped = Math.Max(0, Math.Min(100, pool.RemainingPercent));
                string poolName = string.IsNullOrWhiteSpace(pool.Name) ? "MOD" : pool.Name.Trim();
                string shortTag;
                if (poolName.IndexOf("gemini", StringComparison.OrdinalIgnoreCase) >= 0) shortTag = "GEM";
                else if (poolName.IndexOf("claude", StringComparison.OrdinalIgnoreCase) >= 0) shortTag = "CLD";
                else if (poolName.IndexOf("gpt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         poolName.IndexOf("codex", StringComparison.OrdinalIgnoreCase) >= 0) shortTag = "GPT";
                else if (poolName.IndexOf("copilot", StringComparison.OrdinalIgnoreCase) >= 0) shortTag = "CPL";
                else if (poolName.IndexOf("chat", StringComparison.OrdinalIgnoreCase) >= 0) shortTag = "CHT";
                else if (poolName.IndexOf("inline", StringComparison.OrdinalIgnoreCase) >= 0) shortTag = "INL";
                else shortTag = poolName.Length > 3 ? poolName.Substring(0, 3).ToUpperInvariant() : poolName.ToUpperInvariant();

                Color valColor = clamped < 20 ? termRed : (clamped < 50 ? termAmber : termGreen);
                var valBrush = new SolidColorBrush(valColor);

                int totalBlocks = 8;
                int filled = clamped == 0 ? 0 : Math.Max(1, (int)Math.Round(clamped / 100.0 * totalBlocks));
                string asciiBar = "[" + new string('\u2588', filled) + new string('\u2591', totalBlocks - filled) + "]";

                if (i > 0)
                {
                    if (_isVerticalLayout)
                    {
                        _poolsPanel.Children.Add(new Border
                        {
                            Height = 1,
                            Background = sepBrush,
                            Margin = new Thickness(0, 4, 0, 4),
                            SnapsToDevicePixels = true
                        });
                    }
                    else
                    {
                        _poolsPanel.Children.Add(new TextBlock
                        {
                            Text = " | ",
                            FontFamily = MonoFont,
                            FontSize = 11.0,
                            Foreground = sepBrush,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    }
                }

                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                row.Children.Add(new TextBlock
                {
                    Text = shortTag + " ",
                    FontFamily = MonoFont,
                    FontSize = 10.8,
                    FontWeight = FontWeights.Bold,
                    Foreground = labelBrush,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var barTb = new TextBlock
                {
                    Text = asciiBar + " ",
                    FontFamily = MonoFont,
                    FontSize = 10.6,
                    Foreground = valBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (_isDarkTheme && clamped >= 20)
                {
                    barTb.Effect = new DropShadowEffect
                    {
                        Color = valColor,
                        BlurRadius = 5.0,
                        ShadowDepth = 0,
                        Opacity = 0.42
                    };
                }
                else if (clamped < 20)
                {
                    ApplyBreathingGlow(barTb, termRed, 7.5, 0.30, 0.95);
                }
                row.Children.Add(barTb);

                var pctTb = new TextBlock
                {
                    Text = clamped.ToString().PadLeft(2) + "%",
                    FontFamily = MonoFont,
                    FontSize = 11.0,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = valBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(pctTb, FontNumeralAlignment.Tabular);
                row.Children.Add(pctTb);

                if (!string.IsNullOrWhiteSpace(pool.SecondaryNote) && !_isVerticalLayout)
                {
                    row.Children.Add(new TextBlock
                    {
                        Text = pool.SecondaryNote.Trim(),
                        FontFamily = MonoFont,
                        FontSize = 9.8,
                        Foreground = mutedBrush,
                        Margin = new Thickness(2, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }

                _poolsPanel.Children.Add(row);
            }
        }

        private void SyncWindowVisibilityAndPosition()
        {
            if (_isDragging || _isSnapAnimating) return;
            bool isMenuOpen = (_contextMenu != null && _contextMenu.IsOpen) || (_hoverCardPopup != null && _hoverCardPopup.IsOpen) || _isExpiryDialogOpen;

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
                    _hasAutoDodgeTarget = false;
                    _hasAutoDodgeTargetY = false;
                    _needsSolidBackdrop = false;
                    bool shouldVert = IsSavedVerticalLayout(detected);
                    if (shouldVert != _isVerticalLayout)
                    {
                        _isVerticalLayout = shouldVert;
                        ApplyTheme();
                    }
                    if (detected == HostClient.Antigravity && (DateTime.UtcNow - _lastAgPollUtc).TotalSeconds >= 5)
                    {
                        _agPollSignal.Set();
                    }
                    else if (detected == HostClient.Codex && (DateTime.UtcNow - _lastCodexPollUtc).TotalSeconds >= 5)
                    {
                        _codexPollSignal.Set();
                    }
                    else if (detected == HostClient.ClaudeCode && (DateTime.UtcNow - _lastClaudePollUtc).TotalSeconds >= 5)
                    {
                        _claudePollSignal.Set();
                    }
                    else if (detected == HostClient.Copilot)
                    {
                        if ((DateTime.UtcNow - _lastCopilotPollUtc).TotalSeconds >= 5) _copilotPollSignal.Set();
                        if (HasVsCodeCodexExtension() && (DateTime.UtcNow - _lastCodexPollUtc).TotalSeconds >= 5) _codexPollSignal.Set();
                        if (_vsCodeHasClaudeExt && (DateTime.UtcNow - _lastClaudePollUtc).TotalSeconds >= 5) _claudePollSignal.Set();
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

                    if (!isMenuOpen)
                    {
                        EvaluateHeaderSmartLayout(fgHwnd, rect, detected);
                    }
                }

                if (Visibility != Visibility.Visible)
                {
                    Visibility = Visibility.Visible;
                }
                if (!isMenuOpen)
                {
                    Topmost = true;
                    NativeMethods.SetWindowPos(
                        myHwnd,
                        NativeMethods.HWND_TOPMOST,
                        0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                    );
                }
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
                if (!_isExpiryDialogOpen && fgHwnd != myHwnd && Visibility == Visibility.Visible)
                {
                    HideHoverCard(immediate: true);
                    Visibility = Visibility.Hidden;
                }
            }
        }

        private double GetSavedOffsetRight(HostClient client)
        {
            if (client == HostClient.Codex) return _prefs.HasCodexOffset ? _prefs.CodexOffsetFromRight : 160;
            if (client == HostClient.ClaudeCode) return _prefs.HasClaudeOffset ? _prefs.ClaudeOffsetFromRight : 160;
            if (client == HostClient.Copilot) return _prefs.HasCopilotOffset ? _prefs.CopilotOffsetFromRight : 160;
            return _prefs.OffsetFromRight;
        }

        private double GetSavedOffsetTop(HostClient client)
        {
            if (client == HostClient.Codex) return _prefs.HasCodexOffset ? _prefs.CodexOffsetFromTop : 6;
            if (client == HostClient.ClaudeCode) return _prefs.HasClaudeOffset ? _prefs.ClaudeOffsetFromTop : 6;
            if (client == HostClient.Copilot) return _prefs.HasCopilotOffset ? _prefs.CopilotOffsetFromTop : 6;
            return _prefs.OffsetFromTop;
        }

        private void PositionRelativeToRect(NativeMethods.RECT rectPx, HostClient client)
        {
            double dpiScale = GetDpiScale();
            double rightDip = rectPx.Right / dpiScale;
            double topDip = rectPx.Top / dpiScale;

            double offsetRight = _hasAutoDodgeTarget
                ? _autoDodgeOffsetFromRight
                : GetSavedOffsetRight(client);
            double offsetTop = _hasAutoDodgeTargetY
                ? _autoDodgeOffsetFromTop
                : GetSavedOffsetTop(client);

            double w = ActualWidth > 0 ? ActualWidth : 190;
            double h = ActualHeight > 0 ? ActualHeight : 38;
            double targetLeft = rightDip - w - offsetRight;
            double targetTop = topDip + offsetTop;

            Rect workArea = SystemParameters.WorkArea;
            if (targetLeft < workArea.Left) targetLeft = workArea.Left + 4;
            if (targetLeft > workArea.Right - w) targetLeft = Math.Max(workArea.Left, workArea.Right - w - 4);
            if (targetTop < workArea.Top - 4) targetTop = workArea.Top;
            if (targetTop > workArea.Bottom - h) targetTop = Math.Max(workArea.Top, workArea.Bottom - h - 4);

            if (Math.Abs(Left - targetLeft) > 0.5) Left = targetLeft;
            if (Math.Abs(Top - targetTop) > 0.5) Top = targetTop;
        }

        private double GetFullStyleNeededWidthDip()
        {
            string st = GetCurrentVisualStyle();
            double baseEstimate = st == "glass" ? 236.0
                : (st == "terminal" ? 312.0
                : (st == "mechanical" ? 302.0 : 242.0));
            if (_displayDensity == DisplayDensity.Full && !_isVerticalLayout && ActualWidth > 80.0)
            {
                return Math.Max(ActualWidth + 6.0, 160.0);
            }
            return baseEstimate;
        }

        // 顶栏自适应引擎：通过 PrintWindow 纯净透视宿主顶栏（无胶囊自身干扰），
        // 规则极其纯粹：有不遮挡的完整态空间 -> 完整态；无完整态空间 -> 自动切换极简圆环+图标态！
        private void EvaluateHeaderSmartLayout(IntPtr hostHwnd, NativeMethods.RECT rectPx, HostClient client)
        {
            int widthPx = rectPx.Right - rectPx.Left;
            if (widthPx < 260) return;

            DateTime now = DateTime.UtcNow;
            bool widthChanged = Math.Abs(widthPx - _lastScannedHostWidthPx) >= 8;
            if (!widthChanged && (now - _lastHeaderScanUtc).TotalMilliseconds < 1500)
            {
                return;
            }
            _lastHeaderScanUtc = now;
            if (widthChanged) _consecutiveDodges = 0;
            _lastScannedHostWidthPx = widthPx;

            double dpi = GetDpiScale();
            double hostWidthDip = widthPx / dpi;
            double leftDip = rectPx.Left / dpi;
            double rightDip = rectPx.Right / dpi;
            double topDip = rectPx.Top / dpi;

            if (_prefs.ForceMicroMode && _displayDensity != DisplayDensity.Micro)
            {
                SetDisplayDensity(DisplayDensity.Micro, animate: true);
                PositionRelativeToRect(rectPx, client);
            }
            else if (!_prefs.ForceMicroMode && _isVerticalLayout)
            {
                DisplayDensity wantV = _displayDensity;
                if (hostWidthDip < 520.0) wantV = DisplayDensity.Micro;
                else if (hostWidthDip >= 580.0) wantV = DisplayDensity.Full;
                if (wantV != _displayDensity)
                {
                    SetDisplayDensity(wantV, animate: true);
                    PositionRelativeToRect(rectPx, client);
                }
            }
            else if (!_prefs.ForceMicroMode && hostWidthDip < 620.0 && _displayDensity != DisplayDensity.Micro)
            {
                SetDisplayDensity(DisplayDensity.Micro, animate: true);
                PositionRelativeToRect(rectPx, client);
            }

            if ((now - _lastManualDragUtc).TotalSeconds < 0.25)
            {
                return;
            }

            double capW = ActualWidth > 20 ? ActualWidth : (_isVerticalLayout ? 108.0 : 180.0);
            double capH = ActualHeight > 20 ? ActualHeight : (_isVerticalLayout ? 86.0 : 38.0);
            double relTopDip = Top - topDip;
            double bottomDip = rectPx.Bottom / dpi;
            double relBottomGapDip = bottomDip - (Top + capH);

            bool isAtTopEdge = relTopDip <= 32.0;
            bool isAtBottomEdge = relBottomGapDip <= 40.0;

            bool isAtSideEdge = (Left - leftDip <= 32.0) || (rightDip - (Left + capW) <= 32.0);
            if (_isVerticalLayout && isAtSideEdge)
            {
                EvaluateVerticalSmartLayout(rectPx, client, now, dpi);
                return;
            }

            if (!isAtTopEdge && !isAtBottomEdge)
            {
                EvaluateFreeArea2DSmartLayout(rectPx, client, now, dpi);
                return;
            }

            // 核心：纯净透视抓取宿主窗口顶栏（完全不含 QuotaCapsule 自身！按真实 DPI 覆盖完整胶囊高度防高分屏漏扫文字）
            int bandTopPx = (int)Math.Round((Top + 4.0) * dpi);
            int bandHeightPx = (int)Math.Ceiling(Math.Max(26.0, capH - 6.0) * dpi);
            NativeMethods.HeaderScanResult scan = NativeMethods.ScanHostHeaderClean(hostHwnd, rectPx, bandTopPx, bandHeightPx, 4);
            if (scan == null) return;

            _sampledHeaderBgColor = scan.BgColor;
            if (scan.IsDark != _isDarkTheme)
            {
                _isDarkTheme = scan.IsDark;
                ApplyTheme();
                BuildContextMenu();
                RenderPools(force: true);
            }

            int capWPx = (int)Math.Ceiling(capW * dpi);
            double fullNeedDip = GetFullStyleNeededWidthDip();
            int fullNeedPx = (int)Math.Ceiling(fullNeedDip * dpi);
            int microNeedPx = (int)Math.Ceiling(74.0 * dpi);
            int padPx = (int)(16 * dpi);
            int safeLeftPx = isAtTopEdge ? (int)(110.0 * dpi) : (int)(20.0 * dpi);
            int safeRightPx = widthPx - (isAtTopEdge ? (int)(165.0 * dpi) : (int)(20.0 * dpi));
            if (safeRightPx - safeLeftPx < microNeedPx)
            {
                if (!_prefs.ForceMicroMode && _displayDensity != DisplayDensity.Micro)
                {
                    _lastDensityChangeUtc = now;
                    SetDisplayDensity(DisplayDensity.Micro, animate: true);
                }
                if (!_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = true;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                return;
            }

            double prefOffsetRight = GetSavedOffsetRight(client);
            double prefLeftDip = rightDip - capW - prefOffsetRight;
            int prefLeftRelPx = (int)Math.Round((prefLeftDip - leftDip) * dpi);
            int curLeftRelPx = (int)Math.Round((Left - leftDip) * dpi);
            int curRightRelPx = curLeftRelPx + capWPx;

            // 当为纯净宿主透视画面时：直接检测整个胶囊占地并向两侧多拓宽 12px（兼容 Windows 最大化 ±8px 隐形边框偏移，绝不擦碰 ⋮ 图标！）
            bool outOfSafeBounds = curLeftRelPx < safeLeftPx - 10 || curRightRelPx > safeRightPx + 10;
            bool hasCollision;
            if (scan.IsCleanHostCapture)
            {
                hasCollision = outOfSafeBounds || !IsHeaderRangeClean(scan, curLeftRelPx - (int)(12 * dpi), curRightRelPx + (int)(12 * dpi));
            }
            else
            {
                bool leftIntruded = !IsHeaderRangeClean(scan, curLeftRelPx - (int)(20 * dpi), curLeftRelPx - (int)(5 * dpi));
                bool rightIntruded = !IsHeaderRangeClean(scan, curRightRelPx + (int)(5 * dpi), curRightRelPx + (int)(20 * dpi));
                hasCollision = outOfSafeBounds || leftIntruded || rightIntruded;
            }

            // 收集纯净顶栏上所有纯色空白段（在 IsCleanHostCapture 下 100% 精确无胶囊遮挡！）
            var allGaps = new List<Tuple<int, int>>();
            int startCol = Math.Max(0, safeLeftPx / scan.ColStepPx);
            int endCol = Math.Min(scan.OccupiedCols.Length - 1, safeRightPx / scan.ColStepPx);
            int runStart = -1;
            for (int c = startCol; c <= endCol + 1; c++)
            {
                bool isFree = c <= endCol && !scan.OccupiedCols[c];
                if (isFree) { if (runStart < 0) runStart = c; }
                else if (runStart >= 0)
                {
                    allGaps.Add(Tuple.Create(runStart * scan.ColStepPx, c * scan.ColStepPx));
                    runStart = -1;
                }
            }

            // 过滤出能干净放下完整态的空位 & 能干净放下极简圆环态的空位
            var fullGaps = new List<Tuple<int, int>>();
            var microGaps = new List<Tuple<int, int>>();
            foreach (var g in allGaps)
            {
                int len = g.Item2 - g.Item1;
                if (len >= fullNeedPx + padPx * 2) fullGaps.Add(g);
                if (len >= microNeedPx + padPx * 2) microGaps.Add(g);
            }

            // 情况 A：当前无遮挡
            if (!hasCollision)
            {
                _consecutiveDodges = 0;
                if (_needsSolidBackdrop && (now - _lastBackdropChangeUtc).TotalSeconds >= 1.8)
                {
                    _needsSolidBackdrop = false;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }

                // 若当前是极简圆环态：仅当「当前所在位置的这一块连续空白」本身已经足够宽敞时，才在现地舒展回完整态，
                // 绝不因为远处其他区域空出来而跨过图标/标签页突兀跳跃！
                if (!_prefs.ForceMicroMode &&
                    _displayDensity == DisplayDensity.Micro &&
                    hostWidthDip >= 680.0 &&
                    fullGaps.Count > 0 &&
                    (now - _lastDensityChangeUtc).TotalSeconds >= 2.0)
                {
                    int curCenterPx = curLeftRelPx + capWPx / 2;
                    Tuple<int, int> localGap = null;
                    foreach (var g in fullGaps)
                    {
                        if (curCenterPx >= g.Item1 && curCenterPx <= g.Item2)
                        {
                            localGap = g;
                            break;
                        }
                    }

                    if (localGap != null)
                    {
                        _lastDensityChangeUtc = now;
                        SetDisplayDensity(DisplayDensity.Full, animate: true);
                        UpdateLayout();
                        double newW = Math.Max(ActualWidth > 80 ? ActualWidth : 0.0, fullNeedDip);
                        int newWPx = (int)Math.Ceiling(newW * dpi);
                        int minL = localGap.Item1 + padPx;
                        int maxL = Math.Max(minL, localGap.Item2 - newWPx - padPx);
                        // 以当前圆环中心为锚原地展开，仅在触及当前空位边界时轻柔收拢防擦边
                        int idealLeftPx = curCenterPx - newWPx / 2;
                        int targetPx = Math.Max(minL, Math.Min(maxL, idealLeftPx));
                        double targetDip = leftDip + targetPx / dpi;
                        _hasAutoDodgeTarget = true;
                        _autoDodgeOffsetFromRight = Math.Round(rightDip - newW - targetDip, 1);
                        if (Math.Abs(targetDip - Left) >= 6.0) StartHorizontalDodgeAnimation(Left, targetDip, Top);
                        else Left = targetDip;
                    }
                }
                return;
            }

            if ((now - _lastAutoDodgeUtc).TotalSeconds < 1.2) return;

            // 情况 B：当前位置有遮挡！
            // B1. 如果整条顶栏存在不遮挡的完整态空间（且未强制极简）：保持/切回完整态并随机选一个合法空位滑进去
            if (!_prefs.ForceMicroMode && fullGaps.Count > 0)
            {
                if (_displayDensity != DisplayDensity.Full)
                {
                    _lastDensityChangeUtc = now;
                    SetDisplayDensity(DisplayDensity.Full, animate: true);
                    UpdateLayout();
                }
                double newW = Math.Max(ActualWidth > 80 ? ActualWidth : 0.0, fullNeedDip);
                int newWPx = (int)Math.Ceiling(newW * dpi);
                var chosen = fullGaps[_dodgeRng.Next(fullGaps.Count)];
                int minL = chosen.Item1 + padPx;
                int maxL = Math.Max(minL, chosen.Item2 - newWPx - padPx);
                int targetPx = minL < maxL ? _dodgeRng.Next(minL, maxL + 1) : minL;
                double targetDip = leftDip + targetPx / dpi;

                _hasAutoDodgeTarget = true;
                _autoDodgeOffsetFromRight = Math.Round(rightDip - newW - targetDip, 1);
                _lastAutoDodgeUtc = now;
                _consecutiveDodges++;
                if (_needsSolidBackdrop) { _needsSolidBackdrop = false; _lastBackdropChangeUtc = now; ApplyTheme(); }
                StartHorizontalDodgeAnimation(Left, targetDip, Top);
                return;
            }

            // B2. 整条顶栏没有任何能不遮挡放下完整态的空间 -> 立刻切换极简圆环+图标模式（Micro）！
            if (_displayDensity != DisplayDensity.Micro)
            {
                _lastDensityChangeUtc = now;
                SetDisplayDensity(DisplayDensity.Micro, animate: true);
            }

            double microW = ActualWidth > 20 ? ActualWidth : 64.0;
            int microWPx = (int)Math.Ceiling(microW * dpi);

            if (microGaps.Count > 0)
            {
                var chosen = microGaps[_dodgeRng.Next(microGaps.Count)];
                int minL = chosen.Item1 + padPx;
                int maxL = Math.Max(minL, chosen.Item2 - microWPx - padPx);
                int targetPx = minL < maxL ? _dodgeRng.Next(minL, maxL + 1) : minL;
                double targetDip = leftDip + targetPx / dpi;

                _hasAutoDodgeTarget = true;
                _autoDodgeOffsetFromRight = Math.Round(rightDip - microW - targetDip, 1);
                _lastAutoDodgeUtc = now;
                _consecutiveDodges++;
                if (_needsSolidBackdrop) { _needsSolidBackdrop = false; _lastBackdropChangeUtc = now; ApplyTheme(); }
                if (Math.Abs(targetDip - Left) >= 6.0) StartHorizontalDodgeAnimation(Left, targetDip, Top);
                else Left = targetDip;
            }
            else
            {
                // 连极简圆环的纯色小缝都没有（整条顶栏全满）：保持极简圆环 + 开启同色防重影底板
                if (!_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = true;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
            }
        }

        private static Tuple<int, int> PickClosestGap(List<Tuple<int, int>> gaps, int refCenterPx, int needPx, int padPx)
        {
            Tuple<int, int> best = gaps[0];
            double bestDist = double.MaxValue;
            foreach (var g in gaps)
            {
                int minL = g.Item1 + padPx;
                int maxL = Math.Max(minL, g.Item2 - needPx - padPx);
                int clamped = Math.Max(minL, Math.Min(maxL, refCenterPx - needPx / 2));
                double d = Math.Abs((clamped + needPx * 0.5) - refCenterPx);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = g;
                }
            }
            return best;
        }

        private static double MeasureMaxHeaderGapDip(NativeMethods.HeaderScanResult scan, int safeLeftPx, int safeRightPx, double dpi)
        {
            if (scan == null || scan.OccupiedCols == null) return 0.0;
            int c0 = Math.Max(0, safeLeftPx / scan.ColStepPx);
            int c1 = Math.Min(scan.OccupiedCols.Length - 1, safeRightPx / scan.ColStepPx);
            int maxRun = 0;
            int run = 0;
            for (int c = c0; c <= c1; c++)
            {
                if (!scan.OccupiedCols[c])
                {
                    run++;
                    if (run > maxRun) maxRun = run;
                }
                else
                {
                    run = 0;
                }
            }
            return (maxRun * scan.ColStepPx) / dpi;
        }

        private static int MeasureContiguousFreeLeft(NativeMethods.HeaderScanResult scan, int fromPx, int minPx)
        {
            if (scan == null || scan.OccupiedCols == null || fromPx <= minPx) return 0;
            int cStart = Math.Min(scan.OccupiedCols.Length - 1, fromPx / scan.ColStepPx);
            int cMin = Math.Max(0, minPx / scan.ColStepPx);
            int freeCols = 0;
            for (int c = cStart; c >= cMin; c--)
            {
                if (scan.OccupiedCols[c]) break;
                freeCols++;
            }
            return freeCols * scan.ColStepPx;
        }

        private static int MeasureContiguousFreeRight(NativeMethods.HeaderScanResult scan, int fromPx, int maxPx)
        {
            if (scan == null || scan.OccupiedCols == null || fromPx >= maxPx) return 0;
            int cStart = Math.Max(0, fromPx / scan.ColStepPx);
            int cMax = Math.Min(scan.OccupiedCols.Length - 1, maxPx / scan.ColStepPx);
            int freeCols = 0;
            for (int c = cStart; c <= cMax; c++)
            {
                if (scan.OccupiedCols[c]) break;
                freeCols++;
            }
            return freeCols * scan.ColStepPx;
        }

        private static bool IsHeaderRangeClean(NativeMethods.HeaderScanResult scan, int startPx, int endPx)
        {
            if (scan == null || scan.OccupiedCols == null || endPx <= startPx) return true;
            int c0 = Math.Max(0, startPx / scan.ColStepPx);
            int c1 = Math.Min(scan.OccupiedCols.Length - 1, endPx / scan.ColStepPx);
            for (int c = c0; c <= c1; c++)
            {
                // 任意 1 列命中即判非空，确保 2px 宽的 ⋮ 三点图标也能 100% 精准识别
                if (scan.OccupiedCols[c]) return false;
            }
            return true;
        }

        private static bool IsVerticalRangeClean(NativeMethods.VerticalScanResult scan, int startPx, int endPx)
        {
            if (scan == null || scan.OccupiedRows == null || endPx <= startPx) return true;
            int r0 = Math.Max(0, startPx / scan.RowStepPx);
            int r1 = Math.Min(scan.OccupiedRows.Length - 1, endPx / scan.RowStepPx);
            for (int r = r0; r <= r1; r++)
            {
                if (scan.OccupiedRows[r]) return false;
            }
            return true;
        }

        private static int MeasureContiguousFreeUp(NativeMethods.VerticalScanResult scan, int fromPx, int minPx)
        {
            if (scan == null || scan.OccupiedRows == null || fromPx <= minPx) return 0;
            int rStart = Math.Min(scan.OccupiedRows.Length - 1, fromPx / scan.RowStepPx);
            int rMin = Math.Max(0, minPx / scan.RowStepPx);
            int freeRows = 0;
            for (int r = rStart; r >= rMin; r--)
            {
                if (scan.OccupiedRows[r]) break;
                freeRows++;
            }
            return freeRows * scan.RowStepPx;
        }

        private static int MeasureContiguousFreeDown(NativeMethods.VerticalScanResult scan, int fromPx, int maxPx)
        {
            if (scan == null || scan.OccupiedRows == null || fromPx >= maxPx) return 0;
            int rStart = Math.Max(0, fromPx / scan.RowStepPx);
            int rMax = Math.Min(scan.OccupiedRows.Length - 1, maxPx / scan.RowStepPx);
            int freeRows = 0;
            for (int r = rStart; r <= rMax; r++)
            {
                if (scan.OccupiedRows[r]) break;
                freeRows++;
            }
            return freeRows * scan.RowStepPx;
        }

        // 全窗口任意自由区域的 2D 四向自动避让引擎（上下左右全向探测，往最空旷一侧丝滑退让，四周均满则自动启用同色防重影底板）
        private void EvaluateFreeArea2DSmartLayout(NativeMethods.RECT rectPx, HostClient client, DateTime now, double dpi)
        {
            int widthPx = rectPx.Right - rectPx.Left;
            int heightPx = rectPx.Bottom - rectPx.Top;
            double leftDip = rectPx.Left / dpi;
            double rightDip = rectPx.Right / dpi;
            double topDip = rectPx.Top / dpi;
            double capW = ActualWidth > 20 ? ActualWidth : (_isVerticalLayout ? 108.0 : 180.0);
            double capH = ActualHeight > 20 ? ActualHeight : (_isVerticalLayout ? 86.0 : 38.0);
            int capWPx = (int)Math.Ceiling(capW * dpi);
            int capHPx = (int)Math.Ceiling(capH * dpi);

            int bandTopPx = (int)Math.Round((Top + 5.0) * dpi);
            int bandHeightPx = Math.Max(20, capHPx - (int)(10 * dpi));
            NativeMethods.HeaderScanResult hScan = NativeMethods.ScanHeaderBar(rectPx, bandTopPx, bandHeightPx, 4);
            int stripLeftPx = (int)Math.Round((Left + 8.0) * dpi);
            int stripWidthPx = Math.Max(24, (int)Math.Round((capW - 16.0) * dpi));
            NativeMethods.VerticalScanResult vScan = NativeMethods.ScanVerticalStrip(rectPx, stripLeftPx, stripWidthPx, 4);

            if (hScan != null)
            {
                _sampledHeaderBgColor = hScan.BgColor;
                if (hScan.IsDark != _isDarkTheme)
                {
                    _isDarkTheme = hScan.IsDark;
                    ApplyTheme();
                    BuildContextMenu();
                    RenderPools(force: true);
                }
            }
            else if (vScan != null)
            {
                _sampledHeaderBgColor = vScan.BgColor;
            }

            int safeLeftPx = (int)(12.0 * dpi);
            int safeRightPx = widthPx - (int)(12.0 * dpi);
            int safeTopPx = (int)(36.0 * dpi);
            int safeBottomPx = heightPx - (int)(16.0 * dpi);

            int curLeftRelPx = (int)Math.Round((Left - leftDip) * dpi);
            int curRightRelPx = curLeftRelPx + capWPx;
            int curTopRelPx = (int)Math.Round((Top - topDip) * dpi);
            int curBottomRelPx = curTopRelPx + capHPx;

            bool leftIntruded = hScan != null && !IsHeaderRangeClean(hScan, curLeftRelPx - (int)(18 * dpi), curLeftRelPx - (int)(5 * dpi));
            bool rightIntruded = hScan != null && !IsHeaderRangeClean(hScan, curRightRelPx + (int)(5 * dpi), curRightRelPx + (int)(18 * dpi));
            bool topIntruded = vScan != null && !IsVerticalRangeClean(vScan, curTopRelPx - (int)(18 * dpi), curTopRelPx - (int)(5 * dpi));
            bool bottomIntruded = vScan != null && !IsVerticalRangeClean(vScan, curBottomRelPx + (int)(5 * dpi), curBottomRelPx + (int)(18 * dpi));

            bool hasCollision = leftIntruded || rightIntruded || topIntruded || bottomIntruded;
            if (!hasCollision)
            {
                _consecutiveDodges = 0;
                if (_needsSolidBackdrop && (now - _lastBackdropChangeUtc).TotalSeconds >= 2.0)
                {
                    _needsSolidBackdrop = false;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                return;
            }

            if ((now - _lastAutoDodgeUtc).TotalSeconds < 2.2) return;

            // 熔断保护：自由文字区最多连续自动滑移 1 次，若落点周围依然有文字则立刻停稳并开启同色防重影底板，绝不反复乱窜
            if (_consecutiveDodges >= 1)
            {
                if (!_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = true;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                return;
            }

            int leftFreePx = hScan != null ? MeasureContiguousFreeLeft(hScan, curLeftRelPx - (int)(2 * dpi), safeLeftPx) : 0;
            int rightFreePx = hScan != null ? MeasureContiguousFreeRight(hScan, curRightRelPx + (int)(2 * dpi), safeRightPx) : 0;
            int upFreePx = vScan != null ? MeasureContiguousFreeUp(vScan, curTopRelPx - (int)(2 * dpi), safeTopPx) : 0;
            int downFreePx = vScan != null ? MeasureContiguousFreeDown(vScan, curBottomRelPx + (int)(2 * dpi), safeBottomPx) : 0;

            int minSlidePx = (int)(26 * dpi);
            int padPx = (int)(12 * dpi);

            // 在上下左右所有有足够空白的方向里，随机挑一个方向并在其合法安全区间内随机选点退让
            var dirCandidates = new List<Tuple<int, double>>(); // Item1: 1=Left,2=Right,3=Up,4=Down; Item2: targetCoordDip

            if (leftFreePx >= minSlidePx)
            {
                int maxShift = Math.Max(0, leftFreePx - padPx);
                int minShift = Math.Min(maxShift, (int)(28 * dpi));
                if (maxShift >= (int)(16 * dpi))
                {
                    int shift = minShift < maxShift ? _dodgeRng.Next(minShift, maxShift + 1) : maxShift;
                    double cand = Math.Max(leftDip + safeLeftPx / dpi, Left - shift / dpi);
                    if (Math.Abs(cand - Left) >= 14.0) dirCandidates.Add(Tuple.Create(1, cand));
                }
            }
            if (rightFreePx >= minSlidePx)
            {
                int maxShift = Math.Max(0, rightFreePx - padPx);
                int minShift = Math.Min(maxShift, (int)(28 * dpi));
                if (maxShift >= (int)(16 * dpi))
                {
                    int shift = minShift < maxShift ? _dodgeRng.Next(minShift, maxShift + 1) : maxShift;
                    double cand = Math.Min(leftDip + (safeRightPx - capWPx) / dpi, Left + shift / dpi);
                    if (Math.Abs(cand - Left) >= 14.0) dirCandidates.Add(Tuple.Create(2, cand));
                }
            }
            if (upFreePx >= minSlidePx)
            {
                int maxShift = Math.Max(0, upFreePx - padPx);
                int minShift = Math.Min(maxShift, (int)(28 * dpi));
                if (maxShift >= (int)(16 * dpi))
                {
                    int shift = minShift < maxShift ? _dodgeRng.Next(minShift, maxShift + 1) : maxShift;
                    double cand = Math.Max(topDip + safeTopPx / dpi, Top - shift / dpi);
                    if (Math.Abs(cand - Top) >= 14.0) dirCandidates.Add(Tuple.Create(3, cand));
                }
            }
            if (downFreePx >= minSlidePx)
            {
                int maxShift = Math.Max(0, downFreePx - padPx);
                int minShift = Math.Min(maxShift, (int)(28 * dpi));
                if (maxShift >= (int)(16 * dpi))
                {
                    int shift = minShift < maxShift ? _dodgeRng.Next(minShift, maxShift + 1) : maxShift;
                    double cand = Math.Min(topDip + (safeBottomPx - capHPx) / dpi, Top + shift / dpi);
                    if (Math.Abs(cand - Top) >= 14.0) dirCandidates.Add(Tuple.Create(4, cand));
                }
            }

            if (dirCandidates.Count > 0)
            {
                var pick = dirCandidates[_dodgeRng.Next(dirCandidates.Count)];
                _lastAutoDodgeUtc = now;
                _consecutiveDodges++;
                if (_needsSolidBackdrop) { _needsSolidBackdrop = false; _lastBackdropChangeUtc = now; ApplyTheme(); }
                if (pick.Item1 == 1 || pick.Item1 == 2)
                {
                    _hasAutoDodgeTarget = true;
                    _autoDodgeOffsetFromRight = Math.Round(rightDip - capW - pick.Item2, 1);
                    StartHorizontalDodgeAnimation(Left, pick.Item2, Top);
                }
                else
                {
                    _hasAutoDodgeTargetY = true;
                    _autoDodgeOffsetFromTop = Math.Round(pick.Item2 - topDip, 1);
                    StartVerticalDodgeAnimation(Left, Top, pick.Item2);
                }
                return;
            }

            // 紧邻四向全被文字包围时：跨过文字收集整行与整列的所有完整纯色大空位，随机挑一个滑过去！
            var jumpCandidates = new List<Tuple<int, double>>(); // Item1: 1=Horiz, 2=Vert; Item2: targetCoordDip

            if (hScan != null)
            {
                int minGapW = capWPx + (int)(12 * dpi);
                int cStart = Math.Max(0, safeLeftPx / hScan.ColStepPx);
                int cEnd = Math.Min(hScan.OccupiedCols.Length - 1, safeRightPx / hScan.ColStepPx);
                int runStart = -1;
                for (int c = cStart; c <= cEnd + 1; c++)
                {
                    bool isFree = c <= cEnd && !hScan.OccupiedCols[c];
                    if (isFree) { if (runStart < 0) runStart = c; }
                    else if (runStart >= 0)
                    {
                        int gStart = runStart * hScan.ColStepPx;
                        int gEnd = c * hScan.ColStepPx;
                        if (gEnd - gStart >= minGapW)
                        {
                            int minRel = gStart + (int)(6 * dpi);
                            int maxRel = Math.Max(minRel, gEnd - capWPx - (int)(6 * dpi));
                            int chosenRel = minRel < maxRel ? _dodgeRng.Next(minRel, maxRel + 1) : minRel;
                            double cand = leftDip + chosenRel / dpi;
                            if (Math.Abs(cand - Left) >= 16.0) jumpCandidates.Add(Tuple.Create(1, cand));
                        }
                        runStart = -1;
                    }
                }
            }

            if (vScan != null)
            {
                int minGapH = capHPx + (int)(12 * dpi);
                int rStart = Math.Max(0, safeTopPx / vScan.RowStepPx);
                int rEnd = Math.Min(vScan.OccupiedRows.Length - 1, safeBottomPx / vScan.RowStepPx);
                int runStart = -1;
                for (int r = rStart; r <= rEnd + 1; r++)
                {
                    bool isFree = r <= rEnd && !vScan.OccupiedRows[r];
                    if (isFree) { if (runStart < 0) runStart = r; }
                    else if (runStart >= 0)
                    {
                        int gStart = runStart * vScan.RowStepPx;
                        int gEnd = r * vScan.RowStepPx;
                        if (gEnd - gStart >= minGapH)
                        {
                            int minRel = gStart + (int)(6 * dpi);
                            int maxRel = Math.Max(minRel, gEnd - capHPx - (int)(6 * dpi));
                            int chosenRel = minRel < maxRel ? _dodgeRng.Next(minRel, maxRel + 1) : minRel;
                            double cand = topDip + chosenRel / dpi;
                            if (Math.Abs(cand - Top) >= 16.0) jumpCandidates.Add(Tuple.Create(2, cand));
                        }
                        runStart = -1;
                    }
                }
            }

            if (jumpCandidates.Count > 0)
            {
                var pick = jumpCandidates[_dodgeRng.Next(jumpCandidates.Count)];
                _lastAutoDodgeUtc = now;
                _consecutiveDodges++;
                if (_needsSolidBackdrop) { _needsSolidBackdrop = false; _lastBackdropChangeUtc = now; ApplyTheme(); }
                if (pick.Item1 == 1)
                {
                    _hasAutoDodgeTarget = true;
                    _autoDodgeOffsetFromRight = Math.Round(rightDip - capW - pick.Item2, 1);
                    StartHorizontalDodgeAnimation(Left, pick.Item2, Top);
                }
                else
                {
                    _hasAutoDodgeTargetY = true;
                    _autoDodgeOffsetFromTop = Math.Round(pick.Item2 - topDip, 1);
                    StartVerticalDodgeAnimation(Left, Top, pick.Item2);
                }
                return;
            }

            // 整行与整列均无完整空白区可跳：稳定开启同色防重影底板
            if (!_needsSolidBackdrop)
            {
                _needsSolidBackdrop = true;
                _lastBackdropChangeUtc = now;
                ApplyTheme();
            }
        }

        // 竖屏模式垂直自动避让引擎：上下边缘探测 + 连续空白一步丝滑退让 + 全局寻空 + 满栏同色防重影底板
        private void EvaluateVerticalSmartLayout(NativeMethods.RECT rectPx, HostClient client, DateTime now, double dpi)
        {
            if ((now - _lastManualDragUtc).TotalSeconds < 0.25) return;

            int heightPx = rectPx.Bottom - rectPx.Top;
            double topDip = rectPx.Top / dpi;
            double bottomDip = rectPx.Bottom / dpi;
            double capW = ActualWidth > 20 ? ActualWidth : 108.0;
            double capH = ActualHeight > 20 ? ActualHeight : 86.0;

            int stripLeftPx = (int)Math.Round((Left + 8.0) * dpi);
            int stripWidthPx = Math.Max(24, (int)Math.Round((capW - 16.0) * dpi));
            NativeMethods.VerticalScanResult scan = NativeMethods.ScanVerticalStrip(rectPx, stripLeftPx, stripWidthPx, 4);
            if (scan == null) return;

            _sampledHeaderBgColor = scan.BgColor;
            if (scan.IsDark != _isDarkTheme)
            {
                _isDarkTheme = scan.IsDark;
                ApplyTheme();
                BuildContextMenu();
                RenderPools(force: true);
            }

            int capHPx = (int)Math.Ceiling(capH * dpi);
            int safeTopPx = (int)(44.0 * dpi);
            int safeBottomPx = heightPx - (int)(48.0 * dpi);
            if (safeBottomPx - safeTopPx < capHPx + 12)
            {
                if (!_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = true;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                return;
            }

            double prefOffsetTop = GetSavedOffsetTop(client);
            int prefTopRelPx = (int)Math.Round(prefOffsetTop * dpi);
            int curTopRelPx = (int)Math.Round((Top - topDip) * dpi);
            int curBottomRelPx = curTopRelPx + capHPx;

            bool dodgeCooldownReady = (now - _lastAutoDodgeUtc).TotalSeconds >= 2.2;
            if (_hasAutoDodgeTargetY &&
                dodgeCooldownReady &&
                prefTopRelPx >= safeTopPx &&
                prefTopRelPx + capHPx <= safeBottomPx &&
                (prefTopRelPx + capHPx < curTopRelPx - 12 || prefTopRelPx > curBottomRelPx + 12) &&
                IsVerticalRangeClean(scan, prefTopRelPx - (int)(10 * dpi), prefTopRelPx + capHPx + (int)(10 * dpi)))
            {
                _hasAutoDodgeTargetY = false;
                _lastAutoDodgeUtc = now;
                if (_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = false;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                double targetTopDip = Math.Max(topDip + 4, Math.Min(bottomDip - capH - 4, topDip + prefOffsetTop));
                StartVerticalDodgeAnimation(Left, Top, targetTopDip);
                return;
            }

            bool outOfSafeBounds = curTopRelPx < safeTopPx - 10 || curBottomRelPx > safeBottomPx + 10;
            bool topIntruded = !IsVerticalRangeClean(scan, curTopRelPx - (int)(18 * dpi), curTopRelPx - (int)(5 * dpi));
            bool bottomIntruded = !IsVerticalRangeClean(scan, curBottomRelPx + (int)(5 * dpi), curBottomRelPx + (int)(18 * dpi));
            bool hasCollision = outOfSafeBounds || topIntruded || bottomIntruded;

            if (!hasCollision)
            {
                _consecutiveDodges = 0;
                if (_needsSolidBackdrop && (now - _lastBackdropChangeUtc).TotalSeconds >= 2.0)
                {
                    _needsSolidBackdrop = false;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                return;
            }

            if (!dodgeCooldownReady) return;

            if (_consecutiveDodges >= 2)
            {
                if (!_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = true;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                return;
            }

            int upFreePx = MeasureContiguousFreeUp(scan, curTopRelPx - (int)(2 * dpi), safeTopPx);
            int downFreePx = MeasureContiguousFreeDown(scan, curBottomRelPx + (int)(2 * dpi), safeBottomPx);
            int minSlidePx = (int)(24 * dpi);
            int padPx = (int)(12 * dpi);

            var vertSlides = new List<double>();
            if (upFreePx >= minSlidePx && (bottomIntruded || curBottomRelPx > safeBottomPx || !topIntruded))
            {
                int maxShift = Math.Max(0, upFreePx - padPx);
                int minShift = Math.Min(maxShift, (int)(28 * dpi));
                if (maxShift >= (int)(16 * dpi))
                {
                    int shift = minShift < maxShift ? _dodgeRng.Next(minShift, maxShift + 1) : maxShift;
                    double cand = Math.Max(topDip + safeTopPx / dpi, Top - shift / dpi);
                    if (Math.Abs(cand - Top) >= 14.0) vertSlides.Add(cand);
                }
            }
            if (downFreePx >= minSlidePx && (topIntruded || curTopRelPx < safeTopPx || !bottomIntruded))
            {
                int maxShift = Math.Max(0, downFreePx - padPx);
                int minShift = Math.Min(maxShift, (int)(28 * dpi));
                if (maxShift >= (int)(16 * dpi))
                {
                    int shift = minShift < maxShift ? _dodgeRng.Next(minShift, maxShift + 1) : maxShift;
                    double cand = Math.Min(topDip + (safeBottomPx - capHPx) / dpi, Top + shift / dpi);
                    if (Math.Abs(cand - Top) >= 14.0) vertSlides.Add(cand);
                }
            }

            if (vertSlides.Count > 0)
            {
                double targetTopDip = vertSlides[_dodgeRng.Next(vertSlides.Count)];
                _hasAutoDodgeTargetY = true;
                _autoDodgeOffsetFromTop = Math.Round(targetTopDip - topDip, 1);
                _lastAutoDodgeUtc = now;
                _consecutiveDodges++;
                if (_needsSolidBackdrop)
                {
                    _needsSolidBackdrop = false;
                    _lastBackdropChangeUtc = now;
                    ApplyTheme();
                }
                StartVerticalDodgeAnimation(Left, Top, targetTopDip);
                return;
            }

            // 全局扫描整条侧边列收集所有完整纯色大空位，随机选一个落脚
            int minGapPx = capHPx + (int)(16 * dpi);
            var validVertGaps = new List<Tuple<int, int>>();

            int startRow = Math.Max(0, safeTopPx / scan.RowStepPx);
            int endRow = Math.Min(scan.OccupiedRows.Length - 1, safeBottomPx / scan.RowStepPx);
            int runStart = -1;

            for (int r = startRow; r <= endRow + 1; r++)
            {
                bool isFree = r <= endRow && !scan.OccupiedRows[r];
                if (isFree)
                {
                    if (runStart < 0) runStart = r;
                }
                else if (runStart >= 0)
                {
                    int gStart = runStart * scan.RowStepPx;
                    int gEnd = r * scan.RowStepPx;
                    if (gEnd - gStart >= minGapPx)
                    {
                        validVertGaps.Add(Tuple.Create(gStart, gEnd));
                    }
                    runStart = -1;
                }
            }

            if (validVertGaps.Count > 0)
            {
                var chosen = validVertGaps[_dodgeRng.Next(validVertGaps.Count)];
                int minRel = chosen.Item1 + (int)(10 * dpi);
                int maxRel = Math.Max(minRel, chosen.Item2 - capHPx - (int)(10 * dpi));
                int targetRelPx = minRel < maxRel ? _dodgeRng.Next(minRel, maxRel + 1) : minRel;
                double targetTopDip = topDip + targetRelPx / dpi;
                if (Math.Abs(targetTopDip - Top) >= 16.0)
                {
                    _hasAutoDodgeTargetY = true;
                    _autoDodgeOffsetFromTop = Math.Round(targetTopDip - topDip, 1);
                    _lastAutoDodgeUtc = now;
                    _consecutiveDodges++;
                    if (_needsSolidBackdrop)
                    {
                        _needsSolidBackdrop = false;
                        _lastBackdropChangeUtc = now;
                        ApplyTheme();
                    }
                    StartVerticalDodgeAnimation(Left, Top, targetTopDip);
                }
            }
            else if (!_needsSolidBackdrop)
            {
                _needsSolidBackdrop = true;
                _lastBackdropChangeUtc = now;
                ApplyTheme();
            }
        }

        private void StartVerticalDodgeAnimation(double fixedLeft, double fromTop, double toTop)
        {
            StopSnapAnimation();
            _isSnapAnimating = true;

            double posY = fromTop;
            double velY = 0.0;
            const double stiffness = 340.0;
            const double damping = 26.0;
            var sw = Stopwatch.StartNew();
            double lastSec = 0.0;

            _snapAnimTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(10)
            };
            _snapAnimTimer.Tick += (s, e) =>
            {
                double nowSec = sw.Elapsed.TotalSeconds;
                double dt = Math.Min(0.032, Math.Max(0.004, nowSec - lastSec));
                lastSec = nowSec;

                double ay = (toTop - posY) * stiffness - velY * damping;
                velY += ay * dt;
                posY += velY * dt;
                Left = fixedLeft;
                Top = posY;

                if ((Math.Abs(toTop - posY) < 0.4 && Math.Abs(velY) < 4.0) || nowSec > 0.65)
                {
                    StopSnapAnimation();
                    Left = fixedLeft;
                    Top = toTop;
                }
            };
            _snapAnimTimer.Start();
        }

        private void StartHorizontalDodgeAnimation(double fromLeft, double toLeft, double fixedTop)
        {
            StopSnapAnimation();
            _isSnapAnimating = true;

            double posX = fromLeft;
            double velX = 0.0;
            const double stiffness = 340.0;
            const double damping = 26.0;
            var sw = Stopwatch.StartNew();
            double lastSec = 0.0;

            _snapAnimTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(10)
            };
            _snapAnimTimer.Tick += (s, e) =>
            {
                double nowSec = sw.Elapsed.TotalSeconds;
                double dt = Math.Min(0.032, Math.Max(0.004, nowSec - lastSec));
                lastSec = nowSec;

                double ax = (toLeft - posX) * stiffness - velX * damping;
                velX += ax * dt;
                posX += velX * dt;
                Left = posX;
                Top = fixedTop;

                if ((Math.Abs(toLeft - posX) < 0.4 && Math.Abs(velX) < 4.0) || nowSec > 0.65)
                {
                    StopSnapAnimation();
                    Left = toLeft;
                    Top = fixedTop;
                }
            };
            _snapAnimTimer.Start();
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
            if (MockSandboxConfig.MockHost != HostClient.None) return true;
            return IsProcessAlive("Antigravity")
                || IsCodexRunning()
                || IsProcessAlive("claude")
                || IsProcessAlive("Code")
                || IsProcessAlive("Code - Insiders");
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

        public static HostClient ClassifyProcess(uint pid, string windowTitle)
        {
            if (MockSandboxConfig.MockHost != HostClient.None && !string.IsNullOrEmpty(windowTitle))
            {
                if (windowTitle.IndexOf("[MOCK-HOST:ClaudeCode]", StringComparison.OrdinalIgnoreCase) >= 0) return HostClient.ClaudeCode;
                if (windowTitle.IndexOf("[MOCK-HOST:Copilot]", StringComparison.OrdinalIgnoreCase) >= 0) return HostClient.Copilot;
                if (windowTitle.IndexOf("[MOCK-HOST:Codex]", StringComparison.OrdinalIgnoreCase) >= 0) return HostClient.Codex;
                if (windowTitle.IndexOf("[MOCK-HOST:Antigravity]", StringComparison.OrdinalIgnoreCase) >= 0) return HostClient.Antigravity;
            }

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
                    string pname = proc.ProcessName ?? "";
                    if (string.Equals(pname, "Antigravity", StringComparison.OrdinalIgnoreCase))
                    {
                        return HostClient.Antigravity;
                    }
                    if (string.Equals(pname, "codex", StringComparison.OrdinalIgnoreCase))
                    {
                        return HostClient.Codex;
                    }
                    if (string.Equals(pname, "claude", StringComparison.OrdinalIgnoreCase))
                    {
                        return HostClient.ClaudeCode;
                    }
                    if (string.Equals(pname, "Code", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(pname, "Code - Insiders", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(windowTitle) &&
                            windowTitle.IndexOf("claude", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return HostClient.ClaudeCode;
                        }
                        return HostClient.Copilot;
                    }
                    if ((string.Equals(pname, "WindowsTerminal", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(pname, "pwsh", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(pname, "powershell", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(pname, "cmd", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(pname, "ConEmu64", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(pname, "mintty", StringComparison.OrdinalIgnoreCase)) &&
                        !string.IsNullOrEmpty(windowTitle) &&
                        (windowTitle.IndexOf("Claude Code", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         windowTitle.IndexOf("\u2733", StringComparison.Ordinal) >= 0 && windowTitle.IndexOf("claude", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        return HostClient.ClaudeCode;
                    }
                }
            }
            catch
            {
            }
            return HostClient.None;
        }

        public static HostClient ClassifyProcess(uint pid)
        {
            return ClassifyProcess(pid, "");
        }

        private static HostClient DetectHostClient(IntPtr hwnd)
        {
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            string title = NativeMethods.ReadWindowTitle(hwnd);
            return ClassifyProcess(pid, title);
        }

        private const double SnapFieldRadius = 48.0;
        private const double SnapCommitRadius = 38.0;
        private const double LatchEnterRadius = 15.0;
        private const double LatchBreakRadius = 24.0;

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
            Rect workArea = SystemParameters.WorkArea;
            if (_hasLastTargetRect)
            {
                double scale = GetDpiScale();
                double l = _lastTargetRect.Left / scale;
                double t = _lastTargetRect.Top / scale;
                double r = _lastTargetRect.Right / scale;
                double b = _lastTargetRect.Bottom / scale;
                if (r - l > 120 && b - t > 80)
                {
                    // 与屏幕工作区求交集：自动剔除 Windows 最大化窗口自带的 ±8px 隐形边框，避免底部吸附掉进任务栏下方
                    double cl = Math.Max(l, workArea.Left);
                    double ct = Math.Max(t, workArea.Top);
                    double cr = Math.Min(r, workArea.Right);
                    double cb = Math.Min(b, workArea.Bottom);
                    if (cr - cl > 120 && cb - ct > 80)
                    {
                        return new Rect(cl, ct, cr - cl, cb - ct);
                    }
                    return new Rect(l, t, r - l, b - t);
                }
            }
            return workArea;
        }

        private void OnCapsuleLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _latchedEdge = DockEdge.None;
            _activeSnapEdge = DockEdge.None;
            _activeSnapStrength = 0.0;
            ResetGpuTranslateImmediate();
            ApplyTheme();
            if (_liquidOverlay != null) _liquidOverlay.HideGuideOnly();
            SaveCurrentPositionToPrefs();
        }

        private Rect GetCapsuleVisualRect(double winLeft, double winTop)
        {
            double w = ActualWidth > 20 ? ActualWidth : 190.0;
            double h = ActualHeight > 16 ? ActualHeight : 38.0;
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

        private static bool IsSideDockEdge(DockEdge edge)
        {
            return edge == DockEdge.Left || edge == DockEdge.Right;
        }

        private bool IsSavedVerticalLayout(HostClient client)
        {
            string name;
            if (client == HostClient.Codex) name = _prefs.CodexDockEdgeName;
            else if (client == HostClient.ClaudeCode) name = _prefs.ClaudeDockEdgeName;
            else if (client == HostClient.Copilot) name = _prefs.CopilotDockEdgeName;
            else name = _prefs.DockEdgeName;
            return string.Equals(name, "Left", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "Right", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "Vertical", StringComparison.OrdinalIgnoreCase);
        }

        private void SetSavedLayoutState(HostClient client, DockEdge edge, bool isVertical)
        {
            string val;
            if (edge != DockEdge.None)
            {
                val = edge.ToString();
            }
            else
            {
                val = isVertical ? "Vertical" : "";
            }

            if (client == HostClient.Codex) _prefs.CodexDockEdgeName = val;
            else if (client == HostClient.ClaudeCode) _prefs.ClaudeDockEdgeName = val;
            else if (client == HostClient.Copilot) _prefs.CopilotDockEdgeName = val;
            else _prefs.DockEdgeName = val;
        }

        private void SetDisplayDensity(DisplayDensity density, bool animate)
        {
            if (_displayDensity == density) return;
            _displayDensity = density;
            ApplyTheme();
            RenderPools(force: true);
            FitWindowToContent();

            if (animate && _capsuleBorder != null && _capsuleScale != null)
            {
                var dur = TimeSpan.FromMilliseconds(175);
                var back = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 };
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);
                var opAnim = new DoubleAnimation(0.75, 1.0, dur) { EasingFunction = ease };
                var sxAnim = new DoubleAnimation(0.92, 1.0, dur) { EasingFunction = back };
                var syAnim = new DoubleAnimation(0.92, 1.0, dur) { EasingFunction = back };
                sxAnim.Completed += (s, e) =>
                {
                    _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, null);
                    _capsuleBorder.Opacity = 1.0;
                    _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _capsuleScale.ScaleX = 1.0;
                    _capsuleScale.ScaleY = 1.0;
                };
                _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, opAnim);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, sxAnim);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, syAnim);
            }
        }

        private void SetVerticalLayout(bool vertical, bool animate)
        {
            if (_isVerticalLayout == vertical) return;
            _isVerticalLayout = vertical;
            ApplyTheme();
            RenderPools(force: true);
            FitWindowToContent();

            if (animate && _capsuleBorder != null && _capsuleScale != null)
            {
                var dur = TimeSpan.FromMilliseconds(185);
                var back = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.28 };
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                _capsuleBorder.RenderTransformOrigin = new Point(0.5, 0.5);
                var opAnim = new DoubleAnimation(0.76, 1.0, dur) { EasingFunction = ease };
                var sxAnim = new DoubleAnimation(0.94, 1.0, dur) { EasingFunction = back };
                var syAnim = new DoubleAnimation(0.94, 1.0, dur) { EasingFunction = back };
                sxAnim.Completed += (s, e) =>
                {
                    _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, null);
                    _capsuleBorder.Opacity = 1.0;
                    _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _capsuleScale.ScaleX = 1.0;
                    _capsuleScale.ScaleY = 1.0;
                };
                _capsuleBorder.BeginAnimation(UIElement.OpacityProperty, opAnim);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleXProperty, sxAnim);
                _capsuleScale.BeginAnimation(ScaleTransform.ScaleYProperty, syAnim);
            }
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
            else if (_activeClient == HostClient.ClaudeCode)
            {
                _prefs.ClaudeOffsetFromRight = newRight;
                _prefs.ClaudeOffsetFromTop = newTop;
                _prefs.HasClaudeOffset = true;
            }
            else if (_activeClient == HostClient.Copilot)
            {
                _prefs.CopilotOffsetFromRight = newRight;
                _prefs.CopilotOffsetFromTop = newTop;
                _prefs.HasCopilotOffset = true;
            }
            else
            {
                _prefs.OffsetFromRight = newRight;
                _prefs.OffsetFromTop = newTop;
            }
            SavePrefs();
        }

        private void ResetGpuTranslateImmediate()
        {
            if (_capsuleTranslate == null) return;
            _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            _capsuleTranslate.X = 0.0;
            _capsuleTranslate.Y = 0.0;
        }

        // 在 GPU 合成线程（满刷新率 60~144Hz 子像素插值）上平滑消除坐标跳变，彻底告别 Win32 MoveWindow 锯齿感
        private void PlayGpuSubpixelGlide(double offsetX, double offsetY, int durationMs, double backAmplitude)
        {
            if (_capsuleTranslate == null) return;
            double clampedX = Math.Max(-6.5, Math.Min(6.5, offsetX));
            double clampedY = Math.Max(-5.0, Math.Min(7.0, offsetY));
            var dur = TimeSpan.FromMilliseconds(durationMs);
            IEasingFunction ease = backAmplitude > 0.01
                ? (IEasingFunction)new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = backAmplitude }
                : new CubicEase { EasingMode = EasingMode.EaseOut };

            _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, null);

            if (Math.Abs(clampedX) > 0.2)
            {
                var ax = new DoubleAnimation(clampedX, 0.0, dur) { EasingFunction = ease };
                ax.Completed += (s, e) => { _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, null); _capsuleTranslate.X = 0.0; };
                _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, ax);
            }
            else
            {
                _capsuleTranslate.X = 0.0;
            }

            if (Math.Abs(clampedY) > 0.2)
            {
                var ay = new DoubleAnimation(clampedY, 0.0, dur) { EasingFunction = ease };
                ay.Completed += (s, e) => { _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, null); _capsuleTranslate.Y = 0.0; };
                _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, ay);
            }
            else
            {
                _capsuleTranslate.Y = 0.0;
            }
        }

        // 松手落锁瞬间：GPU 满帧率细腻微弹性贴边回弹（不模糊文字，仅产生精密磁吸落槽质感）
        private void PlayGpuDockSettle(DockEdge edge)
        {
            if (_capsuleTranslate == null) return;
            _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, null);

            double pushX = edge == DockEdge.Left ? -3.2 : (edge == DockEdge.Right ? 3.2 : 0.0);
            double pushY = edge == DockEdge.Top ? -2.8 : (edge == DockEdge.Bottom ? 3.2 : 0.0);

            if (Math.Abs(pushX) > 0.1)
            {
                var kx = new DoubleAnimationUsingKeyFrames();
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(pushX, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(65)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(-pushX * 0.32, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(175)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                kx.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(290)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                kx.Completed += (s, e) => { _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, null); _capsuleTranslate.X = 0.0; };
                _capsuleTranslate.BeginAnimation(TranslateTransform.XProperty, kx);
            }

            if (Math.Abs(pushY) > 0.1)
            {
                var ky = new DoubleAnimationUsingKeyFrames();
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(pushY, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(65)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(-pushY * 0.32, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(175)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                ky.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(290)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                ky.Completed += (s, e) => { _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, null); _capsuleTranslate.Y = 0.0; };
                _capsuleTranslate.BeginAnimation(TranslateTransform.YProperty, ky);
            }
        }

        private void OnCapsuleMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            HideHoverCard(immediate: true);
            DismissOnboardingCard(persist: true);
            if (e.ClickCount == 2)
            {
                e.Handled = true;
                SwitchVisualStyleAnimated(GetNextVisualStyle());
                return;
            }
            StopSnapAnimation();
            ResetGpuTranslateImmediate();
            if (_liquidOverlay != null) _liquidOverlay.HideAll();

            _isDragging = true;
            _hasAutoDodgeTarget = false;
            _hasAutoDodgeTargetY = false;
            _needsSolidBackdrop = false;
            _consecutiveDodges = 0;
            _activeSnapEdge = DockEdge.None;
            _latchedEdge = DockEdge.None;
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
            double dockBottom = host.Bottom - h - 4.0;
            double dockLeft = host.Left + 4.0;
            double dockRight = host.Right - w - 4.0;

            double dTop = Math.Abs(rawTop - dockTop);
            double dBottom = Math.Abs(rawTop - dockBottom);
            double dLeft = Math.Abs(rawLeft - dockLeft);
            double dRight = Math.Abs(rawLeft - dockRight);

            bool withinX = rawLeft + w >= host.Left - 24 && rawLeft <= host.Right + 24;
            bool withinY = rawTop + h >= host.Top - 24 && rawTop <= host.Bottom + 24;

            DockEdge prevLatched = _latchedEdge;

            // 1. 磁吸滑轨滞回判定：拖入 24px 主动“咔嗒”吸上滑轨，往外拉超过 44px 才干脆脱轨（绝不临界抽搐）
            if (_latchedEdge != DockEdge.None)
            {
                bool breakOut = false;
                if (_latchedEdge == DockEdge.Top && (!withinX || dTop > LatchBreakRadius)) breakOut = true;
                else if (_latchedEdge == DockEdge.Bottom && (!withinX || dBottom > LatchBreakRadius)) breakOut = true;
                else if (_latchedEdge == DockEdge.Left && (!withinY || dLeft > LatchBreakRadius)) breakOut = true;
                else if (_latchedEdge == DockEdge.Right && (!withinY || dRight > LatchBreakRadius)) breakOut = true;

                if (breakOut)
                {
                    _latchedEdge = DockEdge.None;
                }
            }

            if (_latchedEdge == DockEdge.None)
            {
                double bestLatchDist = LatchEnterRadius;
                DockEdge candLatch = DockEdge.None;
                if (withinX && dTop <= bestLatchDist) { bestLatchDist = dTop; candLatch = DockEdge.Top; }
                if (withinX && dBottom <= bestLatchDist) { bestLatchDist = dBottom; candLatch = DockEdge.Bottom; }
                if (withinY && dLeft <= bestLatchDist) { bestLatchDist = dLeft; candLatch = DockEdge.Left; }
                if (withinY && dRight <= bestLatchDist) { bestLatchDist = dRight; candLatch = DockEdge.Right; }
                _latchedEdge = candLatch;
            }

            double finalLeft = rawLeft;
            double finalTop = rawTop;
            DockEdge nearestEdge = DockEdge.None;
            double nearestDist = double.MaxValue;

            if (_latchedEdge != DockEdge.None)
            {
                // 已在磁吸滑轨上：法线方向锁定贴边，切线方向丝滑顺轨滑行（靠近角落时同时带柔和角点吸附）
                nearestEdge = _latchedEdge;
                nearestDist = 0.0;
                if (_latchedEdge == DockEdge.Top)
                {
                    finalTop = dockTop;
                    if (dLeft <= LatchEnterRadius) finalLeft = dockLeft;
                    else if (dRight <= LatchEnterRadius) finalLeft = dockRight;
                }
                else if (_latchedEdge == DockEdge.Bottom)
                {
                    finalTop = dockBottom;
                    if (dLeft <= LatchEnterRadius) finalLeft = dockLeft;
                    else if (dRight <= LatchEnterRadius) finalLeft = dockRight;
                }
                else if (_latchedEdge == DockEdge.Left)
                {
                    finalLeft = dockLeft;
                    if (dTop <= LatchEnterRadius) finalTop = dockTop;
                    else if (dBottom <= LatchEnterRadius) finalTop = dockBottom;
                }
                else if (_latchedEdge == DockEdge.Right)
                {
                    finalLeft = dockRight;
                    if (dTop <= LatchEnterRadius) finalTop = dockTop;
                    else if (dBottom <= LatchEnterRadius) finalTop = dockBottom;
                }
            }
            else
            {
                // 尚未上轨但进入 48px 感应场：极轻柔的引力提示（不粘手）
                if (withinX && dTop < SnapFieldRadius)
                {
                    double t = 1.0 - dTop / SnapFieldRadius;
                    finalTop = rawTop + (dockTop - rawTop) * (0.15 * t * t);
                    if (dTop < nearestDist) { nearestDist = dTop; nearestEdge = DockEdge.Top; }
                }
                else if (withinX && dBottom < SnapFieldRadius)
                {
                    double t = 1.0 - dBottom / SnapFieldRadius;
                    finalTop = rawTop + (dockBottom - rawTop) * (0.15 * t * t);
                    if (dBottom < nearestDist) { nearestDist = dBottom; nearestEdge = DockEdge.Bottom; }
                }

                if (withinY && dLeft < SnapFieldRadius)
                {
                    double t = 1.0 - dLeft / SnapFieldRadius;
                    finalLeft = rawLeft + (dockLeft - rawLeft) * (0.15 * t * t);
                    if (dLeft < nearestDist) { nearestDist = dLeft; nearestEdge = DockEdge.Left; }
                }
                else if (withinY && dRight < SnapFieldRadius)
                {
                    double t = 1.0 - dRight / SnapFieldRadius;
                    finalLeft = rawLeft + (dockRight - rawLeft) * (0.15 * t * t);
                    if (dRight < nearestDist) { nearestDist = dRight; nearestEdge = DockEdge.Right; }
                }
            }

            // 限位在可见工作区内，防止拖到屏幕底边/任务栏下导致丢失
            Rect wa = SystemParameters.WorkArea;
            if (finalLeft < wa.Left) finalLeft = wa.Left;
            if (finalLeft > wa.Right - w) finalLeft = Math.Max(wa.Left, wa.Right - w);
            if (finalTop < wa.Top) finalTop = wa.Top;
            if (finalTop > wa.Bottom - h) finalTop = Math.Max(wa.Top, wa.Bottom - h);

            double prevLeft = Left;
            double prevTop = Top;
            Left = finalLeft;
            Top = finalTop;

            // 状态跳变（刚吸上滑轨 或 刚脱离滑轨）时：用 GPU 子像素动画丝滑过渡并仅在此刻刷新 1 次边框高亮
            if (_latchedEdge != prevLatched)
            {
                ApplyTheme();
                PlayGpuSubpixelGlide(prevLeft - finalLeft, prevTop - finalTop, _latchedEdge != DockEdge.None ? 190 : 150, _latchedEdge != DockEdge.None ? 0.35 : 0.0);
            }

            if (nearestEdge != DockEdge.None)
            {
                double strength = _latchedEdge != DockEdge.None
                    ? 1.0
                    : Math.Max(0.0, Math.Min(1.0, 1.0 - nearestDist / SnapFieldRadius));
                _activeSnapEdge = nearestEdge;
                _activeSnapStrength = strength;

                var overlay = EnsureLiquidOverlay();
                overlay.UpdateEdgeGuide(
                    host,
                    GetCapsuleVisualRect(finalLeft, finalTop),
                    nearestEdge,
                    strength,
                    _latchedEdge != DockEdge.None,
                    GetPrimaryStatusAccentColor(),
                    _isDarkTheme,
                    GetCurrentVisualStyle()
                );
            }
            else if (_activeSnapEdge != DockEdge.None)
            {
                _activeSnapEdge = DockEdge.None;
                _activeSnapStrength = 0.0;
                if (_liquidOverlay != null) _liquidOverlay.HideGuideOnly();
            }
        }

        private void OnCapsuleMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            DockEdge wasLatched = _latchedEdge;
            _latchedEdge = DockEdge.None;
            _lastManualDragUtc = DateTime.UtcNow;
            _lastHeaderScanUtc = DateTime.MinValue;
            _lastAutoDodgeUtc = DateTime.MinValue;
            ReleaseMouseCapture();

            Rect host = GetHostBoundsDip();
            double w = ActualWidth > 20 ? ActualWidth : 190.0;
            double h = ActualHeight > 16 ? ActualHeight : 38.0;

            double dockTop = host.Top + 1.0;
            double dockBottom = host.Bottom - h - 4.0;
            double dockLeft = host.Left + 4.0;
            double dockRight = host.Right - w - 4.0;

            double curLeft = Left;
            double curTop = Top;

            bool withinX = curLeft + w >= host.Left - 24 && curLeft <= host.Right + 24;
            bool withinY = curTop + h >= host.Top - 24 && curTop <= host.Bottom + 24;

            double targetLeft = curLeft;
            double targetTop = curTop;
            DockEdge primarySnap = DockEdge.None;
            double bestDist = double.MaxValue;

            bool snapTop = false;
            bool snapBottom = false;
            bool snapLeft = false;
            bool snapRight = false;

            if (withinX)
            {
                double dTop = Math.Abs(curTop - dockTop);
                double dBottom = Math.Abs(curTop - dockBottom);
                if (dTop <= SnapCommitRadius && dTop <= dBottom)
                {
                    snapTop = true;
                    targetTop = dockTop;
                    if (dTop < bestDist) { bestDist = dTop; primarySnap = DockEdge.Top; }
                }
                else if (dBottom <= SnapCommitRadius)
                {
                    snapBottom = true;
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
                    snapLeft = true;
                    targetLeft = dockLeft;
                    if (dLeft < bestDist) { bestDist = dLeft; primarySnap = DockEdge.Left; }
                }
                else if (dRight <= SnapCommitRadius)
                {
                    snapRight = true;
                    targetLeft = dockRight;
                    if (dRight < bestDist) { bestDist = dRight; primarySnap = DockEdge.Right; }
                }
            }

            if (wasLatched != DockEdge.None && primarySnap == DockEdge.None)
            {
                primarySnap = wasLatched;
            }

            _activeSnapEdge = DockEdge.None;
            _activeSnapStrength = 0.0;
            ApplyTheme();

            // 仅在主动吸附左右边缘时切为竖屏，仅在主动吸附上下边缘时切回横屏；自由拖离保持当前形态不变
            bool wantVertical = _isVerticalLayout;
            if (primarySnap == DockEdge.Left || primarySnap == DockEdge.Right)
            {
                wantVertical = true;
            }
            else if (primarySnap == DockEdge.Top || primarySnap == DockEdge.Bottom)
            {
                wantVertical = false;
            }

            bool layoutSwitched = false;
            if (wantVertical != _isVerticalLayout)
            {
                layoutSwitched = true;
                double centerX = curLeft + w * 0.5;
                double centerY = curTop + h * 0.5;
                SetVerticalLayout(wantVertical, animate: true);
                double newW = ActualWidth > 20 ? ActualWidth : w;
                double newH = ActualHeight > 16 ? ActualHeight : h;

                Rect wa2 = SystemParameters.WorkArea;
                if (snapLeft) targetLeft = host.Left + 4.0;
                else if (snapRight) targetLeft = host.Right - newW - 4.0;
                else targetLeft = centerX - newW * 0.5;

                if (snapTop) targetTop = host.Top + 1.0;
                else if (snapBottom) targetTop = host.Bottom - newH - 4.0;
                else targetTop = centerY - newH * 0.5;

                targetLeft = Math.Max(wa2.Left, Math.Min(wa2.Right - newW, targetLeft));
                targetTop = Math.Max(wa2.Top, Math.Min(wa2.Bottom - newH, targetTop));
                // 形态变形瞬间先把起跑点按新锚点对齐，避免右侧变窄后先往左闪空一大截再往右弹！
                if (snapRight && Math.Abs(curLeft - targetLeft) > 24.0)
                {
                    curLeft = Math.Max(targetLeft - 18.0, curLeft);
                }
                if (snapLeft && Math.Abs(curLeft - targetLeft) > 24.0)
                {
                    curLeft = Math.Min(targetLeft + 18.0, curLeft);
                }
            }

            SetSavedLayoutState(_activeClient, primarySnap, _isVerticalLayout);

            if (primarySnap != DockEdge.None)
            {
                double remDist = Math.Sqrt((targetLeft - curLeft) * (targetLeft - curLeft) + (targetTop - curTop) * (targetTop - curTop));
                if (remDist <= 8.0 && !layoutSwitched)
                {
                    // 已在磁吸滑轨上松手：零 MoveWindow 锯齿，直接跑 GPU 满帧率微弹性落锁 + 边缘流光舒展融化！
                    Left = targetLeft;
                    Top = targetTop;
                    SaveCurrentPositionToPrefs();
                    PlayGpuDockSettle(primarySnap);
                    var ov = EnsureLiquidOverlay();
                    ov.TriggerMergeShimmer(
                        host,
                        GetCapsuleVisualRect(targetLeft, targetTop),
                        primarySnap,
                        GetPrimaryStatusAccentColor(),
                        _isDarkTheme,
                        GetCurrentVisualStyle()
                    );
                }
                else
                {
                    StartSpringDockAnimation(curLeft, curTop, targetLeft, targetTop, host, primarySnap);
                }
            }
            else
            {
                if (_liquidOverlay != null) _liquidOverlay.HideGuideOnly();
                SaveCurrentPositionToPrefs();
            }
        }

        // 远距离松手吸入（56px ~ 8px）：平滑阻尼推进 + 触边交棒给 GPU 子像素弹性落锁与高光水线融合
        private void StartSpringDockAnimation(double fromLeft, double fromTop, double toLeft, double toTop, Rect host, DockEdge primaryEdge)
        {
            StopSnapAnimation();
            _isSnapAnimating = true;

            Color accent = GetPrimaryStatusAccentColor();
            var sw = Stopwatch.StartNew();
            const double durationMs = 185.0;

            _snapAnimTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(8)
            };
            _snapAnimTimer.Tick += (s, e) =>
            {
                double t = sw.Elapsed.TotalMilliseconds / durationMs;
                if (t >= 1.0)
                {
                    StopSnapAnimation();
                    Left = toLeft;
                    Top = toTop;
                    SaveCurrentPositionToPrefs();

                    PlayGpuDockSettle(primaryEdge);
                    var ov = EnsureLiquidOverlay();
                    ov.TriggerMergeShimmer(
                        host,
                        GetCapsuleVisualRect(toLeft, toTop),
                        primaryEdge,
                        accent,
                        _isDarkTheme,
                        GetCurrentVisualStyle()
                    );
                    return;
                }

                // 指数滑入曲线，触边瞬间无缝衔接 PlayGpuDockSettle 的 GPU 微过冲回弹
                double ease = 1.0 - Math.Pow(1.0 - t, 2.8);
                Left = fromLeft + (toLeft - fromLeft) * ease;
                Top = fromTop + (toTop - fromTop) * ease;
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

    // 标准 MCP (Model Context Protocol, stdio JSON-RPC 2.0) 服务端：
    // 除静默拉起悬浮 HUD 外，直接向 AI Agent 暴露实时额度查询 Tools 与 Resources
    // 记录用户主动点击「退出额度胶囊」时的活跃宿主根进程签名，
    // 防止同时运行多个客户端（如 Codex + Antigravity）或客户端新建会话重连 MCP 时把胶囊强行复活；
    // 一旦用户新开/重启任意支持的客户端（出现新根进程 PID）或手动重启胶囊，自动解除抑制。
    public static class ManualExitGuard
    {
        private static string GetSuppressFilePath()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return System.IO.Path.Combine(profile, ".gemini", "antigravity", "plugin_data", "quota-bar", "manual_exit_suppress.txt");
        }

        private static List<string> CollectActiveHostRootTokens()
        {
            var tokens = new List<string>();
            string[] hostNames = new string[] { "Antigravity", "codex", "Code", "Code - Insiders", "claude" };
            foreach (string name in hostNames)
            {
                int rootPid = FindEarliestPidByProcessName(name);
                if (rootPid > 0)
                {
                    tokens.Add(name.ToLowerInvariant() + ":" + rootPid);
                }
            }
            return tokens;
        }

        private static int FindEarliestPidByProcessName(string processName)
        {
            int bestPid = -1;
            DateTime earliestUtc = DateTime.MaxValue;
            try
            {
                Process[] procs = Process.GetProcessesByName(processName);
                if (procs != null)
                {
                    foreach (Process p in procs)
                    {
                        try
                        {
                            DateTime st = DateTime.MaxValue;
                            try { st = p.StartTime.ToUniversalTime(); } catch { }
                            if (bestPid < 0 || st < earliestUtc || (st == earliestUtc && p.Id < bestPid))
                            {
                                earliestUtc = st;
                                bestPid = p.Id;
                            }
                        }
                        catch { }
                        finally
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }
            }
            catch { }
            return bestPid;
        }

        public static void RecordManualExit()
        {
            if (MockSandboxConfig.MockHost != HostClient.None) return;
            try
            {
                string path = GetSuppressFilePath();
                string dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                List<string> tokens = CollectActiveHostRootTokens();
                File.WriteAllText(path, string.Join(",", tokens.ToArray()), new UTF8Encoding(false));
            }
            catch { }
        }

        public static void ClearSuppression()
        {
            try
            {
                string path = GetSuppressFilePath();
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        public static bool ShouldSuppressAutoLaunch()
        {
            try
            {
                string path = GetSuppressFilePath();
                if (!File.Exists(path)) return false;

                string raw = (File.ReadAllText(path, Encoding.UTF8) ?? "").Trim();
                var savedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (raw.Length > 0)
                {
                    foreach (string part in raw.Split(','))
                    {
                        string t = part.Trim();
                        if (t.Length > 0) savedSet.Add(t);
                    }
                }

                List<string> currentTokens = CollectActiveHostRootTokens();
                if (currentTokens.Count == 0)
                {
                    ClearSuppression();
                    return false;
                }

                // 只要检测到任何一个新启动/重启后的宿主根进程 PID（不在退出时记录的旧集合中），立即解除抑制
                foreach (string cur in currentTokens)
                {
                    if (!savedSet.Contains(cur))
                    {
                        ClearSuppression();
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public static class McpLauncherHost
    {
        private const string SingleInstanceMutexName = "AntigravityQuotaCapsule_SingleInstance_Mutex";

        public static void Run()
        {
            EnsureCapsuleGuiRunning(false);
            StartStartupEnsureWatchdog();

            var agClient = new AntigravityLiveClient();
            var codexClient = new CodexLiveClient();
            var copilotClient = new CopilotLiveClient();
            var claudeClient = new ClaudeCodeLiveClient();

            try
            {
                var utf8NoBom = new UTF8Encoding(false);
                using (var reader = new StreamReader(Console.OpenStandardInput(), utf8NoBom))
                using (var writer = new StreamWriter(Console.OpenStandardOutput(), utf8NoBom))
                {
                    writer.NewLine = "\n";
                    string line;
                    while ((line = ReadBoundedLine(reader, 65536)) != null)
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
                            EnsureCapsuleGuiRunning(false);
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"protocolVersion\":\"2024-11-05\",\"capabilities\":{\"tools\":{},\"resources\":{}},\"serverInfo\":{\"name\":\"quota-capsule\",\"version\":\"" + UpdateChecker.CurrentVersion + "\"}}}";
                        }
                        else if (trimmed.IndexOf("\"tools/list\"", StringComparison.Ordinal) >= 0)
                        {
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"tools\":[" +
                                "{\"name\":\"get_quota_status\",\"description\":\"Fetch real-time remaining model quotas and reset timestamps for Antigravity 2.0, OpenAI Codex, VS Code (GitHub Copilot), and Claude Code.\",\"inputSchema\":{\"type\":\"object\",\"properties\":{\"client\":{\"type\":\"string\",\"enum\":[\"all\",\"antigravity\",\"codex\",\"copilot\",\"claudecode\"],\"description\":\"Target client to query (default: all).\"}}}}," +
                                "{\"name\":\"get_capsule_status\",\"description\":\"Return Quota Capsule HUD runtime status, version, supported clients, active visual skin, tray status, and saved docking preferences.\",\"inputSchema\":{\"type\":\"object\",\"properties\":{}}}," +
                                "{\"name\":\"capsule_ping\",\"description\":\"Ensure the floating Quota Capsule HUD process is running on Windows.\",\"inputSchema\":{\"type\":\"object\",\"properties\":{}}}" +
                            "]}}";
                        }
                        else if (trimmed.IndexOf("\"tools/call\"", StringComparison.Ordinal) >= 0)
                        {
                            string payloadText = HandleToolCall(trimmed, agClient, codexClient, copilotClient, claudeClient);
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"content\":[{\"type\":\"text\",\"text\":\"" + EscapeJsonString(payloadText) + "\"}]}}";
                        }
                        else if (trimmed.IndexOf("\"resources/list\"", StringComparison.Ordinal) >= 0)
                        {
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"resources\":[{\"uri\":\"quota://live/status\",\"name\":\"Live Model Quotas\",\"description\":\"Real-time remaining model quotas and reset countdowns for Antigravity 2.0, OpenAI Codex, VS Code (GitHub Copilot), and Claude Code.\",\"mimeType\":\"application/json\"}]}}";
                        }
                        else if (trimmed.IndexOf("\"resources/read\"", StringComparison.Ordinal) >= 0)
                        {
                            string jsonText = BuildQuotaJson("all", agClient, codexClient, copilotClient, claudeClient);
                            resp = "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":{\"contents\":[{\"uri\":\"quota://live/status\",\"mimeType\":\"application/json\",\"text\":\"" + EscapeJsonString(jsonText) + "\"}]}}";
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
            finally
            {
                try { codexClient.Dispose(); } catch { }
            }
        }

        private static bool IsCapsuleGuiAlreadyRunning()
        {
            try
            {
                using (Mutex existing = Mutex.OpenExisting(SingleInstanceMutexName))
                {
                    return existing != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void StartStartupEnsureWatchdog()
        {
            try
            {
                var t = new Thread(delegate()
                {
                    int[] delaysMs = new int[] { 3000, 5000 };
                    foreach (int ms in delaysMs)
                    {
                        Thread.Sleep(ms);
                        if (!IsCapsuleGuiAlreadyRunning())
                        {
                            EnsureCapsuleGuiRunning(false);
                        }
                        else
                        {
                            return;
                        }
                    }
                });
                t.IsBackground = true;
                t.Start();
            }
            catch
            {
            }
        }

        private static void EnsureCapsuleGuiRunning(bool forceExplicit)
        {
            if (forceExplicit)
            {
                ManualExitGuard.ClearSuppression();
            }
            else if (ManualExitGuard.ShouldSuppressAutoLaunch())
            {
                return;
            }

            if (IsCapsuleGuiAlreadyRunning())
            {
                return;
            }

            string selfExe = null;
            try
            {
                selfExe = Process.GetCurrentProcess().MainModule.FileName;
            }
            catch
            {
                return;
            }
            if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
            {
                return;
            }

            string workDir = System.IO.Path.GetDirectoryName(selfExe);
            // 优先使用 ShellExecute 脱离父 MCP 进程的 stdio 句柄与 Job Object，避免随受限子进程被回收
            try
            {
                var shellPsi = new ProcessStartInfo
                {
                    FileName = selfExe,
                    WorkingDirectory = workDir,
                    UseShellExecute = true
                };
                Process.Start(shellPsi);
                return;
            }
            catch
            {
            }

            // 极少数禁用 ShellExecute 的环境下回退到直启
            try
            {
                var fallbackPsi = new ProcessStartInfo
                {
                    FileName = selfExe,
                    WorkingDirectory = workDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(fallbackPsi);
            }
            catch
            {
            }
        }

        private static string HandleToolCall(
            string requestJson,
            AntigravityLiveClient agClient,
            CodexLiveClient codexClient,
            CopilotLiveClient copilotClient,
            ClaudeCodeLiveClient claudeClient)
        {
            if (requestJson.IndexOf("\"get_quota_status\"", StringComparison.Ordinal) >= 0)
            {
                string target = "all";
                if (requestJson.IndexOf("\"antigravity\"", StringComparison.OrdinalIgnoreCase) >= 0) target = "antigravity";
                else if (requestJson.IndexOf("\"codex\"", StringComparison.OrdinalIgnoreCase) >= 0) target = "codex";
                else if (requestJson.IndexOf("\"copilot\"", StringComparison.OrdinalIgnoreCase) >= 0
                    || requestJson.IndexOf("\"vscode\"", StringComparison.OrdinalIgnoreCase) >= 0) target = "copilot";
                else if (requestJson.IndexOf("\"claudecode\"", StringComparison.OrdinalIgnoreCase) >= 0
                    || requestJson.IndexOf("\"claude\"", StringComparison.OrdinalIgnoreCase) >= 0) target = "claudecode";
                return BuildQuotaJson(target, agClient, codexClient, copilotClient, claudeClient);
            }
            if (requestJson.IndexOf("\"get_capsule_status\"", StringComparison.Ordinal) >= 0)
            {
                return BuildCapsuleStatusJson();
            }
            EnsureCapsuleGuiRunning(true);
            return "QuotaCapsule is running (v" + UpdateChecker.CurrentVersion + ").";
        }

        private static string BuildQuotaJson(
            string target,
            AntigravityLiveClient agClient,
            CodexLiveClient codexClient,
            CopilotLiveClient copilotClient,
            ClaudeCodeLiveClient claudeClient)
        {
            var sb = new StringBuilder();
            sb.Append("{\"version\":\"").Append(UpdateChecker.CurrentVersion).Append("\",\"queriedAt\":\"")
              .Append(DateTime.UtcNow.ToString("o")).Append("\"");

            CapsulePrefs mcpPrefs = LoadPrefsStatic();

            if (target == "all" || target == "antigravity")
            {
                QuotaSnapshot agSnap = null;
                try { agSnap = agClient.QueryLiveSnapshot(); } catch { }
                sb.Append(",\"antigravity\":").Append(SerializeSnapshot(HostClient.Antigravity, agSnap, mcpPrefs));
            }
            if (target == "all" || target == "codex")
            {
                QuotaSnapshot cxSnap = null;
                try { cxSnap = codexClient.QueryLiveSnapshot(); } catch { }
                sb.Append(",\"codex\":").Append(SerializeSnapshot(HostClient.Codex, cxSnap, mcpPrefs));
            }
            if (target == "all" || target == "copilot")
            {
                QuotaSnapshot cpSnap = null;
                try { cpSnap = copilotClient.QueryLiveSnapshot(); } catch { }
                sb.Append(",\"copilot\":").Append(SerializeSnapshot(HostClient.Copilot, cpSnap, mcpPrefs));
            }
            if (target == "all" || target == "claudecode")
            {
                QuotaSnapshot clSnap = null;
                try { clSnap = claudeClient.QueryLiveSnapshot(); } catch { }
                sb.Append(",\"claudecode\":").Append(SerializeSnapshot(HostClient.ClaudeCode, clSnap, mcpPrefs));
            }
            sb.Append("}");
            return sb.ToString();
        }

        private static CapsulePrefs LoadPrefsStatic()
        {
            try
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string prefsPath = System.IO.Path.Combine(profile, ".gemini", "antigravity", "plugin_data", "quota-bar", "capsule_prefs.json");
                if (File.Exists(prefsPath))
                {
                    string raw = File.ReadAllText(prefsPath, Encoding.UTF8);
                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(raw)))
                    {
                        var ser = new DataContractJsonSerializer(typeof(CapsulePrefs));
                        return ser.ReadObject(ms) as CapsulePrefs;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string SerializeSnapshot(HostClient client, QuotaSnapshot snap, CapsulePrefs prefs)
        {
            SubscriptionExpiryInfo subInfo = SubscriptionExpiryService.Evaluate(client, snap, prefs, DateTime.Now);
            if (snap == null) return "{\"ok\":false,\"error\":\"unavailable\",\"pools\":[]" + SerializeSubscriptionJsonFragment(subInfo) + "}";
            var sb = new StringBuilder();
            sb.Append("{\"ok\":").Append(snap.Ok ? "true" : "false");
            if (!string.IsNullOrEmpty(snap.Error))
            {
                sb.Append(",\"error\":\"").Append(EscapeJsonString(snap.Error)).Append("\"");
            }
            sb.Append(",\"pools\":[");
            if (snap.Pools != null)
            {
                for (int i = 0; i < snap.Pools.Count; i++)
                {
                    QuotaPool p = snap.Pools[i];
                    if (i > 0) sb.Append(",");
                    sb.Append("{\"name\":\"").Append(EscapeJsonString(p.Name ?? "")).Append("\"")
                      .Append(",\"remainingPercent\":").Append(p.RemainingPercent)
                      .Append(",\"status\":\"").Append(EscapeJsonString(p.Status ?? "")).Append("\"");
                    if (!string.IsNullOrEmpty(p.SecondaryNote))
                    {
                        sb.Append(",\"secondaryNote\":\"").Append(EscapeJsonString(p.SecondaryNote)).Append("\"");
                    }
                    if (!string.IsNullOrEmpty(p.ResetAtIso))
                    {
                        sb.Append(",\"resetAt\":\"").Append(EscapeJsonString(p.ResetAtIso)).Append("\"");
                    }
                    sb.Append("}");
                }
            }
            sb.Append("]").Append(SerializeSubscriptionJsonFragment(subInfo)).Append("}");
            return sb.ToString();
        }

        private static string SerializeSubscriptionJsonFragment(SubscriptionExpiryInfo info)
        {
            if (info == null || !info.HasExpiry) return "";
            var sb = new StringBuilder();
            sb.Append(",\"subscription\":{")
              .Append("\"daysRemaining\":").Append(info.DaysRemaining)
              .Append(",\"status\":\"").Append(EscapeJsonString(info.Severity ?? "normal")).Append("\"")
              .Append(",\"source\":\"").Append(info.IsManual ? "manual" : "auto").Append("\"")
              .Append(",\"monthlyAutoRoll\":").Append(info.MonthlyAutoRoll ? "true" : "false");
            if (!string.IsNullOrEmpty(info.PlanName))
            {
                sb.Append(",\"plan\":\"").Append(EscapeJsonString(info.PlanName)).Append("\"");
            }
            sb.Append("}");
            return sb.ToString();
        }

        private static string BuildCapsuleStatusJson()
        {
            string style = "ghost";
            string dock = "Top";
            try
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string prefsPath = System.IO.Path.Combine(profile, ".gemini", "antigravity", "plugin_data", "quota-bar", "capsule_prefs.json");
                if (File.Exists(prefsPath))
                {
                    string raw = File.ReadAllText(prefsPath, Encoding.UTF8);
                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(raw)))
                    {
                        var ser = new DataContractJsonSerializer(typeof(CapsulePrefs));
                        var prefs = ser.ReadObject(ms) as CapsulePrefs;
                        if (prefs != null)
                        {
                            if (!string.IsNullOrEmpty(prefs.VisualStyle)) style = prefs.VisualStyle;
                            if (!string.IsNullOrEmpty(prefs.DockEdgeName)) dock = prefs.DockEdgeName;
                        }
                    }
                }
            }
            catch { }

            bool guiRunning = IsCapsuleGuiAlreadyRunning();

            return "{\"running\":" + (guiRunning ? "true" : "false") +
                ",\"version\":\"" + UpdateChecker.CurrentVersion + "\"" +
                ",\"visualStyle\":\"" + EscapeJsonString(style) + "\"" +
                ",\"dockEdge\":\"" + EscapeJsonString(dock) + "\"" +
                ",\"trayIcon\":true" +
                ",\"supportedClients\":[\"antigravity\",\"codex\",\"copilot\",\"claudecode\"]}";
        }

        private static string EscapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '\\') sb.Append("\\\\");
                else if (ch == '"') sb.Append("\\\"");
                else if (ch == '\r') sb.Append("\\r");
                else if (ch == '\n') sb.Append("\\n");
                else if (ch == '\t') sb.Append("\\t");
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        public static string ReadBoundedLine(TextReader reader, int maxChars)
        {
            if (reader == null) return null;
            var sb = new StringBuilder();
            bool overflow = false;
            int ch;
            while ((ch = reader.Read()) != -1)
            {
                if (ch == '\n')
                {
                    return overflow ? "" : sb.ToString();
                }
                if (ch == '\r') continue;
                if (sb.Length < maxChars)
                {
                    sb.Append((char)ch);
                }
                else
                {
                    overflow = true;
                }
            }
            if (sb.Length == 0 && !overflow) return null;
            return overflow ? "" : sb.ToString();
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
                    if (string.Equals(a, "--lang=en", StringComparison.OrdinalIgnoreCase))
                    {
                        I18n.SetLanguageOverride(false);
                    }
                    else if (string.Equals(a, "--lang=zh", StringComparison.OrdinalIgnoreCase))
                    {
                        I18n.SetLanguageOverride(true);
                    }
                    else if (a.StartsWith("--mock-host=", StringComparison.OrdinalIgnoreCase))
                    {
                        string hv = a.Substring("--mock-host=".Length).Trim();
                        if (string.Equals(hv, "claudecode", StringComparison.OrdinalIgnoreCase)) MockSandboxConfig.MockHost = HostClient.ClaudeCode;
                        else if (string.Equals(hv, "copilot", StringComparison.OrdinalIgnoreCase)) MockSandboxConfig.MockHost = HostClient.Copilot;
                        else if (string.Equals(hv, "codex", StringComparison.OrdinalIgnoreCase)) MockSandboxConfig.MockHost = HostClient.Codex;
                        else if (string.Equals(hv, "antigravity", StringComparison.OrdinalIgnoreCase)) MockSandboxConfig.MockHost = HostClient.Antigravity;
                    }
                    else if (a.StartsWith("--mock-data=", StringComparison.OrdinalIgnoreCase))
                    {
                        MockSandboxConfig.MockDataPath = a.Substring("--mock-data=".Length).Trim().Trim('"');
                    }
                    else if (string.Equals(a, "--show-onboarding", StringComparison.OrdinalIgnoreCase))
                    {
                        MockSandboxConfig.ForceShowOnboarding = true;
                    }
                }
            }

            // 沙盒模式下使用独立互斥锁，避免与桌面正在运行的正式胶囊冲突
            string mutexName = MockSandboxConfig.MockHost != HostClient.None
                ? ("AntigravityQuotaCapsule_MockSandbox_" + MockSandboxConfig.MockHost)
                : "AntigravityQuotaCapsule_SingleInstance_Mutex";

            // 重启瞬间若旧进程尚未完全释放互斥锁，短暂重试最多 3 次，杜绝重启后界面偶发未拉起
            Mutex mutex = null;
            bool createdNew = false;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                mutex = new Mutex(true, mutexName, out createdNew);
                if (createdNew) break;
                mutex.Dispose();
                mutex = null;
                if (attempt < 3) Thread.Sleep(300);
            }
            if (!createdNew || mutex == null)
            {
                return;
            }
            using (mutex)
            {
                if (MockSandboxConfig.MockHost == HostClient.None)
                {
                    ManualExitGuard.ClearSuppression();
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
