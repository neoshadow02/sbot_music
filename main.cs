// =============================================================================
// sbot_music — Streamer.bot Music Controller, Song-Request Queue & Now-Playing
// Providers: Spotify (OAuth2 PKCE + Connect API), Tidal (OAuth2 PKCE + SMTC),
//            YouTube Music (Data API v3 + oEmbed + SMTC), Amazon Music (SMTC),
//            Universal Windows SMTC Bridge (WinRT Session Listener)
// Compatible with: C# 7.3 / .NET Framework 4.8 (Streamer.bot v1.0.7+)
// MIT License — neoshadow02/sbot_music
// =============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    // =========================================================================
    // 01. CONSTANTS & PLUGIN METADATA
    // =========================================================================
    private const string ScriptVersion = "1.2.1";
    private const string BuiltDevSha = "";
    private const string DefaultUpdateChannel = "dev";
    private const bool RequireSha256Verification = true;

    private const string ProjectName = "Music Controller";
    private const string LogTag = "[sbot_music]";
    private const string GlobalPrefix = "sbot_music_";

    private const string GitHubRepoOwner = "neoshadow02";
    private const string GitHubRepoName = "sbot_music";
    private const string GitHubRepoUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName;
    private const string GitHubLatestReleaseUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubDevCommitUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits/dev";
    private const string GitHubReleasesFallbackUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubDevBranchUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/tree/dev";
    private const string GitHubReleaseUrlPrefix = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/";
    private const string GitHubRawFileUrlTemplate = "https://raw.githubusercontent.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/{0}/{1}";
    private const string GitHubDevCommitsListUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits?sha=dev&per_page=20";
    private const string GitHubReleasesListUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases?per_page=15";
    private const string GitHubDevCommitsWebUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits/dev";
    private const string GitHubReleasesWebUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases";

    private const string PluginsRootFolderName = "plugins";
    private const string PluginDataFolderName = "data";
    private const string PluginBackupsFolderName = "backups";
    private const string PluginUpdatesFolderName = "updates";
    private const string PluginSettingsFileName = "settings.json";
    private const string PluginQueueFileName = "queue.json";
    private const string PluginReadmeLinkFileName = "readme.lnk";
    private const string PluginReadmeUrlFallbackFileName = "readme.url";
    private const string SmtcBridgeScriptFileName = "smtc_bridge.ps1";

    private const string GitHubTokenFileName = "github_token.txt";
    private const string SpotifyAuthFileName = "spotify_auth.txt";
    private const string SpotifyClientIdFileName = "spotify_client_id.txt";
    private const string TidalAuthFileName = "tidal_auth.txt";
    private const string TidalClientIdFileName = "tidal_client_id.txt";
    private const string YouTubeApiKeyFileName = "youtube_api_key.txt";
    private const string GitHubTokenEnvVar = "SBOT_MUSIC_GITHUB_TOKEN";
    private const string Sha256SumsFileName = "SHA256SUMS";
    private const string DpapiSecretPrefix = "dpapi:";

    private const int MaxSettingsBackups = 10;
    private const int UpdateCheckIntervalHours = 24;
    private const int ManualUpdateCooldownSeconds = 15;
    private const int UpdateCheckTimeoutMs = 8000;
    private const int UpdateDownloadTimeoutMs = 15000;
    private const int ProviderHttpTimeoutMs = 8000;
    private const int MaxChatMessageLength = 490;
    private const int MaxReleaseJsonBytes = 512 * 1024;
    private const int MaxChangelogJsonBytes = 512 * 1024;
    private const int MaxSha256SumsBytes = 64 * 1024;
    private const int MaxImportDownloadBytes = 2 * 1024 * 1024;
    private const int MaxImportDecompressedBytes = 4 * 1024 * 1024;
    private const int MaxProviderJsonBytes = 512 * 1024;

    // Global Variable Keys (all strictly prefixed with sbot_music_)
    private const string VarLanguage = GlobalPrefix + "language";
    private const string VarCheckForUpdates = GlobalPrefix + "check_for_updates";
    private const string VarUpdateNotifyChat = GlobalPrefix + "update_notify_chat";
    private const string VarUpdateChannel = GlobalPrefix + "update_channel";
    private const string VarScriptVersion = GlobalPrefix + "script_version";
    private const string VarLatestVersion = GlobalPrefix + "latest_version";
    private const string VarUpdateAvailable = GlobalPrefix + "update_available";
    private const string VarLastUpdateCheckIso = GlobalPrefix + "last_update_check_iso";
    private const string VarLastManualUpdateIso = GlobalPrefix + "last_manual_update_iso";
    private const string VarInstalledDevSha = GlobalPrefix + "installed_dev_sha";
    private const string VarLastDownloadedDevSha = GlobalPrefix + "last_downloaded_dev_sha";
    private const string VarLatestDevSha = GlobalPrefix + "latest_dev_sha";
    private const string VarQueueEnabled = GlobalPrefix + "queue_enabled";
    private const string VarQueueCount = GlobalPrefix + "queue_count";
    private const string VarCurrentTitle = GlobalPrefix + "current_title";
    private const string VarCurrentArtist = GlobalPrefix + "current_artist";
    private const string VarCurrentProvider = GlobalPrefix + "current_provider";
    private const string VarIsPlaying = GlobalPrefix + "is_playing";
    private const string VarStateJson = GlobalPrefix + "state_json";

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

    private static readonly Regex StrictTagNameRegex = new Regex(
        @"^[vV]?\d+\.\d+(?:\.\d+){0,2}(?:-[0-9A-Za-z.-]+)?$",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex StrictCleanVersionRegex = new Regex(
        @"^\d+\.\d+(?:\.\d+){0,2}$",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex StrictCommitShaRegex = new Regex(
        @"^[0-9a-fA-F]{7,64}$",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex StrictUpdateFolderNameRegex = new Regex(
        @"^(?:\d+\.\d+(?:\.\d+){0,2}|dev-[0-9a-fA-F]{7,12})$",
        RegexOptions.Compiled, RegexTimeout);

    // =========================================================================
    // 02. DATA MODELS
    // =========================================================================
    public enum UserRole
    {
        Everyone = 0,
        Follower = 1,
        Subscriber = 2,
        Vip = 3,
        Moderator = 4,
        Broadcaster = 5
    }

    public class PluginSettings
    {
        // Standard sbot_* fields
        public string Language { get; set; }
        public Dictionary<string, string> CustomMessages { get; set; }
        public string UpdateChannel { get; set; }
        public bool CheckForUpdates { get; set; }
        public bool UpdateNotifyChat { get; set; }
        public bool DebugMode { get; set; }

        // Queue & Song-Request Settings
        public bool QueueEnabled { get; set; }
        public string TargetPlayerMode { get; set; } // "auto", "spotify", "tidal", "apple_music", "amazon_music", "youtube_music", "smtc"
        public bool CrossResolveToSpotify { get; set; }
        public bool UseOdesliCrossResolve { get; set; }
        public bool RejectUnresolvedSpotifyFallback { get; set; }
        public string SpotifyMatchStrictness { get; set; } // "balanced" (0.55), "strict" (0.70)
        public bool AutoAdvanceQueue { get; set; }
        public bool OpenDeepLinkOnSmtcAdvance { get; set; }
        public string DeepLinkLaunchMode { get; set; } // "app", "web"
        public bool SmtcAutoPlayAfterDeepLink { get; set; }
        public int MaxQueueSize { get; set; }
        public int MaxRequestsPerUser { get; set; }
        public int MaxTrackDurationSec { get; set; }
        public bool PreventDuplicates { get; set; }
        public bool BlockExplicitTracks { get; set; }
        public int UserCooldownSec { get; set; }
        public int GlobalCooldownSec { get; set; }
        public string BlacklistWordsCsv { get; set; }
        public string BlacklistArtistsCsv { get; set; }
        public bool AutoRefundFailedRewards { get; set; }
        public bool VoteSkipEnabled { get; set; }
        public int VoteSkipThreshold { get; set; }

        // RBAC Permission Levels ("everyone", "follower", "subscriber", "vip", "moderator", "broadcaster")
        public string PermRequest { get; set; }
        public string PermSkip { get; set; }
        public string PermVoteSkip { get; set; }
        public string PermQueueToggle { get; set; }
        public string PermPlaybackControl { get; set; }
        public string PermQueueManage { get; set; }
        public string PermWrongSong { get; set; }

        // Provider & SMTC Settings (NO secrets here!)
        public bool SpotifyEnabled { get; set; }
        public string SpotifyClientId { get; set; }
        public string SpotifyPreferredDeviceId { get; set; }
        public string SpotifyPreferredDeviceName { get; set; }
        public bool TidalEnabled { get; set; }
        public string TidalClientId { get; set; }
        public bool YouTubeEnabled { get; set; }
        public bool AmazonMusicEnabled { get; set; }
        public bool AppleMusicEnabled { get; set; }
        public bool SmtcEnabled { get; set; }
        public string SmtcAppFilterCsv { get; set; }
        public int OAuthCallbackPort { get; set; }
        public bool BroadcastNowPlayingOverlay { get; set; }

        public PluginSettings()
        {
            Language = "";
            CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal);
            UpdateChannel = DefaultUpdateChannel;
            CheckForUpdates = true;
            UpdateNotifyChat = true;
            DebugMode = false;

            QueueEnabled = true;
            TargetPlayerMode = "auto";
            CrossResolveToSpotify = true;
            UseOdesliCrossResolve = true;
            RejectUnresolvedSpotifyFallback = false;
            SpotifyMatchStrictness = "balanced";
            AutoAdvanceQueue = true;
            OpenDeepLinkOnSmtcAdvance = false;
            DeepLinkLaunchMode = "app";
            SmtcAutoPlayAfterDeepLink = true;
            MaxQueueSize = 25;
            MaxRequestsPerUser = 2;
            MaxTrackDurationSec = 420;
            PreventDuplicates = true;
            BlockExplicitTracks = false;
            UserCooldownSec = 15;
            GlobalCooldownSec = 3;
            BlacklistWordsCsv = "";
            BlacklistArtistsCsv = "";
            AutoRefundFailedRewards = true;
            VoteSkipEnabled = true;
            VoteSkipThreshold = 3;

            PermRequest = "everyone";
            PermSkip = "moderator";
            PermVoteSkip = "everyone";
            PermQueueToggle = "moderator";
            PermPlaybackControl = "moderator";
            PermQueueManage = "moderator";
            PermWrongSong = "everyone";

            SpotifyEnabled = true;
            SpotifyClientId = "";
            SpotifyPreferredDeviceId = "";
            SpotifyPreferredDeviceName = "";
            TidalEnabled = true;
            TidalClientId = "";
            YouTubeEnabled = true;
            AmazonMusicEnabled = true;
            AppleMusicEnabled = true;
            SmtcEnabled = true;
            SmtcAppFilterCsv = "spotify,tidal,amazon,apple,music,chrome,msedge,firefox,brave,opera,vlc";
            OAuthCallbackPort = 27182;
            BroadcastNowPlayingOverlay = true;
        }

        public static PluginSettings CreateDefaults()
        {
            return new PluginSettings();
        }

        public PluginSettings Clone()
        {
            var copy = new PluginSettings
            {
                Language = Language,
                UpdateChannel = UpdateChannel,
                CheckForUpdates = CheckForUpdates,
                UpdateNotifyChat = UpdateNotifyChat,
                DebugMode = DebugMode,

                QueueEnabled = QueueEnabled,
                TargetPlayerMode = TargetPlayerMode,
                CrossResolveToSpotify = CrossResolveToSpotify,
                UseOdesliCrossResolve = UseOdesliCrossResolve,
                RejectUnresolvedSpotifyFallback = RejectUnresolvedSpotifyFallback,
                SpotifyMatchStrictness = SpotifyMatchStrictness,
                AutoAdvanceQueue = AutoAdvanceQueue,
                OpenDeepLinkOnSmtcAdvance = OpenDeepLinkOnSmtcAdvance,
                DeepLinkLaunchMode = DeepLinkLaunchMode,
                SmtcAutoPlayAfterDeepLink = SmtcAutoPlayAfterDeepLink,
                MaxQueueSize = MaxQueueSize,
                MaxRequestsPerUser = MaxRequestsPerUser,
                MaxTrackDurationSec = MaxTrackDurationSec,
                PreventDuplicates = PreventDuplicates,
                BlockExplicitTracks = BlockExplicitTracks,
                UserCooldownSec = UserCooldownSec,
                GlobalCooldownSec = GlobalCooldownSec,
                BlacklistWordsCsv = BlacklistWordsCsv ?? "",
                BlacklistArtistsCsv = BlacklistArtistsCsv ?? "",
                AutoRefundFailedRewards = AutoRefundFailedRewards,
                VoteSkipEnabled = VoteSkipEnabled,
                VoteSkipThreshold = VoteSkipThreshold,

                PermRequest = PermRequest,
                PermSkip = PermSkip,
                PermVoteSkip = PermVoteSkip,
                PermQueueToggle = PermQueueToggle,
                PermPlaybackControl = PermPlaybackControl,
                PermQueueManage = PermQueueManage,
                PermWrongSong = PermWrongSong,

                SpotifyEnabled = SpotifyEnabled,
                SpotifyClientId = SpotifyClientId ?? "",
                SpotifyPreferredDeviceId = SpotifyPreferredDeviceId ?? "",
                SpotifyPreferredDeviceName = SpotifyPreferredDeviceName ?? "",
                TidalEnabled = TidalEnabled,
                TidalClientId = TidalClientId ?? "",
                YouTubeEnabled = YouTubeEnabled,
                AmazonMusicEnabled = AmazonMusicEnabled,
                AppleMusicEnabled = AppleMusicEnabled,
                SmtcEnabled = SmtcEnabled,
                SmtcAppFilterCsv = SmtcAppFilterCsv ?? "",
                OAuthCallbackPort = OAuthCallbackPort,
                BroadcastNowPlayingOverlay = BroadcastNowPlayingOverlay,
                CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal)
            };

            if (CustomMessages != null)
            {
                foreach (var kv in CustomMessages)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                        copy.CustomMessages[kv.Key] = kv.Value ?? "";
                }
            }
            return copy;
        }
    }

    public class MusicTrack
    {
        public string TrackId { get; set; }
        public string Provider { get; set; } // "spotify", "tidal", "youtube", "amazon", "apple", "smtc"
        public string SourceProvider { get; set; } // original provider before cross-resolve (e.g. "youtube")
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Album { get; set; }
        public int DurationMs { get; set; }
        public string CoverUrl { get; set; }
        public string Uri { get; set; }
        public string ExternalUrl { get; set; }
        public bool IsExplicit { get; set; }

        public string GetDisplayLabel()
        {
            if (string.IsNullOrWhiteSpace(Artist))
                return Title ?? "(Unbekannt)";
            return (Artist ?? "").Trim() + " — " + (Title ?? "").Trim();
        }

        public string GetProviderTag()
        {
            string main = (Provider ?? "music").ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(SourceProvider) &&
                !string.Equals(SourceProvider, Provider, StringComparison.OrdinalIgnoreCase))
            {
                return main + " \u2190 " + SourceProvider.ToUpperInvariant();
            }
            return main;
        }
    }

    public class QueueEntry
    {
        public string EntryId { get; set; }
        public MusicTrack Track { get; set; }
        public string RequestedBy { get; set; }
        public string RequestedByUserId { get; set; }
        public string RequestedAtUtc { get; set; }
        public bool DispatchedToPlayer { get; set; }
    }

    public class NowPlayingState
    {
        public bool HasTrack { get; set; }
        public bool IsPlaying { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Album { get; set; }
        public string Provider { get; set; } // "spotify", "tidal", "youtube", "amazon", "smtc"
        public string SourceAppId { get; set; }
        public string TrackId { get; set; }
        public string CoverUrl { get; set; }
        public string CoverDataUri { get; set; }
        public int PositionMs { get; set; }
        public int DurationMs { get; set; }
        public string RequestedBy { get; set; }
        public string UpdatedAtUtc { get; set; }

        public string GetTrackFingerprint()
        {
            return ((Provider ?? "") + "|" + (TrackId ?? "") + "|" + (Title ?? "") + "|" + (Artist ?? "")).ToLowerInvariant();
        }
    }

    public class OAuthTokenData
    {
        public string ClientId { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public string Scope { get; set; }
        public string ExpiresAtUtc { get; set; }

        public bool HasValidAccessToken(DateTime utcNow)
        {
            if (string.IsNullOrWhiteSpace(AccessToken)) return false;
            if (DateTime.TryParse(ExpiresAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime exp))
                return exp > utcNow.AddSeconds(45);
            return false;
        }
    }

    public class ParsedMusicLink
    {
        public string Provider { get; set; } // "spotify", "tidal", "youtube", "amazon", "search", "invalid"
        public string TrackId { get; set; }
        public string OriginalUrl { get; set; }
        public string Query { get; set; }
        public string RejectReason { get; set; }
    }

    private class ChangelogEntry
    {
        public string Badge { get; set; }
        public string RefCode { get; set; }
        public string DateText { get; set; }
        public string Title { get; set; }
        public string Details { get; set; }
        public string Url { get; set; }
    }

    private class PluginVarDescriptor
    {
        public string Key { get; set; }
        public string Category { get; set; }
        public string Type { get; set; }
        public string DefaultValue { get; set; }
        public string Description { get; set; }
        public bool Persisted { get; set; }

        public PluginVarDescriptor(string key, string category, string type, string defaultValue, string description, bool persisted = true)
        {
            Key = key;
            Category = category;
            Type = type;
            DefaultValue = defaultValue;
            Description = description;
            Persisted = persisted;
        }
    }

    // =========================================================================
    // 03. STATIC RUNTIME STATE
    // =========================================================================
    private static readonly object StateLock = new object();
    private static readonly object UiLock = new object();
    private static readonly object SmtcLock = new object();

    private static Window ActiveSettingsWindow;
    private static PluginSettings CachedSettings;
    private static DateTime CachedSettingsWriteUtc = DateTime.MinValue;
    private static string CachedSettingsPath = "";

    // Once-flags & thread-safe runtime guards
    private static bool PluginDirsInitialized = false;
    private static readonly Dictionary<string, DateTime> UserLastAttemptUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    private static DateTime LastSmtcStartUtc = DateTime.MinValue;
    private static readonly object TokenRefreshLock = new object();
    private static string LastBroadcastSignature = "";
    private static DateTime LastBroadcastSentUtc = DateTime.MinValue;

    private static List<QueueEntry> QueueItems = new List<QueueEntry>();
    private static bool QueueLoaded = false;
    private static NowPlayingState CurrentNowPlaying = new NowPlayingState();
    private static NowPlayingState LatestSmtcState = new NowPlayingState();
    private static DateTime LastSmtcUpdateUtc = DateTime.MinValue;
    private static string LastBroadcastTrackFingerprint = "";
    private static string ActiveRequestedBy = "";
    private static string ActiveRequestedTrackFingerprint = "";
    private static DateTime LastGlobalRequestUtc = DateTime.MinValue;
    private static readonly Dictionary<string, DateTime> UserLastRequestUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> VoteSkipVoters = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static string VoteSkipTrackFingerprint = "";
    private static readonly Dictionary<string, List<ChangelogEntry>> ChangelogCache = new Dictionary<string, List<ChangelogEntry>>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> TrackCoverFallbackCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, DateTime> TrackCoverFailUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

    private static Process SmtcBridgeProcess;
    private static StreamWriter SmtcBridgeStdin;
    private static bool SmtcBridgeRunning = false;
    private static string SmtcBridgeLastError = "";

    private const int BackgroundSyncIntervalMs = 3000;
    private const int SpotifyPollMinIntervalSec = 10;
    private const int SpotifyRateLimitBackoffSec = 60;
    private static DateTime LastSpotifyPollUtc = DateTime.MinValue;
    private static DateTime SpotifyRateLimitedUntilUtc = DateTime.MinValue;
    [ThreadStatic]
    private static int LastHttpRetryAfterSeconds;
    private static NowPlayingState LastSpotifyPollState = null;
    private static System.Threading.Timer BackgroundSyncTimer;
    private static int BackgroundSyncInFlight = 0;
    private static volatile bool IsDisposing = false;

    public void Init()
    {
        try
        {
            IsDisposing = false;
            lock (StateLock)
            {
                if (BackgroundSyncTimer != null)
                {
                    try { BackgroundSyncTimer.Dispose(); } catch { }
                    BackgroundSyncTimer = null;
                }
                BackgroundSyncTimer = new System.Threading.Timer(OnBackgroundSyncTimerTick, null, 1000, BackgroundSyncIntervalMs);
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Init background sync timer error: {SanitizeLogText(ex.Message)}");
        }
    }

    public void Dispose()
    {
        IsDisposing = true;
        try
        {
            lock (StateLock)
            {
                if (BackgroundSyncTimer != null)
                {
                    try { BackgroundSyncTimer.Dispose(); } catch { }
                    BackgroundSyncTimer = null;
                }
            }
            StopSmtcBridge();
        }
        catch { }
    }

    private void OnBackgroundSyncTimerTick(object state)
    {
        if (IsDisposing) return;
        if (Interlocked.CompareExchange(ref BackgroundSyncInFlight, 1, 0) != 0)
            return;
        try
        {
            SyncNowPlayingTick();
        }
        catch (Exception ex)
        {
            LogDebug("BackgroundSyncTimer error: " + ex.Message);
        }
        finally
        {
            Interlocked.Exchange(ref BackgroundSyncInFlight, 0);
        }
    }

    public bool Execute()
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            LoadSettings();
            LoadQueue();
            SetVar(VarScriptVersion, ScriptVersion);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Execute error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    // =========================================================================
    // 04. CORE HELPERS, PATHS & SETTINGS PERSISTENCE
    // =========================================================================
    protected virtual DateTime GetUtcNow()
    {
        return DateTime.UtcNow;
    }

    protected virtual string GetStreamerBotBaseDirectory()
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!string.IsNullOrWhiteSpace(baseDir))
                return baseDir.TrimEnd('\\', '/');
        }
        catch { }
        return Directory.GetCurrentDirectory();
    }

    protected virtual string GetPluginDirectory()
    {
        return Path.Combine(GetStreamerBotBaseDirectory(), PluginsRootFolderName, GitHubRepoName);
    }

    protected virtual string GetDataDirectory()
    {
        return Path.Combine(GetPluginDirectory(), PluginDataFolderName);
    }

    protected virtual string GetUpdatesDirectory()
    {
        return Path.Combine(GetPluginDirectory(), PluginUpdatesFolderName);
    }

    protected virtual string GetSettingsBackupsDirectory()
    {
        return Path.Combine(GetDataDirectory(), PluginBackupsFolderName);
    }

    protected virtual string GetSettingsFilePath()
    {
        return Path.Combine(GetDataDirectory(), PluginSettingsFileName);
    }

    protected virtual string GetQueueFilePath()
    {
        return Path.Combine(GetDataDirectory(), PluginQueueFileName);
    }

    protected virtual bool HasSettingsFile()
    {
        try { return File.Exists(GetSettingsFilePath()); }
        catch { return false; }
    }

    private static int ClampInt(int value, int min, int max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    private static string StripControlChars(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (!char.IsControl(c))
                sb.Append(c);
        }
        return sb.ToString();
    }

    private static string SanitizeLogText(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        string cleaned = input.Replace("\r", " ").Replace("\n", " ");
        if (cleaned.Length > 320)
            cleaned = cleaned.Substring(0, 317) + "...";
        return cleaned;
    }

    private static string SanitizeUserName(string user)
    {
        string s = StripControlChars(user ?? "").Trim();
        if (string.IsNullOrEmpty(s)) return "User";
        if (s.Length > 48) s = s.Substring(0, 48);
        return s;
    }

    private static string FormatChatSafePath(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath)) return "";
        string norm = fullPath.Replace('/', '\\');
        string marker = "\\" + PluginsRootFolderName + "\\" + GitHubRepoName + "\\";
        int idx = norm.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
            return "." + norm.Substring(idx);
        return Path.GetFileName(norm);
    }

    private static bool ParseBoolLoose(string raw, bool fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        string s = raw.Trim().ToLowerInvariant();
        if (s == "true" || s == "1" || s == "yes" || s == "on" || s == "an") return true;
        if (s == "false" || s == "0" || s == "no" || s == "off" || s == "aus") return false;
        return fallback;
    }

    private static bool TryParseIsoUtc(string iso, out DateTime dtUtc)
    {
        dtUtc = DateTime.MinValue;
        if (string.IsNullOrWhiteSpace(iso)) return false;
        return DateTime.TryParse(iso.Trim(), CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dtUtc);
    }

    protected string GetArgString(string key)
    {
        try
        {
            if (CPH.TryGetArg(key, out object obj) && obj != null)
                return Convert.ToString(obj, CultureInfo.InvariantCulture) ?? "";
        }
        catch { }
        return "";
    }

    protected bool IsArgTrue(string key)
    {
        return ParseBoolLoose(GetArgString(key), false);
    }

    protected string GetGlobalStringRaw(string key)
    {
        try
        {
            object val = CPH.GetGlobalVar<object>(key, true);
            if (val != null)
                return (Convert.ToString(val, CultureInfo.InvariantCulture) ?? "").Trim();
        }
        catch { }
        return "";
    }

    protected string GetGlobalStringPreserveSpaces(string key)
    {
        try
        {
            object val = CPH.GetGlobalVar<object>(key, true);
            if (val != null)
                return Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        }
        catch { }
        return "";
    }

    protected void SetVar(string key, string value, bool persisted = true)
    {
        try { CPH.SetGlobalVar(key, value ?? "", persisted); } catch { }
    }

    protected void SetVarInt(string key, int value, bool persisted = true)
    {
        try { CPH.SetGlobalVar(key, value, persisted); } catch { }
    }

    protected void SetVarBool(string key, bool value, bool persisted = true)
    {
        try { CPH.SetGlobalVar(key, value, persisted); } catch { }
    }

    protected void SafeSendMessage(string message)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            string clean = StripControlChars(message).Trim();
            if (clean.Length > MaxChatMessageLength)
                clean = clean.Substring(0, MaxChatMessageLength - 3) + "...";
            if (!string.IsNullOrEmpty(clean))
                CPH.SendMessage(clean, true);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} SafeSendMessage error: {SanitizeLogText(ex.Message)}");
        }
    }

    protected bool IsDebugModeEnabled()
    {
        try
        {
            PluginSettings s = LoadSettings();
            return s != null && s.DebugMode;
        }
        catch { return false; }
    }

    protected void LogDebug(string message)
    {
        if (string.IsNullOrEmpty(message) || !IsDebugModeEnabled()) return;
        try { CPH.LogInfo($"{LogTag} [DEBUG] {SanitizeLogText(message)}"); } catch { }
    }

    protected virtual void EnsurePluginDirectoryAndReadmeLink()
    {
        if (PluginDirsInitialized) return;
        try
        {
            string pluginDir = GetPluginDirectory();
            Directory.CreateDirectory(pluginDir);
            Directory.CreateDirectory(GetDataDirectory());
            Directory.CreateDirectory(GetUpdatesDirectory());

            PluginDirsInitialized = true;

            string lnkPath = Path.Combine(pluginDir, PluginReadmeLinkFileName);
            string urlPath = Path.Combine(pluginDir, PluginReadmeUrlFallbackFileName);
            if (File.Exists(lnkPath) || File.Exists(urlPath))
                return;

            bool createdLnk = false;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    object shell = Activator.CreateInstance(shellType);
                    object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                    if (shortcut != null)
                    {
                        Type scType = shortcut.GetType();
                        scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { GitHubRepoUrl });
                        scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { ProjectName + " GitHub Repository" });
                        scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                        createdLnk = File.Exists(lnkPath);
                    }
                }
            }
            catch { createdLnk = false; }

            if (!createdLnk)
            {
                File.WriteAllText(urlPath, "[InternetShortcut]\r\nURL=" + GitHubRepoUrl + "\r\n", new UTF8Encoding(false));
            }
        }
        catch { }
    }

    private string NormalizeRoleKey(string raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        string s = raw.Trim().ToLowerInvariant();
        switch (s)
        {
            case "everyone": case "all": case "viewer": return "everyone";
            case "follower": case "follow": return "follower";
            case "subscriber": case "sub": return "subscriber";
            case "vip": return "vip";
            case "moderator": case "mod": return "moderator";
            case "broadcaster": case "streamer": case "owner": return "broadcaster";
            default: return fallback;
        }
    }

    public static string NormalizeTargetPlayerMode(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "auto";
        string s = raw.Trim().ToLowerInvariant();
        if (s == "spotify" || s == "tidal" || s == "apple_music" ||
            s == "amazon_music" || s == "youtube_music" || s == "smtc" || s == "auto")
            return s;
        return "auto";
    }

    public static string NormalizeDeepLinkLaunchMode(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "app";
        string s = raw.Trim().ToLowerInvariant();
        return s == "web" ? "web" : "app";
    }

    public static string NormalizeSpotifyMatchStrictness(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "balanced";
        string s = raw.Trim().ToLowerInvariant();
        return s == "strict" ? "strict" : "balanced";
    }

    private PluginSettings NormalizeSettings(PluginSettings raw)
    {
        PluginSettings s = raw != null ? raw.Clone() : new PluginSettings();
        s.Language = NormalizeLanguage(s.Language);
        s.UpdateChannel = NormalizeUpdateChannel(s.UpdateChannel);
        if (s.CustomMessages == null)
            s.CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal);

        s.TargetPlayerMode = NormalizeTargetPlayerMode(s.TargetPlayerMode);
        s.DeepLinkLaunchMode = NormalizeDeepLinkLaunchMode(s.DeepLinkLaunchMode);
        s.SpotifyMatchStrictness = NormalizeSpotifyMatchStrictness(s.SpotifyMatchStrictness);
        s.MaxQueueSize = ClampInt(s.MaxQueueSize, 1, 200);
        s.MaxRequestsPerUser = ClampInt(s.MaxRequestsPerUser, 1, 50);
        s.MaxTrackDurationSec = ClampInt(s.MaxTrackDurationSec, 30, 3600);
        s.UserCooldownSec = ClampInt(s.UserCooldownSec, 0, 3600);
        s.GlobalCooldownSec = ClampInt(s.GlobalCooldownSec, 0, 600);
        s.VoteSkipThreshold = ClampInt(s.VoteSkipThreshold, 1, 50);
        s.OAuthCallbackPort = ClampInt(s.OAuthCallbackPort, 1024, 65535);

        s.PermRequest = NormalizeRoleKey(s.PermRequest, "everyone");
        s.PermSkip = NormalizeRoleKey(s.PermSkip, "moderator");
        s.PermVoteSkip = NormalizeRoleKey(s.PermVoteSkip, "everyone");
        s.PermQueueToggle = NormalizeRoleKey(s.PermQueueToggle, "moderator");
        s.PermPlaybackControl = NormalizeRoleKey(s.PermPlaybackControl, "moderator");
        s.PermQueueManage = NormalizeRoleKey(s.PermQueueManage, "moderator");
        s.PermWrongSong = NormalizeRoleKey(s.PermWrongSong, "everyone");

        s.SpotifyClientId = StripControlChars(s.SpotifyClientId ?? "").Trim();
        s.SpotifyPreferredDeviceId = StripControlChars(s.SpotifyPreferredDeviceId ?? "").Trim();
        s.SpotifyPreferredDeviceName = StripControlChars(s.SpotifyPreferredDeviceName ?? "").Trim();
        s.TidalClientId = StripControlChars(s.TidalClientId ?? "").Trim();
        s.BlacklistWordsCsv = StripControlChars(s.BlacklistWordsCsv ?? "").Trim();
        s.BlacklistArtistsCsv = StripControlChars(s.BlacklistArtistsCsv ?? "").Trim();
        s.SmtcAppFilterCsv = StripControlChars(s.SmtcAppFilterCsv ?? "").Trim();
        return s;
    }

    protected PluginSettings LoadSettings(bool forceReload = false)
    {
        string path = GetSettingsFilePath();
        lock (StateLock)
        {
            try
            {
                if (File.Exists(path))
                {
                    DateTime writeUtc = File.GetLastWriteTimeUtc(path);
                    if (!forceReload &&
                        CachedSettings != null &&
                        string.Equals(CachedSettingsPath, path, StringComparison.OrdinalIgnoreCase) &&
                        writeUtc == CachedSettingsWriteUtc)
                    {
                        return CachedSettings;
                    }

                    string json = File.ReadAllText(path, Encoding.UTF8);
                    PluginSettings loaded = JsonConvert.DeserializeObject<PluginSettings>(json);
                    PluginSettings normalized = NormalizeSettings(loaded);
                    bool migratedClientIds = false;
                    if (!string.IsNullOrWhiteSpace(normalized.SpotifyClientId))
                    {
                        if (SaveSpotifyClientId(normalized.SpotifyClientId))
                        {
                            normalized.SpotifyClientId = "";
                            migratedClientIds = true;
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(normalized.TidalClientId))
                    {
                        if (SaveTidalClientId(normalized.TidalClientId))
                        {
                            normalized.TidalClientId = "";
                            migratedClientIds = true;
                        }
                    }
                    if (migratedClientIds)
                    {
                        try
                        {
                            SaveSettingsInternal(normalized, createBackup: false);
                            writeUtc = File.GetLastWriteTimeUtc(path);
                            CPH.LogInfo($"{LogTag} Migrated Client-IDs from settings.json to DPAPI-encrypted files.");
                        }
                        catch { }
                    }
                    CachedSettings = normalized;
                    CachedSettingsWriteUtc = writeUtc;
                    CachedSettingsPath = path;
                    return CachedSettings;
                }
            }
            catch (Exception ex)
            {
                CPH.LogWarn($"{LogTag} Failed to read settings.json: {SanitizeLogText(ex.Message)}");
            }

            if (CachedSettings != null &&
                !forceReload &&
                string.Equals(CachedSettingsPath, path, StringComparison.OrdinalIgnoreCase))
            {
                return CachedSettings;
            }

            PluginSettings defaults = new PluginSettings();
            if (HasLegacySettings())
            {
                ApplyLegacySettingsTo(defaults);
                try
                {
                    SaveSettingsInternal(defaults, createBackup: false);
                    CPH.LogInfo($"{LogTag} Migrated legacy GlobalVars to settings.json.");
                }
                catch { }
            }
            CachedSettings = NormalizeSettings(defaults);
            CachedSettingsPath = path;
            if (!File.Exists(path))
                CachedSettingsWriteUtc = DateTime.MinValue;
            return CachedSettings;
        }
    }

    protected bool HasLegacySettings()
    {
        if (!string.IsNullOrEmpty(GetGlobalStringRaw(VarLanguage))) return true;
        if (!string.IsNullOrEmpty(GetGlobalStringRaw(VarCheckForUpdates))) return true;
        if (!string.IsNullOrEmpty(GetGlobalStringRaw(VarUpdateNotifyChat))) return true;
        if (!string.IsNullOrEmpty(GetGlobalStringRaw(VarUpdateChannel))) return true;
        if (!string.IsNullOrEmpty(GetGlobalStringRaw(VarQueueEnabled))) return true;

        for (int i = 0; i < CustomMessageKeys.Length; i++)
        {
            string key = CustomMessageKeys[i];
            string val = GetGlobalStringPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(val) &&
                !string.Equals(val, GetBuiltInMessage(key, "de"), StringComparison.Ordinal) &&
                !string.Equals(val, GetBuiltInMessage(key, "en"), StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void ApplyLegacySettingsTo(PluginSettings target)
    {
        if (target == null) return;

        string legacyLang = GetGlobalStringRaw(VarLanguage);
        if (!string.IsNullOrEmpty(legacyLang)) target.Language = NormalizeLanguage(legacyLang);

        string legacyCheck = GetGlobalStringRaw(VarCheckForUpdates);
        if (!string.IsNullOrEmpty(legacyCheck)) target.CheckForUpdates = ParseBoolLoose(legacyCheck, true);

        string legacyNotify = GetGlobalStringRaw(VarUpdateNotifyChat);
        if (!string.IsNullOrEmpty(legacyNotify)) target.UpdateNotifyChat = ParseBoolLoose(legacyNotify, true);

        string legacyChan = GetGlobalStringRaw(VarUpdateChannel);
        if (!string.IsNullOrEmpty(legacyChan)) target.UpdateChannel = NormalizeUpdateChannel(legacyChan);

        string legacyQueue = GetGlobalStringRaw(VarQueueEnabled);
        if (!string.IsNullOrEmpty(legacyQueue)) target.QueueEnabled = ParseBoolLoose(legacyQueue, true);

        if (target.CustomMessages == null)
            target.CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal);

        for (int i = 0; i < CustomMessageKeys.Length; i++)
        {
            string key = CustomMessageKeys[i];
            string val = GetGlobalStringPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(val) &&
                !string.Equals(val, GetBuiltInMessage(key, "de"), StringComparison.Ordinal) &&
                !string.Equals(val, GetBuiltInMessage(key, "en"), StringComparison.Ordinal))
            {
                target.CustomMessages[key] = val;
            }
        }
    }

    protected bool SaveSettings(PluginSettings settings)
    {
        lock (StateLock)
        {
            return SaveSettingsInternal(settings, createBackup: true);
        }
    }

    private void ApplySettingsToRuntimeGlobals(PluginSettings normalized)
    {
        if (normalized == null) return;
        SetVar(VarLanguage, normalized.Language);
        SetVar(VarCheckForUpdates, normalized.CheckForUpdates ? "true" : "false");
        SetVar(VarUpdateNotifyChat, normalized.UpdateNotifyChat ? "true" : "false");
        SetVar(VarUpdateChannel, normalized.UpdateChannel);
        SetVarBool(VarQueueEnabled, normalized.QueueEnabled);
        SetVar(VarScriptVersion, ScriptVersion);
    }

    private bool SaveSettingsInternal(PluginSettings settings, bool createBackup)
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            PluginSettings normalized = NormalizeSettings(settings);
            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);

            string settingsPath = GetSettingsFilePath();
            if (createBackup && File.Exists(settingsPath))
            {
                try
                {
                    string backupsDir = GetSettingsBackupsDirectory();
                    Directory.CreateDirectory(backupsDir);
                    string stamp = GetUtcNow().ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
                    string backupPath = Path.Combine(backupsDir, "settings_" + stamp + ".json");
                    int suffix = 1;
                    while (File.Exists(backupPath))
                    {
                        backupPath = Path.Combine(backupsDir, "settings_" + stamp + "_" + suffix.ToString("D3", CultureInfo.InvariantCulture) + ".json");
                        suffix++;
                    }
                    File.Copy(settingsPath, backupPath, true);

                    string[] existingBackups = Directory.GetFiles(backupsDir, "settings_*.json");
                    if (existingBackups.Length > MaxSettingsBackups)
                    {
                        Array.Sort(existingBackups, StringComparer.OrdinalIgnoreCase);
                        int toDelete = existingBackups.Length - MaxSettingsBackups;
                        for (int i = 0; i < toDelete; i++)
                        {
                            try { File.Delete(existingBackups[i]); } catch { }
                        }
                    }
                }
                catch { }
            }

            PluginSettings toPersist = normalized.Clone();
            toPersist.SpotifyClientId = "";
            toPersist.TidalClientId = "";
            string json = JsonConvert.SerializeObject(toPersist, Formatting.Indented);
            string tmpPath = settingsPath + ".tmp";
            File.WriteAllText(tmpPath, json, new UTF8Encoding(false));
            if (File.Exists(settingsPath))
                File.Replace(tmpPath, settingsPath, null);
            else
                File.Move(tmpPath, settingsPath);

            CachedSettings = normalized;
            CachedSettingsWriteUtc = File.GetLastWriteTimeUtc(settingsPath);
            CachedSettingsPath = settingsPath;

            ApplySettingsToRuntimeGlobals(normalized);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Failed to save settings.json: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    // =========================================================================
    // 05. STRICT FAIL-CLOSED DPAPI SECRET STORAGE
    // =========================================================================
    private const string SystemSecurityStrongName = "System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a";

    private static bool ResolveProtectedDataTypes(out Type pdType, out Type scopeType)
    {
        pdType = Type.GetType("System.Security.Cryptography.ProtectedData, " + SystemSecurityStrongName, false);
        scopeType = Type.GetType("System.Security.Cryptography.DataProtectionScope, " + SystemSecurityStrongName, false);
        if (pdType == null || scopeType == null)
        {
            try
            {
                Assembly secAsm = Assembly.Load(SystemSecurityStrongName);
                if (secAsm != null)
                {
                    if (pdType == null) pdType = secAsm.GetType("System.Security.Cryptography.ProtectedData", false);
                    if (scopeType == null) scopeType = secAsm.GetType("System.Security.Cryptography.DataProtectionScope", false);
                }
            }
            catch { }
        }
        return pdType != null && scopeType != null;
    }

    private static bool TryProtectSecretDpapi(string plainText, out string protectedText)
    {
        protectedText = null;
        try
        {
            if (!ResolveProtectedDataTypes(out Type pdType, out Type scopeType))
                return false;

            object currentUserScope = Enum.Parse(scopeType, "CurrentUser");
            MethodInfo method = pdType.GetMethod("Protect", new Type[] { typeof(byte[]), typeof(byte[]), scopeType });
            if (method == null)
                return false;

            byte[] plainBytes = new UTF8Encoding(false).GetBytes(plainText);
            byte[] cipherBytes = (byte[])method.Invoke(null, new object[] { plainBytes, null, currentUserScope });
            if (cipherBytes == null || cipherBytes.Length == 0)
                return false;

            protectedText = DpapiSecretPrefix + Convert.ToBase64String(cipherBytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryUnprotectSecretDpapi(string storedText, out string plainText)
    {
        plainText = null;
        try
        {
            if (string.IsNullOrEmpty(storedText) || !storedText.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
                return false;

            if (!ResolveProtectedDataTypes(out Type pdType, out Type scopeType))
                return false;

            object currentUserScope = Enum.Parse(scopeType, "CurrentUser");
            MethodInfo method = pdType.GetMethod("Unprotect", new Type[] { typeof(byte[]), typeof(byte[]), scopeType });
            if (method == null)
                return false;

            byte[] cipherBytes = Convert.FromBase64String(storedText.Substring(DpapiSecretPrefix.Length).Trim());
            byte[] plainBytes = (byte[])method.Invoke(null, new object[] { cipherBytes, null, currentUserScope });
            if (plainBytes == null)
                return false;

            plainText = new UTF8Encoding(false).GetString(plainBytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected string ReadSecretFile(string fileName)
    {
        try
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrEmpty(safeName)) return "";
            string path = Path.Combine(GetDataDirectory(), safeName);
            if (!File.Exists(path)) return "";
            string raw = StripControlChars(File.ReadAllText(path, Encoding.UTF8)).Trim();
            if (raw.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
            {
                return TryUnprotectSecretDpapi(raw, out string decrypted)
                    ? StripControlChars(decrypted).Trim()
                    : "";
            }
            if (!string.IsNullOrEmpty(raw))
            {
                // Best-effort in-place migration of legacy plaintext secret file to DPAPI
                try { SaveSecretFile(safeName, raw); } catch { }
            }
            return raw;
        }
        catch
        {
            return "";
        }
    }

    protected bool SaveSecretFile(string fileName, string secretValue)
    {
        try
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrEmpty(safeName)) return false;
            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);
            string path = Path.Combine(dataDir, safeName);
            string cleaned = StripControlChars(secretValue ?? "").Trim();
            if (string.IsNullOrEmpty(cleaned))
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            // FAIL-CLOSED: Never write plaintext secret if DPAPI protection fails!
            if (!TryProtectSecretDpapi(cleaned, out string dpapiText))
            {
                CPH.LogError($"{LogTag} DPAPI encryption unavailable — refused to save secret '{safeName}' in plaintext.");
                return false;
            }
            string tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, dpapiText, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(tmpPath, path, null);
            else
                File.Move(tmpPath, path);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Failed to save secret file: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    public string GetSpotifyClientId()
    {
        return StripControlChars(ReadSecretFile(SpotifyClientIdFileName) ?? "").Trim();
    }

    public bool SaveSpotifyClientId(string clientId)
    {
        return SaveSecretFile(SpotifyClientIdFileName, StripControlChars(clientId ?? "").Trim());
    }

    public string GetTidalClientId()
    {
        return StripControlChars(ReadSecretFile(TidalClientIdFileName) ?? "").Trim();
    }

    public bool SaveTidalClientId(string clientId)
    {
        return SaveSecretFile(TidalClientIdFileName, StripControlChars(clientId ?? "").Trim());
    }

    // =========================================================================
    // 06. RBAC PERMISSION ENGINE (HARDENED DEFENSE-IN-DEPTH)
    // =========================================================================
    private bool IsTwitchCommandSource()
    {
        string source = GetArgString("commandSource").ToLowerInvariant();
        if (source == "twitch" || source == "twitchwhisper" || source == "whisper")
            return true;
        // Also recognize Twitch Channel Point Redemptions
        if (!string.IsNullOrEmpty(GetArgString("rewardId")) && !string.IsNullOrEmpty(GetArgString("redemptionId")))
            return true;
        return false;
    }

    private bool HasVerifiedChatCommandContext()
    {
        string userId = GetArgString("userId");
        if (string.IsNullOrEmpty(userId)) return false;
        if (!string.IsNullOrEmpty(GetArgString("commandSource"))) return true;
        if (!string.IsNullOrEmpty(GetArgString("rewardId")) && !string.IsNullOrEmpty(GetArgString("redemptionId"))) return true;
        return false;
    }

    private bool IsDirectManualEditorTest()
    {
        string userId = GetArgString("userId");
        string userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName))
            userName = GetArgString("userName");
        if (!string.IsNullOrEmpty(userId) || !string.IsNullOrEmpty(userName))
            return false;

        if (!string.IsNullOrEmpty(GetArgString("commandSource"))) return false;
        if (!string.IsNullOrEmpty(GetArgString("eventSource"))) return false;

        string triggerName = GetArgString("triggerName");
        string triggerCategory = GetArgString("triggerCategory");
        if (!string.IsNullOrEmpty(triggerName))
            return string.Equals(triggerName, "Test", StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(triggerCategory))
            return string.Equals(triggerCategory, "Core", StringComparison.OrdinalIgnoreCase);

        return string.IsNullOrEmpty(GetArgString("rawInput")) && string.IsNullOrEmpty(GetArgString("command"));
    }

    protected virtual bool IsConnectedTwitchBroadcaster(string userId, string userLogin, string userDisplay)
    {
        try
        {
            if (!IsTwitchCommandSource()) return false;
            var bc = CPH.TwitchGetBroadcaster();
            if (bc == null) return false;
            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(bc.UserId))
                return string.Equals(userId, bc.UserId, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(userLogin) && !string.IsNullOrEmpty(bc.UserLogin))
                return string.Equals(userLogin, bc.UserLogin, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(userDisplay) && !string.IsNullOrEmpty(bc.UserName))
                return string.Equals(userDisplay, bc.UserName, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} TwitchGetBroadcaster fallback failed: {SanitizeLogText(ex.Message)}");
        }
        return false;
    }

    private bool IsCurrentUserBroadcaster()
    {
        if (IsArgTrue("isFromSharedChatGuest")) return false;

        string userId = GetArgString("userId");
        string userLogin = GetArgString("userName");
        string userDisplay = GetArgString("user");
        string effectiveLogin = !string.IsNullOrEmpty(userLogin) ? userLogin : userDisplay;

        string bcId = GetArgString("broadcastUserId");
        string bcLogin = GetArgString("broadcastUserName");
        string bcDisplay = GetArgString("broadcastUser");

        if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(bcId))
            return string.Equals(userId, bcId, StringComparison.OrdinalIgnoreCase);

        if (IsTwitchCommandSource() && IsConnectedTwitchBroadcaster(userId, effectiveLogin, userDisplay))
            return true;

        if (IsTwitchCommandSource())
        {
            if (!string.IsNullOrEmpty(effectiveLogin) && !string.IsNullOrEmpty(bcLogin))
                return string.Equals(effectiveLogin, bcLogin, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(userDisplay) && !string.IsNullOrEmpty(bcDisplay))
                return string.Equals(userDisplay, bcDisplay, StringComparison.OrdinalIgnoreCase);
        }

        if (HasVerifiedChatCommandContext())
        {
            string role = GetArgString("role");
            if (role == "4" || string.Equals(role, "broadcaster", StringComparison.OrdinalIgnoreCase))
                return true;
            if (IsArgTrue("isBroadcaster") || IsArgTrue("isOwner") || IsArgTrue("isChannelOwner") || IsArgTrue("isTwitchBroadcaster"))
                return true;
        }
        return false;
    }

    private bool IsCurrentUserMod()
    {
        if (IsArgTrue("isFromSharedChatGuest") || !HasVerifiedChatCommandContext())
            return false;
        if (IsArgTrue("isMod") || IsArgTrue("isModerator"))
            return true;
        string role = GetArgString("role");
        return role == "3" ||
               string.Equals(role, "moderator", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(role, "mod", StringComparison.OrdinalIgnoreCase);
    }

    private bool HasBroadcasterPermission(out string userName)
    {
        userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName))
            userName = GetArgString("userName");
        return IsCurrentUserBroadcaster() || IsDirectManualEditorTest();
    }

    public static UserRole ParseUserRole(string roleKey)
    {
        if (string.IsNullOrWhiteSpace(roleKey)) return UserRole.Everyone;
        switch (roleKey.Trim().ToLowerInvariant())
        {
            case "follower": case "follow": return UserRole.Follower;
            case "subscriber": case "sub": return UserRole.Subscriber;
            case "vip": return UserRole.Vip;
            case "moderator": case "mod": return UserRole.Moderator;
            case "broadcaster": case "streamer": case "owner": return UserRole.Broadcaster;
            default: return UserRole.Everyone;
        }
    }

    public UserRole GetCurrentUserRole()
    {
        if (IsDirectManualEditorTest() || IsCurrentUserBroadcaster())
            return UserRole.Broadcaster;
        if (IsArgTrue("isFromSharedChatGuest"))
            return UserRole.Everyone;
        if (IsCurrentUserMod())
            return UserRole.Moderator;
        if (IsArgTrue("isVip"))
            return UserRole.Vip;
        if (IsArgTrue("isSubscribed") || IsArgTrue("isSubscriber"))
            return UserRole.Subscriber;
        if (IsArgTrue("isFollowing") || IsArgTrue("isFollower"))
            return UserRole.Follower;
        return UserRole.Everyone;
    }

    public bool HasRequiredPermission(string requiredRoleKey, out string userName, out UserRole actualRole, out UserRole requiredRole)
    {
        userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName))
            userName = GetArgString("userName");
        if (string.IsNullOrEmpty(userName))
            userName = "Streamer";

        actualRole = GetCurrentUserRole();
        requiredRole = ParseUserRole(requiredRoleKey);
        return (int)actualRole >= (int)requiredRole;
    }

    private bool TryCancelTwitchRedemption()
    {
        string rewardId = GetArgString("rewardId");
        string redemptionId = GetArgString("redemptionId");
        if (string.IsNullOrWhiteSpace(rewardId) || string.IsNullOrWhiteSpace(redemptionId))
            return false;
        try
        {
            return CPH.TwitchRedemptionCancel(rewardId, redemptionId);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} TwitchRedemptionCancel failed: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    // =========================================================================
    // 07. URL PARSER (SPOTIFY, TIDAL, YOUTUBE / YTM, AMAZON MUSIC) — HARDENED
    // =========================================================================
    private static readonly HashSet<string> AllowedAmazonMusicHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "music.amazon.com", "music.amazon.de", "music.amazon.co.uk", "music.amazon.fr",
        "music.amazon.es", "music.amazon.it", "music.amazon.co.jp", "music.amazon.ca",
        "music.amazon.com.au", "music.amazon.com.br", "music.amazon.in", "music.amazon.com.mx",
        "music.amazon.nl", "music.amazon.pl", "music.amazon.se", "music.amazon.sg"
    };

    private static readonly Regex SpotifyUriRegex = new Regex(
        @"^spotify:track:([A-Za-z0-9]{22})$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex SpotifyPathRegex = new Regex(
        @"^/(?:intl-[a-z]{2}/)?track/([A-Za-z0-9]{22})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex TidalUriRegex = new Regex(
        @"^tidal://track/(\d{1,16})$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex TidalPathRegex = new Regex(
        @"^/(?:browse/)?track/(\d{1,16})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex YouTubeShortPathRegex = new Regex(
        @"^/(?:shorts|embed)/([A-Za-z0-9_-]{11})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex YouTubeBePathRegex = new Regex(
        @"^/([A-Za-z0-9_-]{11})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex YouTubeQueryVRegex = new Regex(
        @"(?:^\?|&)v=([A-Za-z0-9_-]{11})(?:&|$)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex AmazonPathRegex = new Regex(
        @"^/(tracks|albums|playlists)/([A-Za-z0-9]{1,32})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex AmazonTrackAsinRegex = new Regex(
        @"(?:^\?|&)trackAsin=([A-Za-z0-9]{1,32})(?:&|$)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex AppleMusicSongPathRegex = new Regex(
        @"^/([a-z]{2})/song/(?:[^/]+/)?(\d{4,18})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex AppleMusicAlbumPathRegex = new Regex(
        @"^/([a-z]{2})/album/(?:[^/]+/)?(\d{4,18})/?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex AppleMusicQueryIRegex = new Regex(
        @"(?:^\?|&)i=(\d{4,18})(?:&|$)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex SchemePrefixRegex = new Regex(
        @"^[a-z][a-z0-9+.-]*:",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static bool ContainsUnsafeUriChars(string value)
    {
        if (string.IsNullOrEmpty(value)) return true;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsWhiteSpace(c) || char.IsControl(c) || c == '"' || c == '\'' || c == '\\' || c == '<' || c == '>')
                return true;
        }
        return false;
    }

    private static string StripInvisibleChatChars(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
            {
                int cp = char.ConvertToUtf32(c, value[i + 1]);
                if (cp >= 0xE0000 && cp <= 0xE007F)
                {
                    i++;
                    continue;
                }
                sb.Append(c);
                sb.Append(value[++i]);
                continue;
            }
            if (char.IsControl(c) || c == '\u200B' || c == '\u200C' || c == '\u200D' || c == '\uFEFF' || c == '\u034F')
                continue;
            sb.Append(c);
        }
        return sb.ToString();
    }

    public static ParsedMusicLink ParseMusicInput(string rawInput)
    {
        string input = StripInvisibleChatChars(rawInput ?? "").Trim();
        var result = new ParsedMusicLink
        {
            Provider = "search",
            TrackId = "",
            OriginalUrl = "",
            Query = input
        };
        if (string.IsNullOrEmpty(input))
            return result;

        // Extract leading token when input starts with a URL/scheme (handles trailing chat text or 7TV/BTTV suffixes)
        int firstWs = -1;
        for (int i = 0; i < input.Length; i++)
        {
            if (char.IsWhiteSpace(input[i])) { firstWs = i; break; }
        }
        string leadingToken = firstWs > 0 ? input.Substring(0, firstWs) : input;

        // 1. Native deep-link schemes (strictly anchored)
        Match mSpUri = SpotifyUriRegex.Match(leadingToken);
        if (mSpUri.Success)
        {
            result.Provider = "spotify";
            result.TrackId = mSpUri.Groups[1].Value;
            result.OriginalUrl = "https://open.spotify.com/track/" + result.TrackId;
            return result;
        }

        Match mTiUri = TidalUriRegex.Match(leadingToken);
        if (mTiUri.Success)
        {
            result.Provider = "tidal";
            result.TrackId = mTiUri.Groups[1].Value;
            result.OriginalUrl = "https://listen.tidal.com/track/" + result.TrackId;
            return result;
        }

        // 2. Any input that looks like a URL/scheme must pass strict HTTPS + host allowlist validation
        bool looksLikeUrl = leadingToken.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                            SchemePrefixRegex.IsMatch(leadingToken) ||
                            input.IndexOf("://", StringComparison.Ordinal) >= 0;
        if (looksLikeUrl)
        {
            if (leadingToken.Length > 512)
            {
                result.Provider = "invalid";
                result.Query = "";
                result.RejectReason = "url_too_long(" + leadingToken.Length + ")";
                return result;
            }
            if (ContainsUnsafeUriChars(leadingToken))
            {
                result.Provider = "invalid";
                result.Query = "";
                result.RejectReason = "unsafe_chars_in_token";
                return result;
            }
            if (!Uri.TryCreate(leadingToken, UriKind.Absolute, out Uri uri))
            {
                result.Provider = "invalid";
                result.Query = "";
                result.RejectReason = "uri_parse_failed(token=" + leadingToken + ")";
                return result;
            }
            if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
            {
                result.Provider = "invalid";
                result.Query = "";
                result.RejectReason = "disallowed_scheme(" + uri.Scheme + ")";
                return result;
            }
            if (!uri.IsDefaultPort)
            {
                result.Provider = "invalid";
                result.Query = "";
                result.RejectReason = "non_default_port(" + uri.Port + ")";
                return result;
            }
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                result.Provider = "invalid";
                result.Query = "";
                result.RejectReason = "userinfo_not_allowed";
                return result;
            }

            string host = (uri.Host ?? "").ToLowerInvariant();
            string path = uri.AbsolutePath ?? "";
            string query = uri.Query ?? "";

            if (host == "open.spotify.com")
            {
                Match m = SpotifyPathRegex.Match(path);
                if (m.Success)
                {
                    result.Provider = "spotify";
                    result.TrackId = m.Groups[1].Value;
                    result.OriginalUrl = "https://open.spotify.com/track/" + result.TrackId;
                    return result;
                }
            }
            else if (host == "listen.tidal.com" || host == "tidal.com")
            {
                Match m = TidalPathRegex.Match(path);
                if (m.Success)
                {
                    result.Provider = "tidal";
                    result.TrackId = m.Groups[1].Value;
                    result.OriginalUrl = "https://listen.tidal.com/track/" + result.TrackId;
                    return result;
                }
            }
            else if (host == "www.youtube.com" || host == "youtube.com" || host == "m.youtube.com" || host == "music.youtube.com")
            {
                string videoId = null;
                if (string.Equals(path, "/watch", StringComparison.OrdinalIgnoreCase))
                {
                    Match mv = YouTubeQueryVRegex.Match(query);
                    if (mv.Success) videoId = mv.Groups[1].Value;
                }
                else
                {
                    Match ms = YouTubeShortPathRegex.Match(path);
                    if (ms.Success) videoId = ms.Groups[1].Value;
                }

                if (!string.IsNullOrEmpty(videoId))
                {
                    result.Provider = "youtube";
                    result.TrackId = videoId;
                    result.OriginalUrl = (host == "music.youtube.com"
                        ? "https://music.youtube.com/watch?v="
                        : "https://www.youtube.com/watch?v=") + result.TrackId;
                    return result;
                }
            }
            else if (host == "youtu.be")
            {
                Match m = YouTubeBePathRegex.Match(path);
                if (m.Success)
                {
                    result.Provider = "youtube";
                    result.TrackId = m.Groups[1].Value;
                    result.OriginalUrl = "https://www.youtube.com/watch?v=" + result.TrackId;
                    return result;
                }
            }
            else if (AllowedAmazonMusicHosts.Contains(host))
            {
                Match m = AmazonPathRegex.Match(path);
                if (m.Success)
                {
                    string kind = m.Groups[1].Value.ToLowerInvariant();
                    string pathId = m.Groups[2].Value;
                    Match mAsin = AmazonTrackAsinRegex.Match(query);
                    string asin = mAsin.Success ? mAsin.Groups[1].Value : pathId;
                    result.Provider = "amazon";
                    result.TrackId = asin;
                    result.OriginalUrl = mAsin.Success || kind == "tracks"
                        ? "https://" + host + "/tracks/" + asin
                        : "https://" + host + "/" + kind + "/" + pathId;
                    return result;
                }
            }
            else if (host == "music.apple.com")
            {
                Match mSong = AppleMusicSongPathRegex.Match(path);
                if (mSong.Success)
                {
                    string region = mSong.Groups[1].Value.ToLowerInvariant();
                    string songId = mSong.Groups[2].Value;
                    result.Provider = "apple";
                    result.TrackId = songId;
                    result.OriginalUrl = "https://music.apple.com/" + region + "/song/" + songId;
                    return result;
                }
                Match mAlbum = AppleMusicAlbumPathRegex.Match(path);
                if (mAlbum.Success)
                {
                    string region = mAlbum.Groups[1].Value.ToLowerInvariant();
                    string albumId = mAlbum.Groups[2].Value;
                    Match mTrack = AppleMusicQueryIRegex.Match(query);
                    if (mTrack.Success)
                    {
                        string songId = mTrack.Groups[1].Value;
                        result.Provider = "apple";
                        result.TrackId = songId;
                        result.OriginalUrl = "https://music.apple.com/" + region + "/album/" + albumId + "?i=" + songId;
                        return result;
                    }
                }
            }

            result.Provider = "invalid";
            result.Query = "";
            result.RejectReason = "host_or_path_rejected(host=" + host + ", path=" + path + ")";
            return result;
        }

        return result;
    }

    public static string SanitizeSafeHttpsUrl(string raw)
    {
        string s = StripControlChars(raw ?? "").Trim();
        if (string.IsNullOrEmpty(s) || s.Length > 2048 || ContainsUnsafeUriChars(s))
            return "";
        return s.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? s : "";
    }

    public static string SanitizeSafeCoverDataUri(string raw)
    {
        string s = StripControlChars(raw ?? "").Trim();
        if (string.IsNullOrEmpty(s) || s.Length > 1500000)
            return "";
        string[] okPrefixes = new string[] {
            "data:image/png;base64,", "data:image/jpeg;base64,", "data:image/jpg;base64,",
            "data:image/webp;base64,", "data:image/gif;base64,", "data:image/bmp;base64," };
        int payloadStart = -1;
        for (int pi = 0; pi < okPrefixes.Length; pi++)
        {
            if (s.StartsWith(okPrefixes[pi], StringComparison.OrdinalIgnoreCase)) { payloadStart = okPrefixes[pi].Length; break; }
        }
        if (payloadStart < 0 || payloadStart >= s.Length) return "";
        for (int i = payloadStart; i < s.Length; i++)
        {
            char c = s[i];
            bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '+' || c == '/' || c == '=';
            if (!ok) return "";
        }
        return s;
    }

    public static bool TryNormalizeSafePlaybackDeepLink(string rawUri, out string normalizedUri)
    {
        normalizedUri = null;
        string cleaned = StripControlChars(rawUri ?? "").Trim();
        if (string.IsNullOrEmpty(cleaned) || cleaned.Length > 256 || ContainsUnsafeUriChars(cleaned))
            return false;

        Match mSp = SpotifyUriRegex.Match(cleaned);
        if (mSp.Success)
        {
            normalizedUri = "spotify:track:" + mSp.Groups[1].Value;
            return true;
        }

        Match mTi = TidalUriRegex.Match(cleaned);
        if (mTi.Success)
        {
            normalizedUri = "tidal://track/" + mTi.Groups[1].Value;
            return true;
        }

        if (cleaned.StartsWith("music://music.apple.com/", StringComparison.OrdinalIgnoreCase))
        {
            string httpsEquiv = "https://" + cleaned.Substring("music://".Length);
            ParsedMusicLink appleParsed = ParseMusicInput(httpsEquiv);
            if (appleParsed.Provider == "apple" && !string.IsNullOrEmpty(appleParsed.OriginalUrl))
            {
                normalizedUri = "music://" + appleParsed.OriginalUrl.Substring("https://".Length);
                return true;
            }
            return false;
        }

        if (!cleaned.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return false;

        ParsedMusicLink parsed = ParseMusicInput(cleaned);
        if ((parsed.Provider == "spotify" || parsed.Provider == "tidal" ||
             parsed.Provider == "youtube" || parsed.Provider == "amazon" ||
             parsed.Provider == "apple") &&
            !string.IsNullOrEmpty(parsed.OriginalUrl) &&
            parsed.OriginalUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
            !ContainsUnsafeUriChars(parsed.OriginalUrl))
        {
            normalizedUri = parsed.OriginalUrl;
            return true;
        }

        return false;
    }

    public static int ParseIso8601DurationMs(string isoDuration)
    {
        if (string.IsNullOrWhiteSpace(isoDuration)) return 0;
        Match m = Regex.Match(isoDuration.Trim(), @"^PT(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?$", RegexOptions.IgnoreCase, RegexTimeout);
        if (!m.Success) return 0;
        int h = m.Groups[1].Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        int min = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
        int sec = m.Groups[3].Success ? int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) : 0;
        return ((h * 3600) + (min * 60) + sec) * 1000;
    }

    public static string FormatDurationMs(int ms)
    {
        if (ms <= 0) return "0:00";
        int totalSec = ms / 1000;
        int hours = totalSec / 3600;
        int minutes = (totalSec % 3600) / 60;
        int seconds = totalSec % 60;
        if (hours > 0)
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:D2}:{2:D2}", hours, minutes, seconds);
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:D2}", minutes, seconds);
    }

    // =========================================================================
    // 08. QUEUE MANAGER (PERSISTENT, THREAD-SAFE, LIMITS, BLACKLIST, VOTE-SKIP)
    // =========================================================================
    protected List<QueueEntry> LoadQueue()
    {
        lock (StateLock)
        {
            if (QueueLoaded) return QueueItems;
            QueueLoaded = true;
            try
            {
                string path = GetQueueFilePath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    List<QueueEntry> loaded = JsonConvert.DeserializeObject<List<QueueEntry>>(json);
                    if (loaded != null)
                        QueueItems = loaded;
                }
            }
            catch (Exception ex)
            {
                CPH.LogWarn($"{LogTag} Failed to load queue.json: {SanitizeLogText(ex.Message)}");
                QueueItems = new List<QueueEntry>();
            }
            SetVarInt(VarQueueCount, QueueItems.Count);
            return QueueItems;
        }
    }

    protected void SaveQueueLocked()
    {
        try
        {
            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);
            string path = GetQueueFilePath();
            string json = JsonConvert.SerializeObject(QueueItems, Formatting.Indented);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
            SetVarInt(VarQueueCount, QueueItems.Count);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Failed to save queue.json: {SanitizeLogText(ex.Message)}");
        }
    }

    private static bool MatchesCsvBlacklist(string text, string csv)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(csv)) return false;
        string[] parts = csv.Split(new char[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string term = parts[i].Trim();
            if (term.Length > 0 && text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    public bool TryEnqueueTrack(MusicTrack track, string userName, string userId, PluginSettings settings, out QueueEntry createdEntry, out int queuePosition, out string errorKey)
    {
        createdEntry = null;
        queuePosition = 0;
        errorKey = "";

        if (track == null)
        {
            errorKey = "MsgTrackNotFound";
            return false;
        }

        if (settings.BlockExplicitTracks && track.IsExplicit)
        {
            errorKey = "MsgTrackExplicitBlocked";
            return false;
        }

        if (track.DurationMs > 0 && settings.MaxTrackDurationSec > 0 && (track.DurationMs / 1000) > settings.MaxTrackDurationSec)
        {
            errorKey = "MsgTrackTooLong";
            return false;
        }

        if (MatchesCsvBlacklist((track.Title ?? "") + " " + (track.Artist ?? ""), settings.BlacklistWordsCsv) ||
            MatchesCsvBlacklist(track.Artist ?? "", settings.BlacklistArtistsCsv))
        {
            errorKey = "MsgTrackBlacklisted";
            return false;
        }

        lock (StateLock)
        {
            if (!QueueLoaded) LoadQueue();

            if (QueueItems.Count >= settings.MaxQueueSize)
            {
                errorKey = "MsgQueueFull";
                return false;
            }

            string userKey = !string.IsNullOrEmpty(userId) ? userId : (userName ?? "");
            int userCount = 0;
            for (int i = 0; i < QueueItems.Count; i++)
            {
                QueueEntry e = QueueItems[i];
                if (e == null) continue;
                bool sameUser = !string.IsNullOrEmpty(userId)
                    ? string.Equals(e.RequestedByUserId, userId, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(e.RequestedBy, userName, StringComparison.OrdinalIgnoreCase);
                if (sameUser) userCount++;

                if (settings.PreventDuplicates && e.Track != null)
                {
                    bool sameId = !string.IsNullOrEmpty(track.TrackId) &&
                                  string.Equals(e.Track.TrackId, track.TrackId, StringComparison.OrdinalIgnoreCase) &&
                                  string.Equals(e.Track.Provider, track.Provider, StringComparison.OrdinalIgnoreCase);
                    bool sameTitleArtist = string.Equals(e.Track.Title ?? "", track.Title ?? "", StringComparison.OrdinalIgnoreCase) &&
                                           string.Equals(e.Track.Artist ?? "", track.Artist ?? "", StringComparison.OrdinalIgnoreCase);
                    if (sameId || sameTitleArtist)
                    {
                        errorKey = "MsgTrackDuplicate";
                        return false;
                    }
                }
            }

            if (userCount >= settings.MaxRequestsPerUser)
            {
                errorKey = "MsgUserLimitReached";
                return false;
            }

            if (settings.PreventDuplicates && CurrentNowPlaying != null && CurrentNowPlaying.HasTrack)
            {
                bool sameAsCurrent = (!string.IsNullOrEmpty(track.TrackId) && string.Equals(CurrentNowPlaying.TrackId, track.TrackId, StringComparison.OrdinalIgnoreCase)) ||
                    (string.Equals(CurrentNowPlaying.Title ?? "", track.Title ?? "", StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(CurrentNowPlaying.Artist ?? "", track.Artist ?? "", StringComparison.OrdinalIgnoreCase));
                if (sameAsCurrent)
                {
                    errorKey = "MsgTrackDuplicate";
                    return false;
                }
            }

            DateTime now = GetUtcNow();
            if (settings.GlobalCooldownSec > 0 && LastGlobalRequestUtc != DateTime.MinValue &&
                (now - LastGlobalRequestUtc).TotalSeconds < settings.GlobalCooldownSec)
            {
                errorKey = "MsgCooldownActive";
                return false;
            }

            if (settings.UserCooldownSec > 0 && !string.IsNullOrEmpty(userKey) &&
                UserLastRequestUtc.TryGetValue(userKey, out DateTime lastUserReq) &&
                (now - lastUserReq).TotalSeconds < settings.UserCooldownSec)
            {
                errorKey = "MsgCooldownActive";
                return false;
            }

            createdEntry = new QueueEntry
            {
                EntryId = Guid.NewGuid().ToString("N").Substring(0, 8),
                Track = track,
                RequestedBy = SanitizeUserName(userName),
                RequestedByUserId = userId ?? "",
                RequestedAtUtc = now.ToString("o", CultureInfo.InvariantCulture),
                DispatchedToPlayer = false
            };

            QueueItems.Add(createdEntry);
            queuePosition = QueueItems.Count;
            LastGlobalRequestUtc = now;
            if (!string.IsNullOrEmpty(userKey))
                UserLastRequestUtc[userKey] = now;

            SaveQueueLocked();
            return true;
        }
    }

    public bool RemoveUserLastRequest(string userName, string userId, out QueueEntry removed)
    {
        removed = null;
        lock (StateLock)
        {
            if (!QueueLoaded) LoadQueue();
            for (int i = QueueItems.Count - 1; i >= 0; i--)
            {
                QueueEntry e = QueueItems[i];
                if (e == null) continue;
                bool match = !string.IsNullOrEmpty(userId)
                    ? string.Equals(e.RequestedByUserId, userId, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(e.RequestedBy, userName, StringComparison.OrdinalIgnoreCase);
                if (match)
                {
                    removed = e;
                    QueueItems.RemoveAt(i);
                    SaveQueueLocked();
                    return true;
                }
            }
            return false;
        }
    }

    public bool RemoveQueueEntryById(string entryId)
    {
        if (string.IsNullOrEmpty(entryId)) return false;
        lock (StateLock)
        {
            if (!QueueLoaded) LoadQueue();
            for (int i = 0; i < QueueItems.Count; i++)
            {
                if (QueueItems[i] != null && string.Equals(QueueItems[i].EntryId, entryId, StringComparison.OrdinalIgnoreCase))
                {
                    QueueItems.RemoveAt(i);
                    SaveQueueLocked();
                    return true;
                }
            }
            return false;
        }
    }

    public int ClearQueueInternal()
    {
        lock (StateLock)
        {
            if (!QueueLoaded) LoadQueue();
            int count = QueueItems.Count;
            QueueItems.Clear();
            SaveQueueLocked();
            return count;
        }
    }

    public int RegisterVoteSkip(string voterKey, string currentTrackFingerprint, int threshold, out bool alreadyVoted, out bool thresholdReached)
    {
        alreadyVoted = false;
        thresholdReached = false;
        lock (StateLock)
        {
            if (!string.Equals(VoteSkipTrackFingerprint, currentTrackFingerprint ?? "", StringComparison.OrdinalIgnoreCase))
            {
                VoteSkipVoters.Clear();
                VoteSkipTrackFingerprint = currentTrackFingerprint ?? "";
            }
            if (VoteSkipVoters.Contains(voterKey))
            {
                alreadyVoted = true;
                return VoteSkipVoters.Count;
            }
            VoteSkipVoters.Add(voterKey);
            if (VoteSkipVoters.Count >= threshold)
            {
                thresholdReached = true;
                VoteSkipVoters.Clear();
                return threshold;
            }
            return VoteSkipVoters.Count;
        }
    }

    // =========================================================================
    // 09. BOUNDED HTTP, OAUTH 2.0 PKCE & EXTERNAL PROVIDER APIS
    // =========================================================================
    private static bool IsAllowedHost(string host, string allowedHost)
    {
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(allowedHost)) return false;
        if (string.Equals(host, allowedHost, StringComparison.OrdinalIgnoreCase)) return true;
        if (allowedHost.StartsWith("*.", StringComparison.Ordinal))
        {
            string suffix = allowedHost.Substring(1);
            return host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && host.Length > suffix.Length;
        }
        return false;
    }

    private static bool IsAllowedHostAny(string host, string[] allowedHosts)
    {
        if (allowedHosts == null || allowedHosts.Length == 0) return false;
        for (int i = 0; i < allowedHosts.Length; i++)
        {
            if (IsAllowedHost(host, allowedHosts[i]))
                return true;
        }
        return false;
    }

    private string HttpSendBounded(
        string url,
        string method,
        string[] allowedHosts,
        string bearerToken,
        string contentType,
        string body,
        string acceptHeader,
        int timeoutMs,
        int maxBytes,
        out int statusCode,
        bool addGitHubHeaders = false)
    {
        statusCode = 0;
        LastHttpRetryAfterSeconds = 0;
        string currentUrl = url;
        bool stripAuthOnNextHop = false;

        for (int hop = 0; hop <= 3; hop++)
        {
            if (!Uri.TryCreate(currentUrl, UriKind.Absolute, out Uri uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Blocked non-HTTPS URL.");
            }
            if (!IsAllowedHostAny(uri.Host, allowedHosts))
            {
                throw new InvalidOperationException("Blocked disallowed host: " + uri.Host);
            }

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(uri);
            req.Method = method;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = false;
            req.UserAgent = "sbot_music/" + ScriptVersion;
            if (!string.IsNullOrEmpty(acceptHeader))
                req.Accept = acceptHeader;
            if (addGitHubHeaders)
                req.Headers["X-GitHub-Api-Version"] = "2022-11-28";
            if (!stripAuthOnNextHop && !string.IsNullOrEmpty(bearerToken))
                req.Headers["Authorization"] = "Bearer " + bearerToken;

            if (!string.IsNullOrEmpty(body) && (method == "POST" || method == "PUT" || method == "PATCH"))
            {
                byte[] payload = new UTF8Encoding(false).GetBytes(body);
                req.ContentType = string.IsNullOrEmpty(contentType) ? "application/json" : contentType;
                req.ContentLength = payload.Length;
                using (Stream reqStream = req.GetRequestStream())
                {
                    reqStream.Write(payload, 0, payload.Length);
                }
            }
            else if (method == "POST" || method == "PUT")
            {
                req.ContentLength = 0;
            }

            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    statusCode = (int)resp.StatusCode;
                    if (statusCode >= 300 && statusCode < 400)
                    {
                        string loc = resp.Headers["Location"];
                        if (string.IsNullOrWhiteSpace(loc)) return "";
                        Uri nextUri = new Uri(uri, loc);
                        currentUrl = nextUri.AbsoluteUri;
                        stripAuthOnNextHop = true;
                        continue;
                    }

                    if (statusCode == 204)
                        return "";

                    using (Stream stream = resp.GetResponseStream())
                    {
                        if (stream == null) return "";
                        using (var ms = new MemoryStream())
                        {
                            byte[] buffer = new byte[8192];
                            int total = 0;
                            int read;
                            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                total += read;
                                if (total > maxBytes)
                                    throw new InvalidOperationException("HTTP response exceeded max byte limit.");
                                ms.Write(buffer, 0, read);
                            }
                            return Encoding.UTF8.GetString(ms.ToArray());
                        }
                    }
                }
            }
            catch (WebException wex)
            {
                if (wex.Response is HttpWebResponse errResp)
                {
                    statusCode = (int)errResp.StatusCode;
                    if (statusCode >= 300 && statusCode < 400)
                    {
                        string loc = errResp.Headers["Location"];
                        errResp.Dispose();
                        if (string.IsNullOrWhiteSpace(loc)) return "";
                        currentUrl = new Uri(uri, loc).AbsoluteUri;
                        stripAuthOnNextHop = true;
                        continue;
                    }
                    try
                    {
                        LastHttpRetryAfterSeconds = 0;
                        string retryAfterRaw = errResp.Headers["Retry-After"];
                        if (!string.IsNullOrWhiteSpace(retryAfterRaw) &&
                            int.TryParse(retryAfterRaw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int raSec) &&
                            raSec > 0)
                        {
                            LastHttpRetryAfterSeconds = Math.Min(raSec, 86400);
                        }
                        using (Stream errStream = errResp.GetResponseStream())
                        using (var sr = new StreamReader(errStream, Encoding.UTF8))
                        {
                            char[] errBuf = new char[2048];
                            string errBody = new string(errBuf, 0, sr.ReadBlock(errBuf, 0, errBuf.Length));
                            LogDebug("HTTP " + statusCode + " (" + uri.Host + ")" +
                                (LastHttpRetryAfterSeconds > 0 ? " [Retry-After: " + LastHttpRetryAfterSeconds + "s]" : "") +
                                ": " + SanitizeLogText(errBody));
                        }
                    }
                    catch { }
                    finally { errResp.Dispose(); }
                    return "";
                }
                throw;
            }
        }
        throw new InvalidOperationException("Too many HTTP redirects.");
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string GeneratePkceVerifier()
    {
        byte[] buf = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(buf);
        }
        return Base64UrlEncode(buf);
    }

    private static string ComputePkceChallenge(string verifier)
    {
        using (var sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.ASCII.GetBytes(verifier));
            return Base64UrlEncode(hash);
        }
    }

    private OAuthTokenData LoadOAuthToken(string secretFileName)
    {
        try
        {
            string json = ReadSecretFile(secretFileName);
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonConvert.DeserializeObject<OAuthTokenData>(json);
        }
        catch { return null; }
    }

    private bool SaveOAuthToken(string secretFileName, OAuthTokenData token)
    {
        if (token == null)
            return SaveSecretFile(secretFileName, "");
        string json = JsonConvert.SerializeObject(token, Formatting.None);
        return SaveSecretFile(secretFileName, json);
    }

    private class PendingOAuthSession
    {
        public string ProviderName;
        public string ClientId;
        public string TokenEndpoint;
        public string TokenAllowedHost;
        public string Scopes;
        public string SecretFileName;
        public string RedirectUri;
        public string State;
        public string Verifier;
        public DateTime CreatedUtc;
    }

    private static readonly Dictionary<string, PendingOAuthSession> PendingOAuthSessions =
        new Dictionary<string, PendingOAuthSession>(StringComparer.OrdinalIgnoreCase);

    public static bool TryParseOAuthCallbackUrl(string rawInput, out string code, out string state, out string error)
    {
        code = "";
        state = "";
        error = "";
        string cleaned = StripControlChars(rawInput ?? "").Trim();
        if (string.IsNullOrEmpty(cleaned) || cleaned.Length > 4096)
            return false;

        string query = "";
        if (cleaned.IndexOf("://", StringComparison.Ordinal) >= 0)
        {
            if (!Uri.TryCreate(cleaned, UriKind.Absolute, out Uri uri))
                return false;
            query = uri.Query ?? "";
        }
        else
        {
            query = cleaned;
        }

        if (query.StartsWith("?", StringComparison.Ordinal))
            query = query.Substring(1);
        int hashIdx = query.IndexOf('#');
        if (hashIdx >= 0)
            query = query.Substring(0, hashIdx);

        if (string.IsNullOrEmpty(query))
            return false;

        string[] pairs = query.Split('&');
        for (int i = 0; i < pairs.Length; i++)
        {
            string pair = pairs[i];
            if (string.IsNullOrEmpty(pair)) continue;
            int eq = pair.IndexOf('=');
            if (eq <= 0) continue;
            string k = Uri.UnescapeDataString(pair.Substring(0, eq).Replace('+', ' '));
            string v = Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+', ' '));
            if (string.Equals(k, "code", StringComparison.OrdinalIgnoreCase)) code = v;
            else if (string.Equals(k, "state", StringComparison.OrdinalIgnoreCase)) state = v;
            else if (string.Equals(k, "error", StringComparison.OrdinalIgnoreCase)) error = v;
        }

        return !string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(error);
    }

    private bool ExchangeOAuthCodeForToken(
        PendingOAuthSession session,
        string code,
        string returnedState,
        string err,
        out string statusMessage)
    {
        statusMessage = "";
        if (session == null)
        {
            statusMessage = "Keine aktive Login-Sitzung gefunden. Bitte zuerst auf Verbinden klicken.";
            return false;
        }

        if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(code) || !string.Equals(session.State, returnedState, StringComparison.Ordinal))
        {
            statusMessage = session.ProviderName + "-Autorisierung fehlgeschlagen oder State ungültig.";
            return false;
        }

        string formBody = "grant_type=authorization_code" +
            "&code=" + Uri.EscapeDataString(code) +
            "&redirect_uri=" + Uri.EscapeDataString(session.RedirectUri) +
            "&client_id=" + Uri.EscapeDataString(session.ClientId) +
            "&code_verifier=" + Uri.EscapeDataString(session.Verifier);

        string tokenJson = HttpSendBounded(
            session.TokenEndpoint, "POST", new string[] { session.TokenAllowedHost }, null,
            "application/x-www-form-urlencoded", formBody, "application/json",
            ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);

        if (sc < 200 || sc >= 300 || string.IsNullOrWhiteSpace(tokenJson))
        {
            statusMessage = session.ProviderName + " Token-Austausch fehlgeschlagen (HTTP " + sc + ").";
            return false;
        }

        JObject obj = JObject.Parse(tokenJson);
        string access = obj["access_token"] != null ? obj["access_token"].ToString() : "";
        string refresh = obj["refresh_token"] != null ? obj["refresh_token"].ToString() : "";
        int expiresIn = obj["expires_in"] != null ? obj["expires_in"].Value<int>() : 3600;
        if (string.IsNullOrEmpty(access))
        {
            statusMessage = session.ProviderName + " lieferte kein Access-Token.";
            return false;
        }

        var tokenData = new OAuthTokenData
        {
            ClientId = session.ClientId,
            AccessToken = access,
            RefreshToken = refresh,
            Scope = session.Scopes,
            ExpiresAtUtc = GetUtcNow().AddSeconds(expiresIn).ToString("o", CultureInfo.InvariantCulture)
        };

        if (!SaveOAuthToken(session.SecretFileName, tokenData))
        {
            statusMessage = "DPAPI-Verschlüsselung fehlgeschlagen — Token nicht gespeichert.";
            return false;
        }

        lock (StateLock) { PendingOAuthSessions.Remove(session.ProviderName); }
        statusMessage = session.ProviderName + " erfolgreich verbunden (DPAPI-verschlüsselt gespeichert).";
        return true;
    }

    private bool CompleteManualOAuthPkceFlow(string providerName, string rawCallbackUrl, out string statusMessage)
    {
        statusMessage = "";
        PendingOAuthSession session = null;
        lock (StateLock)
        {
            PendingOAuthSessions.TryGetValue(providerName ?? "", out session);
        }

        if (session == null || (GetUtcNow() - session.CreatedUtc) > TimeSpan.FromMinutes(10))
        {
            statusMessage = "Keine aktive " + providerName + "-Login-Sitzung (oder abgelaufen). Bitte zuerst auf Verbinden klicken.";
            return false;
        }

        if (!TryParseOAuthCallbackUrl(rawCallbackUrl, out string code, out string returnedState, out string err))
        {
            statusMessage = "Ungültige Callback-URL. Bitte die komplette URL aus der Browser-Adresszeile einfügen.";
            return false;
        }

        try
        {
            return ExchangeOAuthCodeForToken(session, code, returnedState, err, out statusMessage);
        }
        catch (Exception ex)
        {
            statusMessage = providerName + " OAuth-Fehler: " + SanitizeLogText(ex.Message);
            return false;
        }
    }

    private bool StartOAuthPkceFlow(
        string providerName,
        string clientId,
        string authorizeEndpoint,
        string tokenEndpoint,
        string tokenAllowedHost,
        string scopes,
        string secretFileName,
        int callbackPort,
        out bool needsManualCallback,
        out string statusMessage)
    {
        needsManualCallback = false;
        statusMessage = "";
        if (string.IsNullOrWhiteSpace(clientId))
        {
            statusMessage = providerName + " Client-ID fehlt.";
            return false;
        }

        string redirectUri = "http://127.0.0.1:" + callbackPort.ToString(CultureInfo.InvariantCulture) + "/callback";
        string state = GeneratePkceVerifier().Substring(0, 16);
        string verifier = GeneratePkceVerifier();
        string challenge = ComputePkceChallenge(verifier);

        var session = new PendingOAuthSession
        {
            ProviderName = providerName,
            ClientId = clientId,
            TokenEndpoint = tokenEndpoint,
            TokenAllowedHost = tokenAllowedHost,
            Scopes = scopes,
            SecretFileName = secretFileName,
            RedirectUri = redirectUri,
            State = state,
            Verifier = verifier,
            CreatedUtc = GetUtcNow()
        };
        lock (StateLock) { PendingOAuthSessions[providerName] = session; }

        string authUrl = authorizeEndpoint +
            "?response_type=code" +
            "&client_id=" + Uri.EscapeDataString(clientId) +
            "&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
            "&scope=" + Uri.EscapeDataString(scopes) +
            "&state=" + Uri.EscapeDataString(state) +
            "&code_challenge_method=S256" +
            "&code_challenge=" + Uri.EscapeDataString(challenge);

        HttpListener listener = null;
        bool listenerStarted = false;
        try
        {
            listener = new HttpListener();
            listener.Prefixes.Add("http://127.0.0.1:" + callbackPort.ToString(CultureInfo.InvariantCulture) + "/");
            listener.Start();
            listenerStarted = true;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} {providerName} local HttpListener unavailable ({SanitizeLogText(ex.Message)}); falling back to manual callback paste.");
            if (listener != null)
            {
                try { listener.Close(); } catch { }
                listener = null;
            }
        }

        if (!listenerStarted)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = authUrl, UseShellExecute = true });
                needsManualCallback = true;
                statusMessage = "Port-Listener blockiert — nach Browser-Login die komplette URL aus der Adresszeile unten einfügen.";
                return false;
            }
            catch (Exception ex)
            {
                statusMessage = providerName + " Browser-Start fehlgeschlagen: " + SanitizeLogText(ex.Message);
                return false;
            }
        }

        try
        {
            Process.Start(new ProcessStartInfo { FileName = authUrl, UseShellExecute = true });

            IAsyncResult asyncCtx = listener.BeginGetContext(null, null);
            if (!asyncCtx.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(120)))
            {
                needsManualCallback = true;
                statusMessage = "Zeitüberschreitung (120s) — alternativ kannst du die Browser-Callback-URL unten manuell einfügen.";
                return false;
            }

            HttpListenerContext ctx = listener.EndGetContext(asyncCtx);
            string code = ctx.Request.QueryString["code"];
            string returnedState = ctx.Request.QueryString["state"];
            string err = ctx.Request.QueryString["error"];

            string html = string.IsNullOrEmpty(err) && !string.IsNullOrEmpty(code)
                ? "<html><body style='background:#16161c;color:#4ade80;font-family:Segoe UI,sans-serif;text-align:center;padding:48px'><h2>&#10004; " + providerName + " erfolgreich verbunden!</h2><p style='color:#9a9ab0'>Du kannst diesen Tab jetzt schließen und zu Streamer.bot zurückkehren.</p></body></html>"
                : "<html><body style='background:#16161c;color:#f87171;font-family:Segoe UI,sans-serif;text-align:center;padding:48px'><h2>&#10006; " + providerName + "-Login abgebrochen</h2><p style='color:#9a9ab0'>Bitte erneut versuchen.</p></body></html>";
            byte[] htmlBytes = Encoding.UTF8.GetBytes(html);
            ctx.Response.ContentType = "text/html; charset=utf-8";
            ctx.Response.ContentLength64 = htmlBytes.Length;
            ctx.Response.OutputStream.Write(htmlBytes, 0, htmlBytes.Length);
            ctx.Response.OutputStream.Close();

            return ExchangeOAuthCodeForToken(session, code, returnedState, err, out statusMessage);
        }
        catch (Exception ex)
        {
            statusMessage = providerName + " OAuth-Fehler: " + SanitizeLogText(ex.Message);
            return false;
        }
        finally
        {
            if (listener != null)
            {
                try { listener.Stop(); listener.Close(); } catch { }
            }
        }
    }

    private string EnsureOAuthAccessToken(string secretFileName, string configuredClientId, string tokenEndpoint, string tokenHost)
    {
        lock (TokenRefreshLock)
        {
            return EnsureOAuthAccessTokenLocked(secretFileName, configuredClientId, tokenEndpoint, tokenHost);
        }
    }

    private string EnsureOAuthAccessTokenLocked(string secretFileName, string configuredClientId, string tokenEndpoint, string tokenHost)
    {
        OAuthTokenData token = LoadOAuthToken(secretFileName);
        if (token == null) return "";
        if (token.HasValidAccessToken(GetUtcNow()))
            return token.AccessToken;
        if (string.IsNullOrWhiteSpace(token.RefreshToken))
            return "";

        string clientId = !string.IsNullOrWhiteSpace(configuredClientId) ? configuredClientId : token.ClientId;
        if (string.IsNullOrWhiteSpace(clientId)) return "";

        try
        {
            string formBody = "grant_type=refresh_token" +
                "&refresh_token=" + Uri.EscapeDataString(token.RefreshToken) +
                "&client_id=" + Uri.EscapeDataString(clientId);

            string json = HttpSendBounded(
                tokenEndpoint, "POST", new string[] { tokenHost }, null,
                "application/x-www-form-urlencoded", formBody, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);

            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JObject obj = JObject.Parse(json);
                string newAccess = obj["access_token"] != null ? obj["access_token"].ToString() : "";
                string newRefresh = obj["refresh_token"] != null ? obj["refresh_token"].ToString() : "";
                int expiresIn = obj["expires_in"] != null ? obj["expires_in"].Value<int>() : 3600;
                if (!string.IsNullOrEmpty(newAccess))
                {
                    token.AccessToken = newAccess;
                    if (!string.IsNullOrEmpty(newRefresh))
                        token.RefreshToken = newRefresh;
                    token.ExpiresAtUtc = GetUtcNow().AddSeconds(expiresIn).ToString("o", CultureInfo.InvariantCulture);
                    SaveOAuthToken(secretFileName, token);
                    return token.AccessToken;
                }
            }
        }
        catch (Exception ex)
        {
            LogDebug("OAuth refresh failed (" + tokenHost + "): " + ex.Message);
        }
        return "";
    }

    // --- SPOTIFY WEB API ---
    private string GetSpotifyToken(PluginSettings settings)
    {
        if (settings == null || !settings.SpotifyEnabled) return "";
        return EnsureOAuthAccessToken(SpotifyAuthFileName, GetSpotifyClientId(), "https://accounts.spotify.com/api/token", "accounts.spotify.com");
    }

    private MusicTrack ParseSpotifyTrackObject(JObject item)
    {
        if (item == null) return null;
        string id = item["id"] != null ? item["id"].ToString() : "";
        string title = item["name"] != null ? item["name"].ToString() : "";
        if (string.IsNullOrEmpty(title)) return null;

        var artistNames = new List<string>();
        JArray artists = item["artists"] as JArray;
        if (artists != null)
        {
            for (int i = 0; i < artists.Count; i++)
            {
                string n = artists[i]?["name"]?.ToString();
                if (!string.IsNullOrEmpty(n)) artistNames.Add(n);
            }
        }

        string albumName = item["album"]?["name"]?.ToString() ?? "";
        string coverUrl = "";
        JArray imgs = item["album"]?["images"] as JArray;
        if (imgs != null && imgs.Count > 0)
            coverUrl = imgs[0]?["url"]?.ToString() ?? "";

        int durMs = item["duration_ms"] != null ? item["duration_ms"].Value<int>() : 0;
        bool isExp = item["explicit"] != null && item["explicit"].Value<bool>();
        string uri = item["uri"] != null ? item["uri"].ToString() : (!string.IsNullOrEmpty(id) ? "spotify:track:" + id : "");

        return new MusicTrack
        {
            TrackId = id,
            Provider = "spotify",
            Title = title,
            Artist = string.Join(", ", artistNames.ToArray()),
            Album = albumName,
            DurationMs = durMs,
            CoverUrl = coverUrl,
            Uri = uri,
            ExternalUrl = !string.IsNullOrEmpty(id) ? "https://open.spotify.com/track/" + id : "",
            IsExplicit = isExp
        };
    }

    private MusicTrack GetSpotifyTrackById(string trackId, PluginSettings settings)
    {
        if (string.IsNullOrEmpty(trackId)) return null;
        string token = GetSpotifyToken(settings);
        if (!string.IsNullOrEmpty(token))
        {
            try
            {
                string json = HttpSendBounded(
                    "https://api.spotify.com/v1/tracks/" + Uri.EscapeDataString(trackId),
                    "GET", new string[] { "api.spotify.com" }, token, null, null, "application/json",
                    ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
                if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
                    return ParseSpotifyTrackObject(JObject.Parse(json));
            }
            catch (Exception ex) { LogDebug("Spotify GetTrack error: " + ex.Message); }
        }

        // Public oEmbed fallback (works even without Spotify OAuth connection)
        try
        {
            string canonicalUrl = "https://open.spotify.com/track/" + Uri.EscapeDataString(trackId);
            string oembedUrl = "https://open.spotify.com/oembed?url=" + Uri.EscapeDataString(canonicalUrl);
            string json = HttpSendBounded(
                oembedUrl, "GET", new string[] { "open.spotify.com" }, null, null, null, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JObject obj = JObject.Parse(json);
                string title = obj["title"] != null ? obj["title"].ToString() : "";
                string thumb = obj["thumbnail_url"] != null ? obj["thumbnail_url"].ToString() : "";
                if (!string.IsNullOrWhiteSpace(title))
                {
                    return new MusicTrack
                    {
                        TrackId = trackId,
                        Provider = "spotify",
                        Title = StripControlChars(title).Trim(),
                        Artist = "Spotify",
                        DurationMs = 0,
                        CoverUrl = thumb,
                        Uri = "spotify:track:" + trackId,
                        ExternalUrl = canonicalUrl
                    };
                }
            }
        }
        catch (Exception ex) { LogDebug("Spotify oEmbed fallback error: " + ex.Message); }
        return null;
    }

    private List<MusicTrack> SearchSpotifyCandidates(string query, PluginSettings settings, int limit)
    {
        List<MusicTrack> results = new List<MusicTrack>();
        string token = GetSpotifyToken(settings);
        if (string.IsNullOrEmpty(token) || string.IsNullOrWhiteSpace(query)) return results;
        int clamped = ClampInt(limit, 1, 10);
        try
        {
            string url = "https://api.spotify.com/v1/search?type=track&limit=" + clamped + "&q=" + Uri.EscapeDataString(query.Trim());
            string json = HttpSendBounded(
                url, "GET", new string[] { "api.spotify.com" }, token, null, null, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JObject root = JObject.Parse(json);
                JArray items = root["tracks"]?["items"] as JArray;
                if (items != null)
                {
                    foreach (JToken tok in items)
                    {
                        MusicTrack t = ParseSpotifyTrackObject(tok as JObject);
                        if (t != null) results.Add(t);
                    }
                }
            }
        }
        catch (Exception ex) { LogDebug("Spotify Search error: " + ex.Message); }
        return results;
    }

    private MusicTrack SearchSpotifyTrack(string query, PluginSettings settings)
    {
        List<MusicTrack> list = SearchSpotifyCandidates(query, settings, 1);
        return list.Count > 0 ? list[0] : null;
    }

    private NowPlayingState GetSpotifyCurrentlyPlaying(PluginSettings settings)
    {
        DateTime nowUtc = GetUtcNow();
        lock (StateLock)
        {
            if (nowUtc < SpotifyRateLimitedUntilUtc)
                return null;
            if (LastSpotifyPollState != null && (nowUtc - LastSpotifyPollUtc).TotalSeconds < SpotifyPollMinIntervalSec)
                return LastSpotifyPollState;
            LastSpotifyPollUtc = nowUtc;
        }

        string token = GetSpotifyToken(settings);
        if (string.IsNullOrEmpty(token)) return null;
        try
        {
            string json = HttpSendBounded(
                "https://api.spotify.com/v1/me/player/currently-playing",
                "GET", new string[] { "api.spotify.com" }, token, null, null, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc == 429)
            {
                int retryAfterSec = LastHttpRetryAfterSeconds;
                int backoffSec = retryAfterSec > 0
                    ? Math.Max(SpotifyRateLimitBackoffSec, retryAfterSec)
                    : SpotifyRateLimitBackoffSec;
                lock (StateLock)
                {
                    SpotifyRateLimitedUntilUtc = GetUtcNow().AddSeconds(backoffSec);
                    LastSpotifyPollState = null;
                }
                CPH.LogWarn($"{LogTag} Spotify API HTTP 429 (QUOTA_EXCEEDED) — pausing Spotify polling for {backoffSec}s (Retry-After={retryAfterSec}s, SMTC fallback active).");
                return null;
            }
            if (sc == 204 || sc < 200 || sc >= 300 || string.IsNullOrWhiteSpace(json))
            {
                lock (StateLock) { LastSpotifyPollState = null; }
                return null;
            }

            JObject obj = JObject.Parse(json);
            JObject item = obj["item"] as JObject;
            MusicTrack track = ParseSpotifyTrackObject(item);
            if (track == null)
            {
                lock (StateLock) { LastSpotifyPollState = null; }
                return null;
            }

            NowPlayingState state = new NowPlayingState
            {
                HasTrack = true,
                IsPlaying = obj["is_playing"] != null && obj["is_playing"].Value<bool>(),
                Title = track.Title,
                Artist = track.Artist,
                Album = track.Album,
                Provider = "spotify",
                SourceAppId = "Spotify API",
                TrackId = track.TrackId,
                CoverUrl = track.CoverUrl,
                CoverDataUri = "",
                PositionMs = obj["progress_ms"] != null ? obj["progress_ms"].Value<int>() : 0,
                DurationMs = track.DurationMs,
                UpdatedAtUtc = GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
            };
            lock (StateLock) { LastSpotifyPollState = state; }
            return state;
        }
        catch (Exception ex) { LogDebug("Spotify CurrentlyPlaying error: " + ex.Message); }
        return null;
    }

    private bool SpotifyAddToQueue(string spotifyUri, PluginSettings settings)
    {
        string token = GetSpotifyToken(settings);
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(spotifyUri)) return false;
        try
        {
            string url = "https://api.spotify.com/v1/me/player/queue?uri=" + Uri.EscapeDataString(spotifyUri);
            if (!string.IsNullOrWhiteSpace(settings.SpotifyPreferredDeviceId))
                url += "&device_id=" + Uri.EscapeDataString(settings.SpotifyPreferredDeviceId);
            HttpSendBounded(url, "POST", new string[] { "api.spotify.com" }, token, null, null, "application/json",
                ProviderHttpTimeoutMs, 64 * 1024, out int sc);
            return sc >= 200 && sc < 300;
        }
        catch (Exception ex) { LogDebug("SpotifyAddToQueue error: " + ex.Message); return false; }
    }

    private bool SpotifyPlaybackCommand(string endpoint, string httpMethod, PluginSettings settings)
    {
        string token = GetSpotifyToken(settings);
        if (string.IsNullOrEmpty(token)) return false;
        try
        {
            string url = "https://api.spotify.com/v1/me/player/" + endpoint;
            if (!string.IsNullOrWhiteSpace(settings.SpotifyPreferredDeviceId))
                url += "?device_id=" + Uri.EscapeDataString(settings.SpotifyPreferredDeviceId);
            HttpSendBounded(url, httpMethod, new string[] { "api.spotify.com" }, token, null, null, "application/json",
                ProviderHttpTimeoutMs, 64 * 1024, out int sc);
            return sc >= 200 && sc < 300;
        }
        catch (Exception ex) { LogDebug("Spotify " + endpoint + " error: " + ex.Message); return false; }
    }

    private List<KeyValuePair<string, string>> SpotifyGetDevices(PluginSettings settings)
    {
        var list = new List<KeyValuePair<string, string>>();
        string token = GetSpotifyToken(settings);
        if (string.IsNullOrEmpty(token)) return list;
        try
        {
            string json = HttpSendBounded(
                "https://api.spotify.com/v1/me/player/devices",
                "GET", new string[] { "api.spotify.com" }, token, null, null, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JArray devs = JObject.Parse(json)["devices"] as JArray;
                if (devs != null)
                {
                    for (int i = 0; i < devs.Count; i++)
                    {
                        string id = devs[i]?["id"]?.ToString() ?? "";
                        string name = devs[i]?["name"]?.ToString() ?? "Device";
                        string type = devs[i]?["type"]?.ToString() ?? "";
                        bool active = devs[i]?["is_active"] != null && devs[i]["is_active"].Value<bool>();
                        if (!string.IsNullOrEmpty(id))
                            list.Add(new KeyValuePair<string, string>(id, (active ? "● " : "") + name + " (" + type + ")"));
                    }
                }
            }
        }
        catch (Exception ex) { LogDebug("SpotifyGetDevices error: " + ex.Message); }
        return list;
    }

    // --- TIDAL OPENAPI v2 ---
    private string GetTidalToken(PluginSettings settings)
    {
        if (settings == null || !settings.TidalEnabled) return "";
        return EnsureOAuthAccessToken(TidalAuthFileName, GetTidalClientId(), "https://auth.tidal.com/v1/oauth2/token", "auth.tidal.com");
    }

    private MusicTrack GetTidalTrackById(string trackId, PluginSettings settings)
    {
        string token = GetTidalToken(settings);
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(trackId)) return null;
        try
        {
            string url = "https://openapi.tidal.com/v2/tracks/" + Uri.EscapeDataString(trackId) + "?countryCode=DE&include=artists,albums";
            string json = HttpSendBounded(
                url, "GET", new string[] { "openapi.tidal.com" }, token, null, null, "application/vnd.tidal.v1+json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JObject root = JObject.Parse(json);
                JObject attrs = root["data"]?["attributes"] as JObject;
                if (attrs != null)
                {
                    string title = attrs["title"]?.ToString() ?? "";
                    int durMs = ParseIso8601DurationMs(attrs["duration"]?.ToString() ?? "");
                    string artist = "";
                    JArray included = root["included"] as JArray;
                    if (included != null)
                    {
                        for (int i = 0; i < included.Count; i++)
                        {
                            if (string.Equals(included[i]?["type"]?.ToString(), "artists", StringComparison.OrdinalIgnoreCase))
                            {
                                string n = included[i]?["attributes"]?["name"]?.ToString();
                                if (!string.IsNullOrEmpty(n))
                                    artist = string.IsNullOrEmpty(artist) ? n : artist + ", " + n;
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(title))
                    {
                        return new MusicTrack
                        {
                            TrackId = trackId,
                            Provider = "tidal",
                            Title = title,
                            Artist = artist,
                            DurationMs = durMs,
                            Uri = "tidal://track/" + trackId,
                            ExternalUrl = "https://listen.tidal.com/track/" + trackId,
                            IsExplicit = attrs["explicit"] != null && attrs["explicit"].Value<bool>()
                        };
                    }
                }
            }
        }
        catch (Exception ex) { LogDebug("Tidal GetTrack error: " + ex.Message); }
        return null;
    }

    // --- YOUTUBE DATA API v3 & OEMBED ---
    private MusicTrack GetYouTubeOEmbed(string videoId)
    {
        if (string.IsNullOrEmpty(videoId)) return null;
        try
        {
            string url = "https://www.youtube.com/oembed?format=json&url=" + Uri.EscapeDataString("https://www.youtube.com/watch?v=" + videoId);
            string json = HttpSendBounded(
                url, "GET", new string[] { "www.youtube.com" }, null, null, null, "application/json",
                ProviderHttpTimeoutMs, 128 * 1024, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JObject obj = JObject.Parse(json);
                string title = obj["title"]?.ToString() ?? "";
                string author = obj["author_name"]?.ToString() ?? "";
                string thumb = obj["thumbnail_url"]?.ToString() ?? "";
                if (!string.IsNullOrEmpty(title))
                {
                    return new MusicTrack
                    {
                        TrackId = videoId,
                        Provider = "youtube",
                        Title = title,
                        Artist = author,
                        CoverUrl = thumb,
                        Uri = "https://music.youtube.com/watch?v=" + videoId,
                        ExternalUrl = "https://music.youtube.com/watch?v=" + videoId
                    };
                }
            }
        }
        catch (Exception ex) { LogDebug("YouTube oEmbed error: " + ex.Message); }
        return null;
    }

    private MusicTrack GetYouTubeTrackById(string videoId, PluginSettings settings)
    {
        string apiKey = ReadSecretFile(YouTubeApiKeyFileName);
        if (!string.IsNullOrEmpty(apiKey) && settings.YouTubeEnabled)
        {
            try
            {
                string url = "https://www.googleapis.com/youtube/v3/videos?part=snippet,contentDetails&id=" +
                    Uri.EscapeDataString(videoId) + "&key=" + Uri.EscapeDataString(apiKey);
                string json = HttpSendBounded(
                    url, "GET", new string[] { "www.googleapis.com" }, null, null, null, "application/json",
                    ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
                if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
                {
                    JArray items = JObject.Parse(json)["items"] as JArray;
                    if (items != null && items.Count > 0)
                    {
                        JObject item = items[0] as JObject;
                        string title = item?["snippet"]?["title"]?.ToString() ?? "";
                        string channel = item?["snippet"]?["channelTitle"]?.ToString() ?? "";
                        string thumb = item?["snippet"]?["thumbnails"]?["high"]?["url"]?.ToString()
                            ?? item?["snippet"]?["thumbnails"]?["default"]?["url"]?.ToString() ?? "";
                        int durMs = ParseIso8601DurationMs(item?["contentDetails"]?["duration"]?.ToString() ?? "");
                        if (!string.IsNullOrEmpty(title))
                        {
                            return new MusicTrack
                            {
                                TrackId = videoId,
                                Provider = "youtube",
                                Title = title,
                                Artist = channel,
                                DurationMs = durMs,
                                CoverUrl = thumb,
                                Uri = "https://music.youtube.com/watch?v=" + videoId,
                                ExternalUrl = "https://music.youtube.com/watch?v=" + videoId
                            };
                        }
                    }
                }
            }
            catch (Exception ex) { LogDebug("YouTube Data API GetTrack error: " + ex.Message); }
        }
        return GetYouTubeOEmbed(videoId);
    }

    private MusicTrack SearchYouTubeTrack(string query, PluginSettings settings)
    {
        string apiKey = ReadSecretFile(YouTubeApiKeyFileName);
        if (string.IsNullOrEmpty(apiKey) || !settings.YouTubeEnabled || string.IsNullOrWhiteSpace(query))
            return null;
        try
        {
            string url = "https://www.googleapis.com/youtube/v3/search?part=snippet&type=video&videoCategoryId=10&maxResults=1&q=" +
                Uri.EscapeDataString(query.Trim()) + "&key=" + Uri.EscapeDataString(apiKey);
            string json = HttpSendBounded(
                url, "GET", new string[] { "www.googleapis.com" }, null, null, null, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JArray items = JObject.Parse(json)["items"] as JArray;
                if (items != null && items.Count > 0)
                {
                    string videoId = items[0]?["id"]?["videoId"]?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(videoId))
                        return GetYouTubeTrackById(videoId, settings);
                }
            }
        }
        catch (Exception ex) { LogDebug("YouTube Search error: " + ex.Message); }
        return null;
    }

    // --- APPLE MUSIC (PUBLIC ITUNES LOOKUP API — NO DEVELOPER ACCOUNT NEEDED) ---
    private MusicTrack GetAppleMusicTrackById(string trackId, string fallbackUrl)
    {
        if (string.IsNullOrEmpty(trackId)) return null;
        try
        {
            string url = "https://itunes.apple.com/lookup?id=" + Uri.EscapeDataString(trackId);
            string json = HttpSendBounded(
                url, "GET", new string[] { "itunes.apple.com" }, null, null, null, "application/json",
                ProviderHttpTimeoutMs, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                JArray results = JObject.Parse(json)["results"] as JArray;
                if (results != null && results.Count > 0)
                {
                    JObject item = results[0] as JObject;
                    string title = item?["trackName"]?.ToString() ?? "";
                    string artist = item?["artistName"]?.ToString() ?? "";
                    int durMs = item?["trackTimeMillis"] != null ? item["trackTimeMillis"].Value<int>() : 0;
                    string art = item?["artworkUrl100"]?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(art))
                        art = art.Replace("100x100bb", "600x600bb");
                    string exp = item?["trackExplicitness"]?.ToString() ?? "";
                    bool isExplicit = string.Equals(exp, "explicit", StringComparison.OrdinalIgnoreCase);
                    if (!string.IsNullOrEmpty(title))
                    {
                        return new MusicTrack
                        {
                            TrackId = trackId,
                            Provider = "apple",
                            Title = StripControlChars(title).Trim(),
                            Artist = StripControlChars(artist).Trim(),
                            DurationMs = durMs,
                            CoverUrl = art,
                            IsExplicit = isExplicit,
                            Uri = fallbackUrl,
                            ExternalUrl = fallbackUrl
                        };
                    }
                }
            }
        }
        catch (Exception ex) { LogDebug("Apple Music iTunes Lookup error: " + ex.Message); }
        return null;
    }

    // --- CROSS-PROVIDER RESOLUTION: SONGLINK/ODESLI + NORMALIZATION + VERIFIED SCORING ---
    public class OdesliLookupResult
    {
        public string SpotifyTrackId { get; set; }
        public string SpotifyUrl { get; set; }
        public string TidalUrl { get; set; }
        public string AppleMusicUrl { get; set; }
        public string AmazonMusicUrl { get; set; }
        public string YouTubeMusicUrl { get; set; }
        public string YouTubeUrl { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string CoverUrl { get; set; }

        public string GetUrlForProvider(string provider)
        {
            if (string.IsNullOrWhiteSpace(provider)) return "";
            switch (provider.Trim().ToLowerInvariant())
            {
                case "spotify": return SpotifyUrl ?? "";
                case "tidal": return TidalUrl ?? "";
                case "apple":
                case "apple_music": return AppleMusicUrl ?? "";
                case "amazon":
                case "amazon_music": return AmazonMusicUrl ?? "";
                case "youtube":
                case "youtube_music": return !string.IsNullOrEmpty(YouTubeMusicUrl) ? YouTubeMusicUrl : (YouTubeUrl ?? "");
                default: return "";
            }
        }
    }

    private const int MaxOdesliCacheEntries = 200;
    private static readonly Dictionary<string, OdesliLookupResult> OdesliCache =
        new Dictionary<string, OdesliLookupResult>(StringComparer.OrdinalIgnoreCase);

    private static readonly Regex TitleNoiseParenRegex = new Regex(
        @"[\(\[\{]\s*(?:official(?:\s+music|\s+lyric|\s+audio|\s+visualizer)?\s*(?:video|audio|mv|hd|4k)?|music\s+video|lyric(?:s)?\s*video|visualizer|audio|hd|4k|hq|explicit|clean|full\s+song|prod\.?\s+by[^)\]}]*)\s*[\)\]\}]",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex TitleNoisePipeSuffixRegex = new Regex(
        @"\s*\|\s*(?:official|music\s+video|lyric|audio|hd|4k).*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex ChannelSuffixNoiseRegex = new Regex(
        @"(?:\s*-\s*topic|\s+vevo|\s+official)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex ArtistTitleSplitRegex = new Regex(
        @"^(.+?)\s+[\-\u2013\u2014]\s+(.+)$",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly HashSet<string> ScoringStopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "feat", "ft", "featuring", "with", "official", "video", "music", "audio",
        "lyric", "lyrics", "visualizer", "hd", "4k", "hq", "prod", "by", "the", "a", "an", "and"
    };

    public static OdesliLookupResult ParseOdesliResponse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            JObject root = JObject.Parse(json);
            OdesliLookupResult res = new OdesliLookupResult();

            // 1. Platform URLs & direct Spotify entity mapping
            JObject links = root["linksByPlatform"] as JObject;
            if (links != null)
            {
                res.SpotifyUrl = StripControlChars(links["spotify"]?["url"]?.ToString() ?? "").Trim();
                res.TidalUrl = StripControlChars(links["tidal"]?["url"]?.ToString() ?? "").Trim();
                res.AppleMusicUrl = StripControlChars(links["appleMusic"]?["url"]?.ToString() ?? "").Trim();
                res.AmazonMusicUrl = StripControlChars(links["amazonMusic"]?["url"]?.ToString() ?? "").Trim();
                res.YouTubeMusicUrl = StripControlChars(links["youtubeMusic"]?["url"]?.ToString() ?? "").Trim();
                res.YouTubeUrl = StripControlChars(links["youtube"]?["url"]?.ToString() ?? "").Trim();
            }

            string spEntityKey = links?["spotify"]?["entityUniqueId"]?.ToString() ?? "";
            if (!string.IsNullOrEmpty(spEntityKey))
            {
                int idx = spEntityKey.LastIndexOf("::", StringComparison.Ordinal);
                if (idx >= 0 && idx + 2 < spEntityKey.Length)
                {
                    string id = spEntityKey.Substring(idx + 2).Trim();
                    if (Regex.IsMatch(id, @"^[A-Za-z0-9]{22}$", RegexOptions.None, RegexTimeout))
                        res.SpotifyTrackId = id;
                }
            }
            if (string.IsNullOrEmpty(res.SpotifyTrackId) && !string.IsNullOrEmpty(res.SpotifyUrl))
            {
                ParsedMusicLink spParsed = ParseMusicInput(res.SpotifyUrl);
                if (spParsed.Provider == "spotify" && !string.IsNullOrEmpty(spParsed.TrackId))
                    res.SpotifyTrackId = spParsed.TrackId;
            }

            // 2. Fallback metadata (especially useful for Amazon Music / Tidal / Apple Music)
            string primaryKey = root["entityUniqueId"]?.ToString() ?? "";
            JObject entities = root["entitiesByUniqueId"] as JObject;
            JObject entity = null;
            if (entities != null)
            {
                if (!string.IsNullOrEmpty(primaryKey))
                    entity = entities[primaryKey] as JObject;
                if (entity == null && !string.IsNullOrEmpty(spEntityKey))
                    entity = entities[spEntityKey] as JObject;
            }
            if (entity != null)
            {
                res.Title = StripControlChars(entity["title"]?.ToString() ?? "").Trim();
                res.Artist = StripControlChars(entity["artistName"]?.ToString() ?? "").Trim();
                res.CoverUrl = SanitizeSafeHttpsUrl(entity["thumbnailUrl"]?.ToString() ?? "");
            }

            if (string.IsNullOrEmpty(res.SpotifyTrackId) &&
                string.IsNullOrEmpty(res.TidalUrl) &&
                string.IsNullOrEmpty(res.AppleMusicUrl) &&
                string.IsNullOrEmpty(res.AmazonMusicUrl) &&
                string.IsNullOrEmpty(res.YouTubeMusicUrl) &&
                string.IsNullOrEmpty(res.YouTubeUrl) &&
                string.IsNullOrEmpty(res.Title))
                return null;
            return res;
        }
        catch { return null; }
    }

    private OdesliLookupResult TryLookupOdesli(string originalUrl)
    {
        if (string.IsNullOrWhiteSpace(originalUrl)) return null;
        string cacheKey = originalUrl.Trim();
        lock (StateLock)
        {
            if (OdesliCache.TryGetValue(cacheKey, out OdesliLookupResult cached))
                return cached;
        }

        try
        {
            string url = "https://api.song.link/v1-alpha.1/links?url=" + Uri.EscapeDataString(cacheKey);
            string json = HttpSendBounded(
                url, "GET", new string[] { "api.song.link" }, null, null, null, "application/json",
                4000, MaxProviderJsonBytes, out int sc);
            if (sc >= 200 && sc < 300 && !string.IsNullOrWhiteSpace(json))
            {
                OdesliLookupResult parsed = ParseOdesliResponse(json);
                if (parsed != null)
                {
                    lock (StateLock)
                    {
                        if (OdesliCache.Count >= MaxOdesliCacheEntries)
                            OdesliCache.Clear();
                        OdesliCache[cacheKey] = parsed;
                    }
                    return parsed;
                }
            }
        }
        catch (Exception ex) { LogDebug("Odesli lookup error: " + ex.Message); }
        return null;
    }

    public static void NormalizeTrackForSearch(string rawArtist, string rawTitle, out string cleanArtist, out string cleanTitle)
    {
        string a = StripControlChars(rawArtist ?? "").Trim();
        string t = StripControlChars(rawTitle ?? "").Trim();

        a = ChannelSuffixNoiseRegex.Replace(a, "").Trim();
        t = TitleNoisePipeSuffixRegex.Replace(t, "").Trim();
        t = TitleNoiseParenRegex.Replace(t, " ").Trim();
        t = Regex.Replace(t, @"\s{2,}", " ", RegexOptions.None, RegexTimeout).Trim();

        // If title contains "Artist - Song", prefer that split over YouTube label/channel names (e.g. "STMPD RCRDS")
        Match m = ArtistTitleSplitRegex.Match(t);
        if (m.Success)
        {
            string left = m.Groups[1].Value.Trim();
            string right = m.Groups[2].Value.Trim();
            if (left.Length >= 2 && right.Length >= 2)
            {
                cleanArtist = left;
                cleanTitle = right;
                return;
            }
        }

        cleanArtist = a;
        cleanTitle = t;
    }

    private static HashSet<string> TokenizeForScore(string text)
    {
        HashSet<string> tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text)) return tokens;
        string cleaned = TitleNoiseParenRegex.Replace(text, " ");
        MatchCollection matches = Regex.Matches(cleaned.ToLowerInvariant(), @"[\p{L}\p{Nd}]+", RegexOptions.None, RegexTimeout);
        foreach (Match m in matches)
        {
            string tok = m.Value;
            if (tok.Length <= 1 && !char.IsDigit(tok[0])) continue;
            if (ScoringStopWords.Contains(tok)) continue;
            tokens.Add(tok);
        }
        return tokens;
    }

    private static double ComputeTokenOverlap(HashSet<string> expected, HashSet<string> actual)
    {
        if (expected == null || expected.Count == 0 || actual == null || actual.Count == 0)
            return 0.0;
        int hits = 0;
        foreach (string tok in expected)
        {
            if (actual.Contains(tok)) hits++;
        }
        double recall = (double)hits / expected.Count;
        double precision = (double)hits / actual.Count;
        return (recall * 0.70) + (precision * 0.30);
    }

    public static double ScoreSpotifyCandidate(
        string expectedArtist, string expectedTitle, string rawChannelArtist,
        int expectedDurationMs, MusicTrack candidate)
    {
        if (candidate == null || string.IsNullOrWhiteSpace(candidate.Title))
            return 0.0;

        HashSet<string> expTitleToks = TokenizeForScore(expectedTitle);
        HashSet<string> candTitleToks = TokenizeForScore(candidate.Title);
        double titleScore = ComputeTokenOverlap(expTitleToks, candTitleToks);

        HashSet<string> candArtistToks = TokenizeForScore(candidate.Artist);
        double artistScore = ComputeTokenOverlap(TokenizeForScore(expectedArtist), candArtistToks);
        if (!string.IsNullOrWhiteSpace(rawChannelArtist))
        {
            double chanScore = ComputeTokenOverlap(TokenizeForScore(rawChannelArtist), candArtistToks);
            if (chanScore > artistScore) artistScore = chanScore;
        }

        // Prevent false positives when the title itself does not match
        if (titleScore < 0.40)
            return Math.Min(0.35, titleScore * 0.75 + artistScore * 0.15);

        double durationScore = 0.0;
        double weightSum = 0.55 + (string.IsNullOrWhiteSpace(expectedArtist) ? 0.0 : 0.35);
        if (expectedDurationMs > 0 && candidate.DurationMs > 0)
        {
            int diffMs = Math.Abs(expectedDurationMs - candidate.DurationMs);
            if (diffMs <= 15000) durationScore = 1.0;
            else if (diffMs <= 45000) durationScore = 0.5;
            else durationScore = 0.0;
            weightSum += 0.10;
        }

        double raw = (titleScore * 0.55)
            + (string.IsNullOrWhiteSpace(expectedArtist) ? 0.0 : artistScore * 0.35)
            + (expectedDurationMs > 0 && candidate.DurationMs > 0 ? durationScore * 0.10 : 0.0);

        return weightSum > 0.0 ? Math.Min(1.0, raw / weightSum) : 0.0;
    }

    private MusicTrack SearchSpotifyTrackVerified(MusicTrack source, PluginSettings settings, out double bestScore)
    {
        bestScore = 0.0;
        if (source == null || string.IsNullOrWhiteSpace(source.Title)) return null;

        NormalizeTrackForSearch(source.Artist, source.Title, out string cleanArtist, out string cleanTitle);
        if (string.IsNullOrWhiteSpace(cleanTitle)) return null;

        string query = string.IsNullOrWhiteSpace(cleanArtist)
            ? cleanTitle
            : cleanArtist + " " + cleanTitle;

        List<MusicTrack> candidates = SearchSpotifyCandidates(query, settings, 5);
        if (candidates.Count == 0 && !string.IsNullOrWhiteSpace(cleanArtist))
            candidates = SearchSpotifyCandidates(cleanTitle, settings, 5);

        double threshold = string.Equals(NormalizeSpotifyMatchStrictness(settings.SpotifyMatchStrictness), "strict", StringComparison.Ordinal)
            ? 0.70
            : 0.55;

        MusicTrack best = null;
        foreach (MusicTrack cand in candidates)
        {
            double sc = ScoreSpotifyCandidate(cleanArtist, cleanTitle, source.Artist, source.DurationMs, cand);
            if (sc > bestScore)
            {
                bestScore = sc;
                best = cand;
            }
        }

        if (best != null && bestScore >= threshold)
            return best;

        LogDebug("Spotify verified search rejected best candidate '" +
            (best != null ? best.GetDisplayLabel() : "none") + "' (score=" +
            bestScore.ToString("0.00", CultureInfo.InvariantCulture) + " < " +
            threshold.ToString("0.00", CultureInfo.InvariantCulture) + ") for query '" + SanitizeLogText(query) + "'");
        return null;
    }

    public static string GetEffectiveTargetProvider(PluginSettings settings)
    {
        if (settings == null) return "";
        string mode = NormalizeTargetPlayerMode(settings.TargetPlayerMode);
        switch (mode)
        {
            case "spotify": return "spotify";
            case "tidal": return "tidal";
            case "apple_music": return "apple";
            case "amazon_music": return "amazon";
            case "youtube_music": return "youtube";
            case "smtc": return "";
            default:
                return (settings.SpotifyEnabled && settings.CrossResolveToSpotify) ? "spotify" : "";
        }
    }

    private string SearchDeezerCover(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return "";
        try
        {
            string url = "https://api.deezer.com/search?limit=1&q=" + Uri.EscapeDataString(query.Trim());
            string json = HttpSendBounded(
                url, "GET", new string[] { "api.deezer.com" }, null, null, null, "application/json",
                4000, MaxProviderJsonBytes, out int sc);
            if (sc < 200 || sc >= 300 || string.IsNullOrWhiteSpace(json)) return "";
            JArray data = JObject.Parse(json)["data"] as JArray;
            if (data == null || data.Count == 0) return "";
            string cover = data[0]?["album"]?["cover_big"]?.ToString() ?? "";
            if (string.IsNullOrEmpty(cover)) cover = data[0]?["album"]?["cover_medium"]?.ToString() ?? "";
            return SanitizeSafeHttpsUrl(cover);
        }
        catch (Exception ex) { LogDebug("Deezer cover error: " + ex.Message); }
        return "";
    }

    private string ResolveCoverFallback(string rawArtist, string rawTitle, PluginSettings settings)
    {
        NormalizeTrackForSearch(rawArtist, rawTitle, out string a, out string t);
        string query = string.IsNullOrWhiteSpace(a) ? t : (a + " " + t);
        string rawQuery = ((rawArtist ?? "") + " " + (rawTitle ?? "")).Trim();
        if (string.IsNullOrWhiteSpace(query)) query = rawQuery;

        MusicTrack it = SearchItunesTrack(query);
        if (it != null && !string.IsNullOrEmpty(it.CoverUrl)) return it.CoverUrl;

        string dz = SearchDeezerCover(query);
        if (!string.IsNullOrEmpty(dz)) return dz;

        if (!string.Equals(query, rawQuery, StringComparison.OrdinalIgnoreCase))
        {
            it = SearchItunesTrack(rawQuery);
            if (it != null && !string.IsNullOrEmpty(it.CoverUrl)) return it.CoverUrl;
        }

        if (settings != null && settings.SpotifyEnabled)
        {
            MusicTrack sp = SearchSpotifyTrack(query, settings);
            if (sp != null && !string.IsNullOrEmpty(sp.CoverUrl)) return sp.CoverUrl;
        }
        return "";
    }

    private MusicTrack SearchItunesTrack(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        try
        {
            string url = "https://itunes.apple.com/search?term=" + Uri.EscapeDataString(query.Trim()) + "&media=music&entity=song&limit=5";
            string json = HttpSendBounded(
                url, "GET", new string[] { "itunes.apple.com" }, null, null, null, "application/json",
                4000, MaxProviderJsonBytes, out int sc);
            if (sc < 200 || sc >= 300 || string.IsNullOrWhiteSpace(json))
                return null;

            JObject root = JObject.Parse(json);
            JArray results = root["results"] as JArray;
            if (results == null || results.Count == 0) return null;

            JObject first = results[0] as JObject;
            if (first == null) return null;

            string trackId = first["trackId"]?.ToString() ?? "";
            string trackUrl = StripControlChars(first["trackViewUrl"]?.ToString() ?? "").Trim();
            string title = StripControlChars(first["trackName"]?.ToString() ?? "").Trim();
            string artist = StripControlChars(first["artistName"]?.ToString() ?? "").Trim();
            string album = StripControlChars(first["collectionName"]?.ToString() ?? "").Trim();
            string cover = SanitizeSafeHttpsUrl(first["artworkUrl100"]?.ToString() ?? "");
            if (!string.IsNullOrEmpty(cover))
                cover = cover.Replace("100x100bb", "300x300bb");
            int durationMs = (int?)first["trackTimeMillis"] ?? 0;

            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(trackUrl))
                return null;

            return new MusicTrack
            {
                TrackId = trackId,
                Provider = "apple",
                Title = title,
                Artist = artist,
                Album = album,
                DurationMs = durationMs,
                CoverUrl = cover,
                Uri = trackUrl,
                ExternalUrl = trackUrl
            };
        }
        catch (Exception ex) { LogDebug("iTunes search error: " + ex.Message); }
        return null;
    }

    private MusicTrack BuildTrackFromOdesliTarget(
        OdesliLookupResult odesli, string targetProvider, string sourceProvider,
        MusicTrack fallbackMeta, PluginSettings settings)
    {
        if (odesli == null || string.IsNullOrEmpty(targetProvider)) return null;

        if (targetProvider == "spotify" && !string.IsNullOrEmpty(odesli.SpotifyTrackId))
        {
            MusicTrack exactSp = GetSpotifyTrackById(odesli.SpotifyTrackId, settings);
            if (exactSp != null)
            {
                exactSp.SourceProvider = sourceProvider ?? "";
                return exactSp;
            }
        }

        string targetUrl = odesli.GetUrlForProvider(targetProvider);
        if (string.IsNullOrEmpty(targetUrl)) return null;

        ParsedMusicLink targetParsed = ParseMusicInput(targetUrl);
        string title = !string.IsNullOrWhiteSpace(odesli.Title) ? odesli.Title : (fallbackMeta != null ? fallbackMeta.Title : "");
        string artist = !string.IsNullOrWhiteSpace(odesli.Artist) ? odesli.Artist : (fallbackMeta != null ? fallbackMeta.Artist : "");
        string cover = !string.IsNullOrWhiteSpace(odesli.CoverUrl) ? odesli.CoverUrl : (fallbackMeta != null ? fallbackMeta.CoverUrl : "");
        int durationMs = fallbackMeta != null ? fallbackMeta.DurationMs : 0;

        if (targetProvider == "tidal")
        {
            string tid = targetParsed.TrackId ?? "";
            MusicTrack t = !string.IsNullOrEmpty(tid) ? GetTidalTrackById(tid, settings) : null;
            if (t == null)
            {
                t = new MusicTrack
                {
                    TrackId = tid,
                    Provider = "tidal",
                    Title = !string.IsNullOrWhiteSpace(title) ? title : ("Tidal Track #" + tid),
                    Artist = !string.IsNullOrWhiteSpace(artist) ? artist : "Tidal",
                    DurationMs = durationMs,
                    CoverUrl = cover ?? "",
                    Uri = !string.IsNullOrEmpty(tid) ? ("tidal://track/" + tid) : targetUrl,
                    ExternalUrl = targetUrl
                };
            }
            t.SourceProvider = sourceProvider ?? "";
            return t;
        }

        if (targetProvider == "apple")
        {
            string aid = targetParsed.TrackId ?? "";
            MusicTrack a = !string.IsNullOrEmpty(aid) ? GetAppleMusicTrackById(aid, targetUrl) : null;
            if (a == null)
            {
                a = new MusicTrack
                {
                    TrackId = aid,
                    Provider = "apple",
                    Title = !string.IsNullOrWhiteSpace(title) ? title : ("Apple Music Track #" + aid),
                    Artist = !string.IsNullOrWhiteSpace(artist) ? artist : "Apple Music",
                    DurationMs = durationMs,
                    CoverUrl = cover ?? "",
                    Uri = targetUrl,
                    ExternalUrl = targetUrl
                };
            }
            a.SourceProvider = sourceProvider ?? "";
            return a;
        }

        if (targetProvider == "amazon")
        {
            return new MusicTrack
            {
                TrackId = targetParsed.TrackId ?? "",
                Provider = "amazon",
                SourceProvider = sourceProvider ?? "",
                Title = !string.IsNullOrWhiteSpace(title) ? title : "Amazon Music Track",
                Artist = !string.IsNullOrWhiteSpace(artist) ? artist : "Amazon Music",
                DurationMs = durationMs,
                CoverUrl = cover ?? "",
                Uri = targetUrl,
                ExternalUrl = targetUrl
            };
        }

        if (targetProvider == "youtube")
        {
            string yid = targetParsed.TrackId ?? "";
            MusicTrack y = !string.IsNullOrEmpty(yid) ? GetYouTubeTrackById(yid, settings) : null;
            if (y == null)
            {
                y = new MusicTrack
                {
                    TrackId = yid,
                    Provider = "youtube",
                    Title = !string.IsNullOrWhiteSpace(title) ? title : ("YouTube Track (" + yid + ")"),
                    Artist = !string.IsNullOrWhiteSpace(artist) ? artist : "YouTube Music",
                    DurationMs = durationMs,
                    CoverUrl = cover ?? "",
                    Uri = targetUrl,
                    ExternalUrl = targetUrl
                };
            }
            else
            {
                y.ExternalUrl = targetUrl;
                y.Uri = targetUrl;
            }
            y.SourceProvider = sourceProvider ?? "";
            return y;
        }

        return null;
    }

    // --- UNIVERSAL RESOLVER & CROSS-RESOLUTION ---
    private MusicTrack ResolveMusicTrack(string rawInput, PluginSettings settings, out bool rejectedUnresolvedTarget)
    {
        rejectedUnresolvedTarget = false;
        ParsedMusicLink parsed = ParseMusicInput(rawInput);
        LogDebug("ResolveMusicTrack input='" + SanitizeLogText(rawInput ?? "") + "' (len=" + (rawInput != null ? rawInput.Length : 0) +
            ") -> provider=" + (parsed.Provider ?? "") + ", trackId=" + (parsed.TrackId ?? "") +
            (string.IsNullOrEmpty(parsed.RejectReason) ? "" : ", rejectReason=" + SanitizeLogText(parsed.RejectReason)));
        if (parsed.Provider == "invalid")
        {
            LogDebug("Rejected untrusted or unsupported music URL. reason=" + SanitizeLogText(parsed.RejectReason ?? "unknown"));
            return null;
        }
        if (string.IsNullOrEmpty(parsed.Query) && string.IsNullOrEmpty(parsed.TrackId))
            return null;

        string targetProvider = GetEffectiveTargetProvider(settings);
        bool isLinkProvider = parsed.Provider == "spotify" || parsed.Provider == "youtube" ||
                              parsed.Provider == "tidal" || parsed.Provider == "apple" || parsed.Provider == "amazon";
        OdesliLookupResult odesli = null;

        // Stage 1: Songlink / Odesli exact 1:1 platform mapping to configured target player
        if (isLinkProvider &&
            !string.IsNullOrEmpty(targetProvider) &&
            parsed.Provider != targetProvider &&
            settings.UseOdesliCrossResolve &&
            !string.IsNullOrEmpty(parsed.OriginalUrl))
        {
            odesli = TryLookupOdesli(parsed.OriginalUrl);
            MusicTrack mapped = BuildTrackFromOdesliTarget(odesli, targetProvider, parsed.Provider, null, settings);
            if (mapped != null)
            {
                LogDebug("Odesli exact cross-resolve [" + parsed.Provider + " -> " + targetProvider + "] track " + mapped.TrackId);
                return mapped;
            }
        }

        MusicTrack resolved = null;
        if (parsed.Provider == "spotify" && settings.SpotifyEnabled)
        {
            resolved = GetSpotifyTrackById(parsed.TrackId, settings);
            if (resolved == null)
            {
                resolved = new MusicTrack
                {
                    TrackId = parsed.TrackId,
                    Provider = "spotify",
                    Title = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Title)) ? odesli.Title : ("Spotify Track (" + parsed.TrackId + ")"),
                    Artist = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Artist)) ? odesli.Artist : "Spotify",
                    CoverUrl = odesli != null ? (odesli.CoverUrl ?? "") : "",
                    Uri = "spotify:track:" + parsed.TrackId,
                    ExternalUrl = parsed.OriginalUrl
                };
            }
        }
        else if (parsed.Provider == "tidal" && settings.TidalEnabled)
        {
            resolved = GetTidalTrackById(parsed.TrackId, settings);
            if (resolved == null)
            {
                resolved = new MusicTrack
                {
                    TrackId = parsed.TrackId,
                    Provider = "tidal",
                    Title = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Title)) ? odesli.Title : ("Tidal Track #" + parsed.TrackId),
                    Artist = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Artist)) ? odesli.Artist : "Tidal",
                    CoverUrl = odesli != null ? (odesli.CoverUrl ?? "") : "",
                    Uri = "tidal://track/" + parsed.TrackId,
                    ExternalUrl = parsed.OriginalUrl
                };
            }
        }
        else if (parsed.Provider == "youtube" && settings.YouTubeEnabled)
        {
            resolved = GetYouTubeTrackById(parsed.TrackId, settings);
        }
        else if (parsed.Provider == "amazon" && settings.AmazonMusicEnabled)
        {
            if (odesli == null && settings.UseOdesliCrossResolve && !string.IsNullOrEmpty(parsed.OriginalUrl))
                odesli = TryLookupOdesli(parsed.OriginalUrl);

            resolved = new MusicTrack
            {
                TrackId = parsed.TrackId,
                Provider = "amazon",
                Title = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Title)) ? odesli.Title : ("Amazon Music Track (" + parsed.TrackId + ")"),
                Artist = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Artist)) ? odesli.Artist : "Amazon Music",
                CoverUrl = odesli != null ? (odesli.CoverUrl ?? "") : "",
                Uri = parsed.OriginalUrl,
                ExternalUrl = parsed.OriginalUrl
            };
        }
        else if (parsed.Provider == "apple" && settings.AppleMusicEnabled)
        {
            resolved = GetAppleMusicTrackById(parsed.TrackId, parsed.OriginalUrl);
            if (resolved == null)
            {
                resolved = new MusicTrack
                {
                    TrackId = parsed.TrackId,
                    Provider = "apple",
                    Title = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Title)) ? odesli.Title : ("Apple Music Track #" + parsed.TrackId),
                    Artist = (odesli != null && !string.IsNullOrWhiteSpace(odesli.Artist)) ? odesli.Artist : "Apple Music",
                    CoverUrl = odesli != null ? (odesli.CoverUrl ?? "") : "",
                    Uri = parsed.OriginalUrl,
                    ExternalUrl = parsed.OriginalUrl
                };
            }
        }
        else
        {
            // Plain text search: Spotify first if target is spotify/auto, otherwise key-free iTunes Search API + Odesli
            if ((targetProvider == "spotify" || string.IsNullOrEmpty(targetProvider)) && settings.SpotifyEnabled)
                resolved = SearchSpotifyTrack(parsed.Query, settings);
            if (resolved == null && targetProvider == "youtube" && settings.YouTubeEnabled)
                resolved = SearchYouTubeTrack(parsed.Query, settings);
            if (resolved == null)
                resolved = SearchItunesTrack(parsed.Query);
            if (resolved == null && settings.YouTubeEnabled)
                resolved = SearchYouTubeTrack(parsed.Query, settings);

            // If text search found an Apple/YouTube track and target is another provider, translate via Odesli
            if (resolved != null &&
                !string.IsNullOrEmpty(targetProvider) &&
                resolved.Provider != targetProvider &&
                settings.UseOdesliCrossResolve &&
                !string.IsNullOrEmpty(resolved.ExternalUrl))
            {
                OdesliLookupResult textOdesli = TryLookupOdesli(resolved.ExternalUrl);
                MusicTrack mapped = BuildTrackFromOdesliTarget(textOdesli, targetProvider, resolved.Provider, resolved, settings);
                if (mapped != null)
                {
                    LogDebug("Text search -> Odesli cross-resolve [" + resolved.Provider + " -> " + targetProvider + "] '" + mapped.GetDisplayLabel() + "'");
                    return mapped;
                }
            }
        }

        // Stage 2 + 3: Verified Spotify Cross-Resolution (Normalized Title/Artist + Top-5 Confidence Scoring)
        if (resolved != null &&
            targetProvider == "spotify" &&
            resolved.Provider != "spotify" &&
            settings.SpotifyEnabled)
        {
            bool isPlaceholder = string.IsNullOrWhiteSpace(resolved.Title) ||
                resolved.Title.StartsWith("Tidal Track #", StringComparison.Ordinal) ||
                resolved.Title.StartsWith("Amazon Music Track", StringComparison.Ordinal) ||
                resolved.Title.StartsWith("Apple Music Track #", StringComparison.Ordinal);

            if (!isPlaceholder)
            {
                MusicTrack spMatch = SearchSpotifyTrackVerified(resolved, settings, out double score);
                if (spMatch != null)
                {
                    spMatch.SourceProvider = resolved.Provider;
                    LogDebug("Verified cross-resolve [" + resolved.Provider + " -> spotify] '" +
                        resolved.GetDisplayLabel() + "' -> '" + spMatch.GetDisplayLabel() +
                        "' (score=" + score.ToString("0.00", CultureInfo.InvariantCulture) + ")");
                    return spMatch;
                }
            }
        }

        // Uniform rejection for any configured target provider when cross-resolve failed
        if (resolved != null &&
            !string.IsNullOrEmpty(targetProvider) &&
            resolved.Provider != targetProvider &&
            settings.RejectUnresolvedSpotifyFallback)
        {
            rejectedUnresolvedTarget = true;
            LogDebug("Rejected unresolved cross-provider track '" + resolved.GetDisplayLabel() + "' for target '" + targetProvider + "' (RejectUnresolvedSpotifyFallback=true).");
            return null;
        }

        return resolved;
    }

    // =========================================================================
    // 10. PERSISTENT WINDOWS SMTC BRIDGE (UNIVERSAL DESKTOP/BROWSER DETECTION)
    // =========================================================================
    private string GetSmtcBridgeScriptPath()
    {
        return Path.Combine(GetDataDirectory(), SmtcBridgeScriptFileName);
    }

    private void WriteSmtcBridgeScript()
    {
        string script = @"# sbot_music persistent Windows SMTC Bridge (WinRT)
$ErrorActionPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Add-Type -AssemblyName System.Runtime.WindowsRuntime | Out-Null

$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
})[0]

function Await-WinRT($winRtTask, $resultType) {
    if ($null -eq $winRtTask) { return $null }
    $netTask = $asTaskGeneric.MakeGenericMethod($resultType).Invoke($null, @($winRtTask))
    if ($netTask.Wait(3000)) { return $netTask.Result }
    return $null
}

[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType = WindowsRuntime] | Out-Null
[Windows.Media.Control.GlobalSystemMediaTransportControlsSession, Windows.Media.Control, ContentType = WindowsRuntime] | Out-Null
[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties, Windows.Media.Control, ContentType = WindowsRuntime] | Out-Null
[Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType = WindowsRuntime] | Out-Null
[Windows.Storage.Streams.IRandomAccessStreamWithContentType, Windows.Storage.Streams, ContentType = WindowsRuntime] | Out-Null
[Windows.Storage.Streams.IInputStream, Windows.Storage.Streams, ContentType = WindowsRuntime] | Out-Null

$mgr = Await-WinRT ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager])
if ($null -eq $mgr) { exit 1 }

# Non-blocking stdin reader via dedicated background runspace (Console.In.ReadLineAsync blocks synchronously in PS 5.1!)
$cmdQueue = New-Object 'System.Collections.Concurrent.ConcurrentQueue[string]'
$stdinClosed = [ref]$false
$rs = [System.Management.Automation.Runspaces.RunspaceFactory]::CreateRunspace()
$rs.Open()
$psReader = [PowerShell]::Create()
$psReader.Runspace = $rs
[void]$psReader.AddScript({
    param($q)
    try {
        while ($true) {
            $line = [Console]::In.ReadLine()
            if ($null -eq $line) { $q.Enqueue('__EOF__'); break }
            $q.Enqueue($line)
        }
    } catch { $q.Enqueue('__EOF__') }
}).AddArgument($cmdQueue)
$null = $psReader.BeginInvoke()

$lastCoverKey = ''
$lastCoverB64 = ''
$lastEmitSig = ''
$lastEmitPosMs = 0
$lastEmitSw = [System.Diagnostics.Stopwatch]::StartNew()
$loopSw = [System.Diagnostics.Stopwatch]::StartNew()
$running = $true

while ($running) {
    $loopSw.Restart()
    $cmd = $null
    while ($cmdQueue.TryDequeue([ref]$cmd)) {
        if ($cmd -eq '__EOF__') { $running = $false; break }
        $cmdTrim = $cmd.Trim().ToUpperInvariant()
        if ($cmdTrim -eq 'QUIT') { $running = $false; break }
        $sCmd = $mgr.GetCurrentSession()
        if ($null -ne $sCmd) {
            if ($cmdTrim -eq 'PLAY')   { $sCmd.TryPlayAsync() | Out-Null }
            elseif ($cmdTrim -eq 'PAUSE')  { $sCmd.TryPauseAsync() | Out-Null }
            elseif ($cmdTrim -eq 'TOGGLE') { $sCmd.TryTogglePlayPauseAsync() | Out-Null }
            elseif ($cmdTrim -eq 'NEXT')   { $sCmd.TrySkipNextAsync() | Out-Null }
            elseif ($cmdTrim -eq 'PREV')   { $sCmd.TrySkipPreviousAsync() | Out-Null }
        }
    }
    if (-not $running) { break }

    $session = $mgr.GetCurrentSession()
    if ($null -ne $session) {
        $props = Await-WinRT ($session.TryGetMediaPropertiesAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
        $pb = $session.GetPlaybackInfo()
        $tl = $session.GetTimelineProperties()
        $appId = [string]$session.SourceAppUserModelId
        $title = if ($null -ne $props) { [string]$props.Title } else { '' }
        $artist = if ($null -ne $props) { [string]$props.Artist } else { '' }
        $album = if ($null -ne $props) { [string]$props.AlbumTitle } else { '' }
        $isPlaying = ($null -ne $pb -and [string]$pb.PlaybackStatus -eq 'Playing')
        $durMs = if ($null -ne $tl) { [int]$tl.EndTime.TotalMilliseconds } else { 0 }
        $posMs = 0
        if ($null -ne $tl) {
            $basePos = $tl.Position.TotalMilliseconds
            if ($isPlaying -and $tl.LastUpdatedTime.Year -gt 2000) {
                $elapsed = ([DateTimeOffset]::UtcNow - $tl.LastUpdatedTime).TotalMilliseconds
                if ($elapsed -gt 0 -and $elapsed -lt 86400000) { $basePos += $elapsed }
            }
            if ($durMs -gt 0 -and $basePos -gt $durMs) { $basePos = $durMs }
            if ($basePos -lt 0) { $basePos = 0 }
            $posMs = [int]$basePos
        }

        $coverKey = $appId + '|' + $title + '|' + $artist
        if ($coverKey -ne $lastCoverKey -or [string]::IsNullOrEmpty($lastCoverB64)) {
            if ($coverKey -ne $lastCoverKey) {
                $lastCoverKey = $coverKey
                $lastCoverB64 = ''
            }
            if ($null -ne $props -and $null -ne $props.Thumbnail) {
                try {
                    $stream = Await-WinRT ($props.Thumbnail.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
                    if ($null -ne $stream -and $stream.Size -gt 0 -and $stream.Size -lt 1048576) {
                        $netStream = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead([Windows.Storage.Streams.IInputStream]$stream)
                        $ms = New-Object System.IO.MemoryStream
                        $netStream.CopyTo($ms)
                        $bytes = $ms.ToArray()
                        if ($bytes.Length -gt 0) {
                            $mime = [string]$stream.ContentType
                            if ([string]::IsNullOrWhiteSpace($mime) -or -not ($mime -match '^image/(png|jpeg|jpg|webp|gif|bmp)$')) {
                                if ($bytes.Length -ge 4 -and $bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50 -and $bytes[2] -eq 0x4E -and $bytes[3] -eq 0x47) { $mime = 'image/png' }
                                elseif ($bytes.Length -ge 2 -and $bytes[0] -eq 0x42 -and $bytes[1] -eq 0x4D) { $mime = 'image/bmp' }
                                elseif ($bytes.Length -ge 4 -and $bytes[0] -eq 0x47 -and $bytes[1] -eq 0x49 -and $bytes[2] -eq 0x46) { $mime = 'image/gif' }
                                else { $mime = 'image/jpeg' }
                            }
                            $lastCoverB64 = 'data:' + $mime + ';base64,' + [Convert]::ToBase64String($bytes)
                        }
                        $ms.Dispose()
                        $netStream.Dispose()
                        $stream.Dispose()
                    }
                } catch { [Console]::Error.WriteLine('thumbnail error: ' + $_.Exception.Message) }
            } else {
                [Console]::Error.WriteLine('no thumbnail from SMTC session (' + $appId + ')')
            }
        }

        $sig = $coverKey + '|' + $isPlaying + '|' + $durMs + '|' + $lastCoverB64.Length
        $expectedPos = if ($isPlaying) { $lastEmitPosMs + [int]$lastEmitSw.ElapsedMilliseconds } else { $lastEmitPosMs }
        $posDrift = [Math]::Abs($posMs - $expectedPos)
        $shouldEmit = ($sig -ne $lastEmitSig) -or ($posDrift -gt 2500) -or ($lastEmitSw.ElapsedMilliseconds -ge 10000)

        if ($shouldEmit) {

            $payload = @{
                hasTrack = (-not [string]::IsNullOrWhiteSpace($title))
                isPlaying = $isPlaying
                title = $title
                artist = $artist
                album = $album
                sourceAppId = $appId
                positionMs = $posMs
                durationMs = $durMs
                coverDataUri = $lastCoverB64
            }
            [Console]::Out.WriteLine(($payload | ConvertTo-Json -Compress))
            [Console]::Out.Flush()
            $lastEmitSig = $sig
            $lastEmitPosMs = $posMs
            $lastEmitSw.Restart()
        }
    } else {
        if ($lastEmitSig -ne 'NONE' -or $lastEmitSw.ElapsedMilliseconds -ge 10000) {
            [Console]::Out.WriteLine('{""hasTrack"":false,""isPlaying"":false}')
            [Console]::Out.Flush()
            $lastEmitSig = 'NONE'
            $lastEmitPosMs = 0
            $lastEmitSw.Restart()
        }
    }
    $sleepMs = [Math]::Max(50, 1000 - [int]$loopSw.ElapsedMilliseconds)
    Start-Sleep -Milliseconds $sleepMs
}
[Environment]::Exit(0)
";
        Directory.CreateDirectory(GetDataDirectory());
        string path = GetSmtcBridgeScriptPath();
        File.WriteAllText(path, script, new UTF8Encoding(false));
    }

    private static string DetectProviderFromAppId(string appId)
    {
        string s = (appId ?? "").ToLowerInvariant();
        if (s.IndexOf("spotify", StringComparison.Ordinal) >= 0) return "spotify";
        if (s.IndexOf("tidal", StringComparison.Ordinal) >= 0) return "tidal";
        if (s.IndexOf("amazon", StringComparison.Ordinal) >= 0) return "amazon";
        if (s.IndexOf("apple", StringComparison.Ordinal) >= 0 || s.IndexOf("itunes", StringComparison.Ordinal) >= 0) return "apple";
        if (s.IndexOf("youtube", StringComparison.Ordinal) >= 0 || s.IndexOf("ytmusic", StringComparison.Ordinal) >= 0) return "youtube";
        return "smtc";
    }

    private static bool MatchesSmtcAppFilter(string appId, string filterCsv)
    {
        if (string.IsNullOrWhiteSpace(filterCsv)) return true;
        if (string.IsNullOrWhiteSpace(appId)) return false;
        string[] parts = filterCsv.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string token = parts[i].Trim();
            if (token.Length > 0 && appId.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    private void EnsureSmtcBridgeRunning(PluginSettings settings)
    {
        if (settings == null || !settings.SmtcEnabled)
        {
            StopSmtcBridge();
            return;
        }

        lock (SmtcLock)
        {
            if (SmtcBridgeRunning && SmtcBridgeProcess != null && !SmtcBridgeProcess.HasExited)
                return;
            if (IsDisposing || (GetUtcNow() - LastSmtcStartUtc).TotalSeconds < 30)
                return;
            LastSmtcStartUtc = GetUtcNow();
            if (SmtcBridgeProcess != null)
            {
                SmtcBridgeStdin = null;
                try { SmtcBridgeProcess.Dispose(); } catch { }
                SmtcBridgeProcess = null;
            }

            try
            {
                WriteSmtcBridgeScript();
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + GetSmtcBridgeScriptPath() + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                proc.OutputDataReceived += delegate (object sender, DataReceivedEventArgs e)
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                        ProcessSmtcJsonLine(e.Data);
                };
                proc.ErrorDataReceived += delegate (object sender, DataReceivedEventArgs e)
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                    {
                        string errLine = SanitizeLogText(e.Data);
                        lock (SmtcLock) { SmtcBridgeLastError = errLine; }
                        LogDebug("SMTC bridge stderr: " + errLine);
                    }
                };
                proc.Exited += delegate
                {
                    lock (SmtcLock)
                    {
                        SmtcBridgeRunning = false;
                    }
                };

                if (proc.Start())
                {
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();
                    SmtcBridgeProcess = proc;
                    SmtcBridgeStdin = proc.StandardInput;
                    SmtcBridgeRunning = true;
                    SmtcBridgeLastError = "";
                    LogDebug("Started persistent Windows SMTC bridge (PID " + proc.Id + ").");
                }
            }
            catch (Exception ex)
            {
                SmtcBridgeRunning = false;
                SmtcBridgeLastError = SanitizeLogText(ex.Message);
                LogDebug("Failed to start SMTC bridge: " + SmtcBridgeLastError);
            }
        }
    }

    private void StopSmtcBridge()
    {
        lock (SmtcLock)
        {
            try
            {
                if (SmtcBridgeStdin != null)
                {
                    try { SmtcBridgeStdin.WriteLine("QUIT"); SmtcBridgeStdin.Flush(); } catch { }
                    SmtcBridgeStdin = null;
                }
                if (SmtcBridgeProcess != null)
                {
                    if (!SmtcBridgeProcess.HasExited)
                    {
                        try { SmtcBridgeProcess.Kill(); } catch { }
                    }
                    SmtcBridgeProcess.Dispose();
                    SmtcBridgeProcess = null;
                }
            }
            catch { }
            SmtcBridgeRunning = false;
        }
    }

    private bool SendSmtcCommand(string command)
    {
        lock (SmtcLock)
        {
            try
            {
                if (SmtcBridgeRunning && SmtcBridgeStdin != null && SmtcBridgeProcess != null && !SmtcBridgeProcess.HasExited)
                {
                    SmtcBridgeStdin.WriteLine(command);
                    SmtcBridgeStdin.Flush();
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogDebug("SendSmtcCommand error: " + ex.Message);
            }
            return false;
        }
    }

    private void ProcessSmtcJsonLine(string line)
    {
        try
        {
            JObject obj = JObject.Parse(line);
            bool hasTrack = obj["hasTrack"] != null && obj["hasTrack"].Value<bool>();
            string appId = obj["sourceAppId"]?.ToString() ?? "";
            PluginSettings settings = LoadSettings();
            if (hasTrack && !MatchesSmtcAppFilter(appId, settings.SmtcAppFilterCsv))
                return;

            var st = new NowPlayingState
            {
                HasTrack = hasTrack,
                IsPlaying = obj["isPlaying"] != null && obj["isPlaying"].Value<bool>(),
                Title = obj["title"]?.ToString() ?? "",
                Artist = obj["artist"]?.ToString() ?? "",
                Album = obj["album"]?.ToString() ?? "",
                SourceAppId = appId,
                Provider = DetectProviderFromAppId(appId),
                TrackId = "",
                CoverUrl = "",
                CoverDataUri = SanitizeSafeCoverDataUri(obj["coverDataUri"]?.ToString() ?? ""),
                PositionMs = obj["positionMs"] != null ? obj["positionMs"].Value<int>() : 0,
                DurationMs = obj["durationMs"] != null ? obj["durationMs"].Value<int>() : 0,
                UpdatedAtUtc = GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
            };

            bool changed = false;
            lock (StateLock)
            {
                if (LatestSmtcState == null ||
                    LatestSmtcState.HasTrack != st.HasTrack ||
                    LatestSmtcState.IsPlaying != st.IsPlaying ||
                    !string.Equals(LatestSmtcState.Title, st.Title, StringComparison.Ordinal))
                    changed = true;
                LatestSmtcState = st;
                LastSmtcUpdateUtc = GetUtcNow();
            }
            if (changed)
            {
                LogDebug("SMTC state: hasTrack=" + st.HasTrack + ", playing=" + st.IsPlaying +
                    ", app=" + SanitizeLogText(st.SourceAppId) + ", track=" + SanitizeLogText(st.Artist + " - " + st.Title));
            }
        }
        catch { }
    }

    private bool TriggerPlayerSkip(PluginSettings settings)
    {
        if (settings.TargetPlayerMode == "spotify" || (settings.TargetPlayerMode == "auto" && settings.SpotifyEnabled))
        {
            if (SpotifyPlaybackCommand("next", "POST", settings))
                return true;
        }
        if (settings.SmtcEnabled)
        {
            EnsureSmtcBridgeRunning(settings);
            if (SendSmtcCommand("NEXT"))
                return true;
        }
        return false;
    }

    private bool TriggerPlayerPlayPause(bool play, PluginSettings settings)
    {
        if (settings.TargetPlayerMode == "spotify" || (settings.TargetPlayerMode == "auto" && settings.SpotifyEnabled))
        {
            if (SpotifyPlaybackCommand(play ? "play" : "pause", "PUT", settings))
                return true;
        }
        if (settings.SmtcEnabled)
        {
            EnsureSmtcBridgeRunning(settings);
            if (SendSmtcCommand(play ? "PLAY" : "PAUSE"))
                return true;
        }
        return false;
    }

    public static string BuildTrackLaunchUri(MusicTrack track, string launchMode)
    {
        if (track == null) return "";
        string mode = NormalizeDeepLinkLaunchMode(launchMode);
        string ext = (track.ExternalUrl ?? "").Trim();
        string uri = (track.Uri ?? "").Trim();
        string provider = (track.Provider ?? "").Trim().ToLowerInvariant();

        if (mode == "web")
        {
            if (ext.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return ext;
            if (provider == "tidal" && !string.IsNullOrEmpty(track.TrackId))
                return "https://listen.tidal.com/track/" + track.TrackId;
            if (provider == "spotify" && !string.IsNullOrEmpty(track.TrackId))
                return "https://open.spotify.com/track/" + track.TrackId;
            return uri;
        }

        // "app" mode (Desktop-App Deep-Link with https fallback)
        if (provider == "tidal" && !string.IsNullOrEmpty(track.TrackId))
            return "tidal://track/" + track.TrackId;
        if (provider == "apple" && ext.StartsWith("https://music.apple.com/", StringComparison.OrdinalIgnoreCase))
            return "music://" + ext.Substring("https://".Length);
        if (provider == "spotify" && !string.IsNullOrEmpty(track.TrackId))
            return "spotify:track:" + track.TrackId;

        return !string.IsNullOrEmpty(uri) ? uri : ext;
    }

    private bool TryDispatchQueueEntryToPlayer(QueueEntry entry, PluginSettings settings)
    {
        if (entry == null || entry.Track == null) return false;

        if (entry.Track.Provider == "spotify" && !string.IsNullOrEmpty(entry.Track.Uri) && settings.SpotifyEnabled)
        {
            if (SpotifyAddToQueue(entry.Track.Uri, settings))
            {
                entry.DispatchedToPlayer = true;
                return true;
            }
        }

        string launchCandidate = BuildTrackLaunchUri(entry.Track, settings.DeepLinkLaunchMode);
        if (settings.OpenDeepLinkOnSmtcAdvance && !string.IsNullOrEmpty(launchCandidate))
        {
            if (TryNormalizeSafePlaybackDeepLink(launchCandidate, out string safeUri))
            {
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = safeUri, UseShellExecute = true });
                    entry.DispatchedToPlayer = true;

                    if (settings.SmtcAutoPlayAfterDeepLink && settings.SmtcEnabled)
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            try
                            {
                                Thread.Sleep(1500);
                                bool playing = false;
                                lock (StateLock)
                                {
                                    playing = LatestSmtcState != null && LatestSmtcState.IsPlaying;
                                }
                                if (!playing)
                                {
                                    EnsureSmtcBridgeRunning(settings);
                                    SendSmtcCommand("PLAY");
                                }
                            }
                            catch { }
                        });
                    }
                    return true;
                }
                catch { }
            }
            else
            {
                CPH.LogWarn($"{LogTag} Blocked unsafe playback deep-link.");
            }
        }
        return false;
    }

    // =========================================================================
    // 11. PUBLIC STREAMER.BOT ACTION ENTRY POINTS & WEBSOCKET BROADCASTS
    // =========================================================================
    private void BroadcastMusicState(string eventName, NowPlayingState np, PluginSettings settings)
    {
        try
        {
            List<object> upNextList = new List<object>();
            int qCount = 0;
            lock (StateLock)
            {
                if (!QueueLoaded) LoadQueue();
                qCount = QueueItems.Count;
                int limit = Math.Min(3, QueueItems.Count);
                for (int i = 0; i < limit; i++)
                {
                    QueueEntry e = QueueItems[i];
                    if (e == null || e.Track == null) continue;
                    upNextList.Add(new
                    {
                        entryId = e.EntryId,
                        title = e.Track.Title ?? "",
                        artist = e.Track.Artist ?? "",
                        provider = e.Track.Provider ?? "smtc",
                        durationMs = e.Track.DurationMs,
                        requestedBy = e.RequestedBy ?? ""
                    });
                }
            }

            var stateObj = new
            {
                eventName = eventName,
                hasTrack = np != null && np.HasTrack,
                isPlaying = np != null && np.IsPlaying,
                title = np != null ? (np.Title ?? "") : "",
                artist = np != null ? (np.Artist ?? "") : "",
                album = np != null ? (np.Album ?? "") : "",
                provider = np != null ? (np.Provider ?? "smtc") : "smtc",
                sourceAppId = np != null ? (np.SourceAppId ?? "") : "",
                trackId = np != null ? (np.TrackId ?? "") : "",
                coverUrl = np != null ? (!string.IsNullOrEmpty(np.CoverUrl) ? np.CoverUrl : (np.CoverDataUri ?? "")) : "",
                positionMs = np != null ? np.PositionMs : 0,
                durationMs = np != null ? np.DurationMs : 0,
                requestedBy = np != null ? (np.RequestedBy ?? "") : "",
                queueEnabled = settings != null && settings.QueueEnabled,
                queueCount = qCount,
                upNext = upNextList,
                updatedAtUtc = GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
            };

            // Skip redundant MUSIC_STATE broadcasts; send heartbeat every 30s for newly connected overlays
            string signature = JsonConvert.SerializeObject(new
            {
                stateObj.hasTrack,
                stateObj.isPlaying,
                stateObj.title,
                stateObj.artist,
                stateObj.album,
                stateObj.provider,
                stateObj.trackId,
                stateObj.positionMs,
                stateObj.durationMs,
                stateObj.requestedBy,
                stateObj.queueEnabled,
                stateObj.queueCount,
                stateObj.upNext,
                coverLength = stateObj.coverUrl.Length
            });
            lock (StateLock)
            {
                if (eventName == "MUSIC_STATE" && signature == LastBroadcastSignature &&
                    (GetUtcNow() - LastBroadcastSentUtc).TotalSeconds < 30)
                    return;
                LastBroadcastSignature = signature;
                LastBroadcastSentUtc = GetUtcNow();
            }

            string json = JsonConvert.SerializeObject(stateObj, Formatting.None);
            SetVar(VarStateJson, json, true);
            SetVar(VarCurrentTitle, np != null ? (np.Title ?? "") : "", false);
            SetVar(VarCurrentArtist, np != null ? (np.Artist ?? "") : "", false);
            SetVar(VarCurrentProvider, np != null ? (np.Provider ?? "") : "", false);
            SetVarBool(VarIsPlaying, np != null && np.IsPlaying, false);
            SetVarInt(VarQueueCount, qCount);
            SetVarBool(VarQueueEnabled, settings != null && settings.QueueEnabled);

            if (settings == null || settings.BroadcastNowPlayingOverlay)
                CPH.WebsocketBroadcastJson(json);
        }
        catch (Exception ex)
        {
            LogDebug("BroadcastMusicState error: " + ex.Message);
        }
    }

    private string GetCommandPayloadInput()
    {
        string raw = StripInvisibleChatChars(GetArgString("rawInput")).Trim();
        string cmd = StripInvisibleChatChars(GetArgString("command")).Trim();
        if (!string.IsNullOrEmpty(cmd) && raw.StartsWith(cmd, StringComparison.OrdinalIgnoreCase))
        {
            if (raw.Length == cmd.Length)
                return "";
            if (char.IsWhiteSpace(raw[cmd.Length]))
                return raw.Substring(cmd.Length).Trim();
        }
        return raw;
    }

    private bool TryReserveRequestAttempt(string userId, string userName, PluginSettings settings)
    {
        string key = !string.IsNullOrEmpty(userId) ? userId : (userName ?? "");
        lock (StateLock)
        {
            DateTime now = GetUtcNow();
            int wait = settings.UserCooldownSec;
            if (wait > 0 && !string.IsNullOrEmpty(key))
            {
                if (UserLastAttemptUtc.TryGetValue(key, out DateTime lastAttempt) && (now - lastAttempt).TotalSeconds < wait)
                    return false;
                if (UserLastRequestUtc.TryGetValue(key, out DateTime lastReq) && (now - lastReq).TotalSeconds < wait)
                    return false;
            }
            if (settings.GlobalCooldownSec > 0 && LastGlobalRequestUtc != DateTime.MinValue &&
                (now - LastGlobalRequestUtc).TotalSeconds < settings.GlobalCooldownSec)
                return false;
            if (UserLastAttemptUtc.Count >= 1000) UserLastAttemptUtc.Clear();
            if (!string.IsNullOrEmpty(key))
                UserLastAttemptUtc[key] = now;
            return true;
        }
    }

    public bool HandleSongRequest()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            bool isReward = !string.IsNullOrEmpty(GetArgString("rewardId"));

            if (!HasRequiredPermission(settings.PermRequest, out string userName, out UserRole _, out UserRole _))
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            string rawInput = GetCommandPayloadInput();
            LogDebug("HandleSongRequest user='" + SanitizeLogText(userName) + "' source='" + SanitizeLogText(GetArgString("commandSource")) +
                "' cmd='" + SanitizeLogText(GetArgString("command")) + "' isReward=" + isReward +
                " payload='" + SanitizeLogText(rawInput) + "'");
            string lower = rawInput.ToLowerInvariant();
            if (!isReward && (lower == "on" || lower == "off" || lower == "an" || lower == "aus" || lower == "toggle"))
            {
                return HandleQueueToggleInternal(lower, settings, lang);
            }

            if (!settings.QueueEnabled)
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                SafeSendMessage(Msg("MsgQueueDisabled", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            if (string.IsNullOrWhiteSpace(rawInput))
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                SafeSendMessage(Msg("MsgRequestUsage", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            string userId = GetArgString("userId");
            if (!TryReserveRequestAttempt(userId, userName, settings))
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                SafeSendMessage(Msg("MsgCooldownActive", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            MusicTrack track = ResolveMusicTrack(rawInput, settings, out bool rejectedUnresolvedSpotify);
            if (track == null)
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                string notFoundKey = rejectedUnresolvedSpotify ? "MsgSpotifyMatchNotFound" : "MsgTrackNotFound";
                SafeSendMessage(Msg(notFoundKey, lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            if (!TryEnqueueTrack(track, userName, userId, settings, out QueueEntry entry, out int pos, out string errKey))
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                SafeSendMessage(Msg(errKey, lang)
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%maxDuration%", FormatDurationMs(settings.MaxTrackDurationSec * 1000))
                    .Replace("%maxUser%", settings.MaxRequestsPerUser.ToString(CultureInfo.InvariantCulture))
                    .Replace("%maxQueue%", settings.MaxQueueSize.ToString(CultureInfo.InvariantCulture)));
                return true;
            }

            // Immediately queue on Spotify Connect if Spotify is active target
            if (entry.Track.Provider == "spotify" && settings.SpotifyEnabled &&
                (settings.TargetPlayerMode == "spotify" || settings.TargetPlayerMode == "auto"))
            {
                if (TryDispatchQueueEntryToPlayer(entry, settings))
                {
                    lock (StateLock) { SaveQueueLocked(); }
                }
            }

            BroadcastMusicState("MUSIC_QUEUE_UPDATE", CurrentNowPlaying, settings);
            SafeSendMessage(Msg("MsgRequestAdded", lang)
                .Replace("%user%", SanitizeUserName(userName))
                .Replace("%track%", track.GetDisplayLabel())
                .Replace("%pos%", pos.ToString(CultureInfo.InvariantCulture))
                .Replace("%provider%", track.GetProviderTag()));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleSongRequest error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleSkip()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            bool isReward = !string.IsNullOrEmpty(GetArgString("rewardId"));

            if (!isReward && !HasRequiredPermission(settings.PermSkip, out string userName, out UserRole _, out UserRole _))
            {
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            string actor = SanitizeUserName(GetArgString("user"));
            bool ok = TriggerPlayerSkip(settings);
            if (!ok)
            {
                if (isReward && settings.AutoRefundFailedRewards) TryCancelTwitchRedemption();
                SafeSendMessage(Msg("MsgPlayerControlFailed", lang).Replace("%user%", actor));
                return true;
            }

            lock (StateLock) { VoteSkipVoters.Clear(); }
            SafeSendMessage(Msg("MsgTrackSkipped", lang).Replace("%user%", actor));
            ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(400); SyncNowPlayingTick(); });
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleSkip error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleVoteSkip()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            if (!settings.VoteSkipEnabled)
            {
                SafeSendMessage(Msg("MsgVoteSkipDisabled", lang));
                return true;
            }

            if (!HasRequiredPermission(settings.PermVoteSkip, out string userName, out UserRole _, out UserRole _))
            {
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            string fp = CurrentNowPlaying != null ? CurrentNowPlaying.GetTrackFingerprint() : "";
            string voterKey = !string.IsNullOrEmpty(GetArgString("userId")) ? GetArgString("userId") : userName;
            int votes = RegisterVoteSkip(voterKey, fp, settings.VoteSkipThreshold, out bool alreadyVoted, out bool reached);

            if (alreadyVoted)
            {
                SafeSendMessage(Msg("MsgVoteSkipAlready", lang)
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%votes%", votes.ToString(CultureInfo.InvariantCulture))
                    .Replace("%needed%", settings.VoteSkipThreshold.ToString(CultureInfo.InvariantCulture)));
                return true;
            }

            if (reached)
            {
                TriggerPlayerSkip(settings);
                SafeSendMessage(Msg("MsgVoteSkipPassed", lang)
                    .Replace("%needed%", settings.VoteSkipThreshold.ToString(CultureInfo.InvariantCulture)));
            }
            else
            {
                SafeSendMessage(Msg("MsgVoteSkipProgress", lang)
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%votes%", votes.ToString(CultureInfo.InvariantCulture))
                    .Replace("%needed%", settings.VoteSkipThreshold.ToString(CultureInfo.InvariantCulture)));
            }
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleVoteSkip error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleQueueToggle()
    {
        PluginSettings settings = LoadSettings();
        string lang = GetLanguage();
        string raw = GetCommandPayloadInput().ToLowerInvariant();
        return HandleQueueToggleInternal(raw, settings, lang);
    }

    private bool HandleQueueToggleInternal(string mode, PluginSettings settings, string lang)
    {
        try
        {
            if (!HasRequiredPermission(settings.PermQueueToggle, out string userName, out UserRole _, out UserRole _))
            {
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            PluginSettings updated = settings.Clone();
            if (mode == "on" || mode == "an" || mode == "true") updated.QueueEnabled = true;
            else if (mode == "off" || mode == "aus" || mode == "false") updated.QueueEnabled = false;
            else updated.QueueEnabled = !updated.QueueEnabled;

            SaveSettings(updated);
            BroadcastMusicState("MUSIC_QUEUE_UPDATE", CurrentNowPlaying, updated);
            SafeSendMessage(Msg(updated.QueueEnabled ? "MsgQueueEnabledNow" : "MsgQueueDisabledNow", lang)
                .Replace("%user%", SanitizeUserName(userName)));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleQueueToggle error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleNowPlaying()
    {
        try
        {
            string lang = GetLanguage();
            NowPlayingState np;
            lock (StateLock) { np = CurrentNowPlaying; }

            if (np == null || !np.HasTrack)
            {
                SafeSendMessage(Msg("MsgNothingPlaying", lang));
                return true;
            }

            string trackLabel = string.IsNullOrWhiteSpace(np.Artist) ? np.Title : (np.Artist + " — " + np.Title);
            string reqSuffix = !string.IsNullOrWhiteSpace(np.RequestedBy) ? (" (Requested by @" + np.RequestedBy + ")") : "";
            SafeSendMessage(Msg("MsgNowPlaying", lang)
                .Replace("%track%", trackLabel)
                .Replace("%provider%", (np.Provider ?? "music").ToUpperInvariant())
                .Replace("%requester%", reqSuffix));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleNowPlaying error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleShowQueue()
    {
        try
        {
            string lang = GetLanguage();
            List<string> preview = new List<string>();
            int total = 0;
            lock (StateLock)
            {
                if (!QueueLoaded) LoadQueue();
                total = QueueItems.Count;
                int lim = Math.Min(5, QueueItems.Count);
                for (int i = 0; i < lim; i++)
                {
                    QueueEntry e = QueueItems[i];
                    if (e != null && e.Track != null)
                        preview.Add("#" + (i + 1) + " " + e.Track.GetDisplayLabel() + " (@" + e.RequestedBy + ")");
                }
            }

            if (total == 0)
            {
                SafeSendMessage(Msg("MsgQueueEmpty", lang));
                return true;
            }

            SafeSendMessage(Msg("MsgQueueList", lang)
                .Replace("%count%", total.ToString(CultureInfo.InvariantCulture))
                .Replace("%items%", string.Join(" | ", preview.ToArray())));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleShowQueue error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleWrongSong()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            if (!HasRequiredPermission(settings.PermWrongSong, out string userName, out UserRole _, out UserRole _))
            {
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            if (RemoveUserLastRequest(userName, GetArgString("userId"), out QueueEntry removed))
            {
                BroadcastMusicState("MUSIC_QUEUE_UPDATE", CurrentNowPlaying, settings);
                SafeSendMessage(Msg("MsgWrongSongRemoved", lang)
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%track%", removed.Track != null ? removed.Track.GetDisplayLabel() : ""));
            }
            else
            {
                SafeSendMessage(Msg("MsgWrongSongNone", lang).Replace("%user%", SanitizeUserName(userName)));
            }
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleWrongSong error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandleClearQueue()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            if (!HasRequiredPermission(settings.PermQueueManage, out string userName, out UserRole _, out UserRole _))
            {
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            int removed = ClearQueueInternal();
            BroadcastMusicState("MUSIC_QUEUE_UPDATE", CurrentNowPlaying, settings);
            SafeSendMessage(Msg("MsgQueueCleared", lang)
                .Replace("%user%", SanitizeUserName(userName))
                .Replace("%count%", removed.ToString(CultureInfo.InvariantCulture)));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandleClearQueue error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool HandlePlayPause()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            if (!HasRequiredPermission(settings.PermPlaybackControl, out string userName, out UserRole _, out UserRole _))
            {
                SafeSendMessage(Msg("MsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            string cmd = (GetArgString("command") + " " + GetArgString("rawInput")).ToLowerInvariant();
            bool shouldPlay = cmd.IndexOf("pause", StringComparison.Ordinal) < 0;
            bool ok = TriggerPlayerPlayPause(shouldPlay, settings);
            if (!ok)
            {
                SafeSendMessage(Msg("MsgPlayerControlFailed", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }
            SafeSendMessage(Msg(shouldPlay ? "MsgPlaybackResumed" : "MsgPlaybackPaused", lang)
                .Replace("%user%", SanitizeUserName(userName)));
            ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); SyncNowPlayingTick(); });
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} HandlePlayPause error: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    public bool SyncNowPlayingTick()
    {
        try
        {
            PluginSettings settings = LoadSettings();
            if (settings.SmtcEnabled)
                EnsureSmtcBridgeRunning(settings);

            NowPlayingState detected = null;

            // SMTC-first: zero Spotify API quota usage when a local Windows media session is active
            if (settings.SmtcEnabled)
            {
                lock (StateLock)
                {
                    if (LatestSmtcState != null && LatestSmtcState.HasTrack &&
                        (GetUtcNow() - LastSmtcUpdateUtc).TotalSeconds < 25)
                    {
                        detected = LatestSmtcState;
                    }
                }
            }

            // Fallback to Spotify Web API only if SMTC has no active track (e.g. Spotify on another device or SMTC disabled)
            if ((detected == null || !detected.HasTrack) &&
                settings.SpotifyEnabled &&
                settings.TargetPlayerMode != "smtc")
            {
                detected = GetSpotifyCurrentlyPlaying(settings);
            }

            // Cover fallback via free iTunes Search API when SMTC has no thumbnail (cached per track)
            if (detected != null && detected.HasTrack &&
                string.IsNullOrEmpty(detected.CoverUrl) &&
                string.IsNullOrEmpty(detected.CoverDataUri) &&
                !string.IsNullOrWhiteSpace(detected.Title))
            {
                string cKey = (detected.Artist ?? "") + "|" + (detected.Title ?? "");
                string cachedCover = null;
                bool hasCached = false;
                lock (StateLock)
                {
                    hasCached = TrackCoverFallbackCache.TryGetValue(cKey, out cachedCover);
                    // Negative Treffer nur 45s merken, danach erneut versuchen
                    if (hasCached && string.IsNullOrEmpty(cachedCover) &&
                        TrackCoverFailUtc.TryGetValue(cKey, out DateTime failedAt) &&
                        (GetUtcNow() - failedAt).TotalSeconds >= 45)
                    {
                        TrackCoverFallbackCache.Remove(cKey);
                        hasCached = false;
                    }
                }
                if (!hasCached)
                {
                    cachedCover = ResolveCoverFallback(detected.Artist, detected.Title, settings);
                    lock (StateLock)
                    {
                        if (TrackCoverFallbackCache.Count >= 200) { TrackCoverFallbackCache.Clear(); TrackCoverFailUtc.Clear(); }
                        TrackCoverFallbackCache[cKey] = cachedCover ?? "";
                        if (string.IsNullOrEmpty(cachedCover)) TrackCoverFailUtc[cKey] = GetUtcNow();
                    }
                    LogDebug("Cover fallback for '" + SanitizeLogText(cKey) + "' -> " + (string.IsNullOrEmpty(cachedCover) ? "NOT FOUND" : "found"));
                }
                if (!string.IsNullOrEmpty(cachedCover))
                    detected.CoverUrl = cachedCover;
            }

            if (detected == null)
                detected = new NowPlayingState { HasTrack = false, IsPlaying = false };

            string newFp = detected.GetTrackFingerprint();
            bool trackChanged = false;

            lock (StateLock)
            {
                if (!QueueLoaded) LoadQueue();
                if (!string.Equals(newFp, LastBroadcastTrackFingerprint, StringComparison.OrdinalIgnoreCase))
                {
                    trackChanged = true;
                    LastBroadcastTrackFingerprint = newFp;
                    VoteSkipVoters.Clear();
                    VoteSkipTrackFingerprint = newFp;

                    // Check if the newly playing track matches the head of our queue
                    ActiveRequestedBy = "";
                    ActiveRequestedTrackFingerprint = newFp;
                    for (int i = 0; i < QueueItems.Count; i++)
                    {
                        QueueEntry qe = QueueItems[i];
                        if (qe == null || qe.Track == null) continue;
                        bool idMatch = !string.IsNullOrEmpty(detected.TrackId) &&
                                       string.Equals(qe.Track.TrackId, detected.TrackId, StringComparison.OrdinalIgnoreCase);
                        bool titleMatch = !string.IsNullOrEmpty(detected.Title) &&
                                          string.Equals(qe.Track.Title, detected.Title, StringComparison.OrdinalIgnoreCase);
                        if (idMatch || titleMatch)
                        {
                            ActiveRequestedBy = qe.RequestedBy;
                            QueueItems.RemoveAt(i);
                            SaveQueueLocked();
                            break;
                        }
                    }
                }

                detected.RequestedBy = string.Equals(newFp, ActiveRequestedTrackFingerprint, StringComparison.OrdinalIgnoreCase)
                    ? ActiveRequestedBy
                    : "";
                CurrentNowPlaying = detected;
            }

            BroadcastMusicState(trackChanged ? "MUSIC_TRACK_CHANGE" : "MUSIC_STATE", detected, settings);
        }
        catch (Exception ex)
        {
            LogDebug("SyncNowPlayingTick error: " + ex.Message);
        }
        return true;
    }

    // =========================================================================
    // 12. 8-LANGUAGE I18N SYSTEM (+ CUSTOM)
    // =========================================================================
    private static readonly string[] CustomMessageKeys = new string[]
    {
        "MsgPermissionDenied",
        "MsgRequestUsage",
        "MsgRequestAdded",
        "MsgTrackNotFound",
        "MsgSpotifyMatchNotFound",
        "MsgTrackTooLong",
        "MsgTrackDuplicate",
        "MsgTrackBlacklisted",
        "MsgTrackExplicitBlocked",
        "MsgQueueFull",
        "MsgUserLimitReached",
        "MsgCooldownActive",
        "MsgQueueDisabled",
        "MsgQueueEnabledNow",
        "MsgQueueDisabledNow",
        "MsgTrackSkipped",
        "MsgVoteSkipDisabled",
        "MsgVoteSkipAlready",
        "MsgVoteSkipProgress",
        "MsgVoteSkipPassed",
        "MsgNothingPlaying",
        "MsgNowPlaying",
        "MsgQueueEmpty",
        "MsgQueueList",
        "MsgWrongSongRemoved",
        "MsgWrongSongNone",
        "MsgQueueCleared",
        "MsgPlaybackResumed",
        "MsgPlaybackPaused",
        "MsgPlayerControlFailed",
        "MsgUpdateAvailable",
        "MsgUpdateUpToDate",
        "MsgUpdateCheckFailed",
        "MsgUpdateDenied",
        "MsgUpdateDownloadSuccess",
        "MsgUpdateDownloadFileOnly",
        "MsgUpdateDownloadFailed",
        "MsgUpdateDownloadDenied"
    };

    protected virtual string GetOsCultureName()
    {
        try
        {
            var ui = CultureInfo.CurrentUICulture;
            if (ui != null && !string.IsNullOrEmpty(ui.Name)) return ui.Name;
            var inst = CultureInfo.InstalledUICulture;
            if (inst != null && !string.IsNullOrEmpty(inst.Name)) return inst.Name;
        }
        catch { }
        return "en";
    }

    protected string DetectSystemLanguage()
    {
        string raw = (GetOsCultureName() ?? "").Trim().ToLowerInvariant().Replace("_", "-");
        if (string.IsNullOrEmpty(raw)) return "en";
        if (raw == "de" || raw.StartsWith("de-")) return "de";
        if (raw == "en" || raw.StartsWith("en-")) return "en";
        if (raw == "es" || raw.StartsWith("es-")) return "es";
        if (raw == "fr" || raw.StartsWith("fr-")) return "fr";
        if (raw == "pt" || raw.StartsWith("pt-")) return "pt-br";
        if (raw == "tr" || raw.StartsWith("tr-")) return "tr";
        if (raw == "nl" || raw.StartsWith("nl-")) return "nl";
        if (raw == "pl" || raw.StartsWith("pl-")) return "pl";
        return "en";
    }

    protected string ResolveGuiLanguage(string lang)
    {
        string normalized = NormalizeLanguage(lang);
        return normalized == "custom" ? "en" : normalized;
    }

    private static int GetGuiLangIndex(string lang)
    {
        if (string.IsNullOrEmpty(lang)) return 1;
        switch (lang.Trim().ToLowerInvariant())
        {
            case "de": return 0;
            case "en": return 1;
            case "es": return 2;
            case "fr": return 3;
            case "pt-br": return 4;
            case "tr": return 5;
            case "nl": return 6;
            case "pl": return 7;
            default: return 1;
        }
    }

    // [0]=de, [1]=en, [2]=es, [3]=fr, [4]=pt-br, [5]=tr, [6]=nl, [7]=pl
    private static readonly Dictionary<string, string[]> GuiTexts = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["hdr_title"] = new[] { "Music Controller Settings", "Music Controller Settings", "Ajustes de Music Controller", "Paramètres Music Controller", "Configurações Music Controller", "Music Controller Ayarları", "Music Controller Instellingen", "Ustawienia Music Controller" },
        ["win_title_fmt"] = new[] { "Music Controller Einstellungen — v{0} ({1})", "Music Controller Settings — v{0} ({1})", "Ajustes de Music Controller — v{0} ({1})", "Paramètres Music Controller — v{0} ({1})", "Configurações Music Controller — v{0} ({1})", "Music Controller Ayarları — v{0} ({1})", "Music Controller Instellingen — v{0} ({1})", "Ustawienia Music Controller — v{0} ({1})" },
        ["nav_0"] = new[] { "1. Musik & Queue", "1. Music & Queue", "1. Música y Cola", "1. Musique & File", "1. Música e Fila", "1. Müzik ve Sıra", "1. Muziek & Wachtrij", "1. Muzyka i Kolejka" },
        ["nav_1"] = new[] { "2. Provider & APIs", "2. Providers & APIs", "2. Proveedores y APIs", "2. Fournisseurs & APIs", "2. Provedores e APIs", "2. Sağlayıcılar ve API", "2. Providers & API's", "2. Dostawcy i API" },
        ["nav_2"] = new[] { "3. Sprache & Texte", "3. Language & Texts", "3. Idioma y Textos", "3. Langue & Textes", "3. Idioma e Textos", "3. Dil ve Metinler", "3. Taal & Teksten", "3. Język i Teksty" },
        ["nav_3"] = new[] { "4. Update & Kanal", "4. Update & Channel", "4. Actualización y Canal", "4. Mise à jour & Canal", "4. Atualização e Canal", "4. Güncelleme ve Kanal", "4. Update & Kanaal", "4. Aktualizacja i Kanał" },
        ["nav_4"] = new[] { "5. System & Status", "5. System & Status", "5. Sistema y Estado", "5. Système & Statut", "5. Sistema e Status", "5. Sistem ve Durum", "5. Systeem & Status", "5. System i Status" },
        ["nav_5"] = new[] { "6. Changelog", "6. Changelog", "6. Historial", "6. Changelog", "6. Changelog", "6. Değişiklikler", "6. Changelog", "6. Zmiany" },
        ["btn_defaults"] = new[] { "↺ Standardwerte", "↺ Defaults", "↺ Predeterminados", "↺ Par défaut", "↺ Padrões", "↺ Varsayılanlar", "↺ Standaard", "↺ Domyślne" },
        ["btn_close"] = new[] { "Schließen", "Close", "Cerrar", "Fermer", "Fechar", "Kapat", "Sluiten", "Zamknij" },
        ["btn_save"] = new[] { "💾 Speichern", "💾 Save", "💾 Guardar", "💾 Enregistrer", "💾 Salvar", "💾 Kaydet", "💾 Opslaan", "💾 Zapisz" },
        ["status_ready"] = new[] { "Bereit • {0}", "Ready • {0}", "Listo • {0}", "Prêt • {0}", "Pronto • {0}", "Hazır • {0}", "Gereed • {0}", "Gotowe • {0}" },
        ["status_saved"] = new[] { "Gespeichert (Client-IDs DPAPI-verschlüsselt) • {0}", "Saved (Client IDs DPAPI-encrypted) • {0}", "Guardado (Client IDs cifrados DPAPI) • {0}", "Enregistré (Client IDs chiffrés DPAPI) • {0}", "Salvo (Client IDs criptografados DPAPI) • {0}", "Kaydedildi (Client ID'ler DPAPI şifreli) • {0}", "Opgeslagen (Client-ID's DPAPI-versleuteld) • {0}", "Zapisano (Client ID zaszyfrowane DPAPI) • {0}" },
        ["status_reloaded"] = new[] { "settings.json neu geladen.", "Reloaded settings.json.", "settings.json recargado.", "settings.json rechargé.", "settings.json recarregado.", "settings.json yeniden yüklendi.", "settings.json herladen.", "Przeładowano settings.json." },
        ["status_defaults_saved"] = new[] { "Standardwerte wiederhergestellt & gespeichert.", "Defaults restored & saved.", "Predeterminados restaurados y guardados.", "Valeurs par défaut rétablies et enregistrées.", "Padrões restaurados e salvos.", "Varsayılanlar geri yüklendi ve kaydedildi.", "Standaardwaarden hersteld en opgeslagen.", "Przywrócono i zapisano domyślne." },
        ["msg_defaults_confirm"] = new[] { "Alle Einstellungen auf Standardwerte zurücksetzen? (Backup wird automatisch erstellt)", "Reset all settings to default values? (Backup will be created automatically)", "¿Restablecer todos los ajustes a los valores predeterminados? (Se creará copia)", "Réinitialiser tous les paramètres par défaut ? (Sauvegarde automatique)", "Redefinir todas as configurações para os padrões? (Backup automático)", "Tüm ayarlar varsayılan değerlere sıfırlansın mı? (Otomatik yedek alınır)", "Alle instellingen terugzetten naar standaardwaarden? (Automatische back-up)", "Zresetować wszystkie ustawienia do domyślnych? (Kopia zapasowa zostanie utworzona)" },
        ["msg_save_err"] = new[] { "Speichern fehlgeschlagen! Details im Streamer.bot-Log.", "Save failed! Check the Streamer.bot log for details.", "¡Error al guardar! Revisa el registro de Streamer.bot.", "Échec de l'enregistrement ! Voir les logs Streamer.bot.", "Falha ao salvar! Veja os logs do Streamer.bot.", "Kaydetme başarısız! Ayrıntılar için Streamer.bot günlüğüne bakın.", "Opslaan mislukt! Controleer de Streamer.bot-logs.", "Zapis nie powiódł się! Sprawdź logi Streamer.bot." },

        // Tab 1 Sub-Tabs
        ["t1_sub_ctrl"] = new[] { "🎵 Steuerung & Queue", "🎵 Control & Queue", "🎵 Control y Cola", "🎵 Contrôle & File", "🎵 Controle e Fila", "🎵 Kontrol ve Sıra", "🎵 Beheer & Wachtrij", "🎵 Sterowanie i Kolejka" },
        ["t1_sub_limits"] = new[] { "📋 Limits & Filter", "📋 Limits & Filters", "📋 Límites y Filtros", "📋 Limites & Filtres", "📋 Limites e Filtros", "📋 Limitler ve Filtreler", "📋 Limieten & Filters", "📋 Limity i Filtry" },
        ["t1_sub_rbac"] = new[] { "🛡 Rechte & Vote-Skip", "🛡 Permissions & Vote-Skip", "🛡 Permisos y Vote-Skip", "🛡 Droits & Vote-Skip", "🛡 Permissões e Vote-Skip", "🛡 İzinler ve Vote-Skip", "🛡 Rechten & Vote-Skip", "🛡 Uprawnienia i Vote-Skip" },
        ["subtab_vars"] = new[] { "🔧 Erweitert (Variablen)", "🔧 Advanced (Variables)", "🔧 Avanzado (Variables)", "🔧 Avancé (Variables)", "🔧 Avançado (Variáveis)", "🔧 Gelişmiş (Değişkenler)", "🔧 Geavanceerd (Variabelen)", "🔧 Zaawansowane (Zmienne)" },
        ["t1_np_title"] = new[] { "🎶 NOW PLAYING & SCHNELLSTEUERUNG", "🎶 NOW PLAYING & QUICK CONTROLS", "🎶 REPRODUCIENDO Y CONTROL RÁPIDO", "🎶 LECTURE EN COURS & CONTRÔLES", "🎶 TOCANDO AGORA E CONTROLES", "🎶 ŞİMDİ ÇALAN VE HIZLI KONTROL", "🎶 NU SPEELT & SNELBEHEER", "🎶 TERAZ ODTWARZANE I STEROWANIE" },
        ["t1_btn_sync"] = new[] { "🔄 Jetzt syncen", "🔄 Sync Now", "🔄 Sincronizar", "🔄 Synchroniser", "🔄 Sincronizar", "🔄 Şimdi Eşitle", "🔄 Nu synchroniseren", "🔄 Synchronizuj" },
        ["t1_chk_queue"] = new[] { "Song-Request-Warteschlange aktiv (!sr / Rewards)", "Song Request Queue active (!sr / Rewards)", "Cola de peticiones activa (!sr / Recompensas)", "File de requêtes active (!sr / Récompenses)", "Fila de pedidos ativa (!sr / Recompensas)", "Şarkı İsteği Sırası aktif (!sr / Ödüller)", "Song Request-wachtrij actief (!sr / Beloningen)", "Kolejka próśb aktywna (!sr / Nagrody)" },
        ["t1_chk_overlay"] = new[] { "Now-Playing & Queue live an Zelda-Overlay senden", "Broadcast Now-Playing & Queue live to Zelda Overlay", "Enviar Now-Playing y Cola al Overlay de Zelda", "Diffuser Now-Playing & File vers l'Overlay Zelda", "Enviar Now-Playing e Fila para o Overlay Zelda", "Now-Playing ve Sırayı Zelda Overlay'e gönder", "Now-Playing & Wachtrij live naar Zelda-overlay sturen", "Wysyłaj Now-Playing i Kolejkę do nakładki Zelda" },
        ["t1_queue_title"] = new[] { "📋 AKTUELLE WARTESCHLANGE", "📋 CURRENT QUEUE", "📋 COLA ACTUAL", "📋 FILE D'ATTENTE ACTUELLE", "📋 FILA ATUAL", "📋 MEVCUT SIRA", "📋 HUIDIGE WACHTRIJ", "📋 AKTUALNA KOLEJKA" },
        ["t1_btn_rm_sel"] = new[] { "🗑 Markierten entfernen", "🗑 Remove Selected", "🗑 Quitar seleccionado", "🗑 Retirer la sélection", "🗑 Remover selecionado", "🗑 Seçileni Kaldır", "🗑 Selectie verwijderen", "🗑 Usuń zaznaczony" },
        ["t1_btn_clr_q"] = new[] { "🧹 Warteschlange leeren", "🧹 Clear Queue", "🧹 Vaciar cola", "🧹 Vider la file", "🧹 Limpar fila", "🧹 Sırayı Temizle", "🧹 Wachtrij legen", "🧹 Wyczyść kolejkę" },
        ["t1_lim_title"] = new[] { "📏 QUEUE-LIMITS & COOLDOWNS", "📏 QUEUE LIMITS & COOLDOWNS", "📏 LÍMITES DE COLA Y COOLDOWNS", "📏 LIMITES DE FILE & COOLDOWNS", "📏 LIMITES DA FILA E COOLDOWNS", "📏 SIRA LİMİTLERİ VE BEKLEME", "📏 WACHTRIJLIMIETEN & COOLDOWNS", "📏 LIMITY KOLEJKI I COOLDOWNY" },
        ["t1_flt_title"] = new[] { "🚫 FILTER, BLACKLIST & REWARDS", "🚫 FILTERS, BLACKLIST & REWARDS", "🚫 FILTROS, LISTA NEGRA Y RECOMPENSAS", "🚫 FILTRES, LISTE NOIRE & RÉCOMPENSES", "🚫 FILTROS, LISTA NEGRA E RECOMPENSAS", "🚫 FİLTRELER, KARA LİSTE VE ÖDÜLLER", "🚫 FILTERS, BLACKLIST & BELONINGEN", "🚫 FILTRY, CZARNA LISTA I NAGRODY" },
        ["t1_rbac_title"] = new[] { "🛡 BENUTZERRECHTE PRO BEFEHL", "🛡 PERMISSIONS PER COMMAND", "🛡 PERMISOS POR COMANDO", "🛡 DROITS PAR COMMANDE", "🛡 PERMISSÕES POR COMANDO", "🛡 KOMUT BAŞINA İZİNLER", "🛡 RECHTEN PER COMMANDO", "🛡 UPRAWNIENIA NA KOMENDĘ" },
        ["t1_vs_title"] = new[] { "🎛 STEUERUNG & VOTE-SKIP", "🎛 CONTROLS & VOTE-SKIP", "🎛 CONTROL Y VOTE-SKIP", "🎛 CONTRÔLE & VOTE-SKIP", "🎛 CONTROLE E VOTE-SKIP", "🎛 KONTROL VE VOTE-SKIP", "🎛 BEHEER & VOTE-SKIP", "🎛 STEROWANIE I VOTE-SKIP" },
        ["var_btn_reload"] = new[] { "🔄 Live laden", "🔄 Reload Live", "🔄 Recargar", "🔄 Recharger", "🔄 Recarregar", "🔄 Yenile", "🔄 Herladen", "🔄 Odśwież" },
        ["var_btn_apply"] = new[] { "Übernehmen", "Apply", "Aplicar", "Appliquer", "Aplicar", "Uygula", "Toepassen", "Zastosuj" },
        ["var_btn_reset"] = new[] { "Default", "Default", "Predet.", "Défaut", "Padrão", "Varsayılan", "Standaard", "Domyślna" },
        ["var_btn_unset"] = new[] { "Löschen", "Delete", "Eliminar", "Supprimer", "Excluir", "Sil", "Verwijderen", "Usuń" },
        ["var_custom_title"] = new[] { "➕ FREIE GLOBAL-VARIABLE SETZEN", "➕ SET CUSTOM GLOBAL VARIABLE", "➕ ESTABLECER VARIABLE GLOBAL LIBRE", "➕ DÉFINIR UNE VARIABLE GLOBALE LIBRE", "➕ DEFINIR VARIÁVEL GLOBAL LIVRE", "➕ ÖZEL GENEL DEĞİŞKEN AYARLA", "➕ VRIJE GLOBALE VARIABELE INSTELLEN", "➕ USTAW DOWOLNĄ ZMIENNĄ GLOBALNĄ" },
        ["var_custom_apply"] = new[] { "Setzen", "Set", "Fijar", "Définir", "Definir", "Ayarla", "Instellen", "Ustaw" },

        // Tab 2: Providers
        ["t2_sp_connect"] = new[] { "🔗 Mit Spotify verbinden", "🔗 Connect to Spotify", "🔗 Conectar con Spotify", "🔗 Connecter à Spotify", "🔗 Conectar ao Spotify", "🔗 Spotify'a Bağlan", "🔗 Verbinden met Spotify", "🔗 Połącz ze Spotify" },
        ["t2_disconnect"] = new[] { "Trennen", "Disconnect", "Desconectar", "Déconnecter", "Desconectar", "Bağlantıyı Kes", "Verbreken", "Rozłącz" },
        ["t2_sp_devices"] = new[] { "Geräte laden", "Load Devices", "Cargar dispositivos", "Charger appareils", "Carregar dispositivos", "Cihazları Yükle", "Apparaten laden", "Załaduj urządzenia" },
        ["t2_ti_connect"] = new[] { "🔗 Mit Tidal verbinden", "🔗 Connect to Tidal", "🔗 Conectar con Tidal", "🔗 Connecter à Tidal", "🔗 Conectar ao Tidal", "🔗 Tidal'a Bağlan", "🔗 Verbinden met Tidal", "🔗 Połącz z Tidal" },
        ["t2_yt_save"] = new[] { "🔒 YouTube API-Key speichern", "🔒 Save YouTube API Key", "🔒 Guardar clave API de YouTube", "🔒 Enregistrer clé API YouTube", "🔒 Salvar chave API YouTube", "🔒 YouTube API Anahtarını Kaydet", "🔒 YouTube API-key opslaan", "🔒 Zapisz klucz API YouTube" },

        // Tab 3: Language & Texts
        ["lang_title"] = new[] { "🌐 SPRACHE", "🌐 LANGUAGE", "🌐 IDIOMA", "🌐 LANGUE", "🌐 IDIOMA", "🌐 DİL", "🌐 TAAL", "🌐 JĘZYK" },
        ["lang_keys_lbl"] = new[] { "Nachrichten-Schlüssel", "Message Keys", "Claves de mensaje", "Clés de message", "Chaves de mensagem", "Mesaj Anahtarları", "Berichtsleutels", "Klucze wiadomości" },
        ["lang_edit_title"] = new[] { "✎ TEXT-VORSCHAU & CUSTOM OVERRIDE", "✎ TEXT PREVIEW & CUSTOM OVERRIDE", "✎ VISTA PREVIA Y OVERRIDE CUSTOM", "✎ APERÇU & SURCHARGE CUSTOM", "✎ PRÉVIA E OVERRIDE CUSTOM", "✎ METİN ÖNİZLEME VE ÖZEL METİN", "✎ TEKSTVOORBEELD & CUSTOM OVERRIDE", "✎ PODGLĄD I WŁASNY TEKST" },
        ["lang_btn_apply"] = new[] { "Override übernehmen", "Apply Override", "Aplicar texto", "Appliquer", "Aplicar texto", "Uygula", "Toepassen", "Zastosuj" },
        ["lang_btn_reset"] = new[] { "Standardtext wiederherstellen", "Restore Default Text", "Restaurar predeterminado", "Rétablir le texte par défaut", "Restaurar padrão", "Varsayılanı Geri Yükle", "Standaardtekst herstellen", "Przywróć domyślny" },

        // Tab 4: Update & Channel
        ["upd_chan_title"] = new[] { "📡 UPDATE-KANAL & AUTOMATIK", "📡 UPDATE CHANNEL & AUTOMATION", "📡 CANAL DE ACTUALIZACIÓN Y AUTOMATIZACIÓN", "📡 CANAL DE MISE À JOUR & AUTOMATISATION", "📡 CANAL DE ATUALIZAÇÃO E AUTOMAÇÃO", "📡 GÜNCELLEME KANALI VE OTOMASYON", "📡 UPDATEKANAAL & AUTOMATISERING", "📡 KANAŁ AKTUALIZACJI I AUTOMATYZACJA" },
        ["upd_stable_radio"] = new[] { "Stable (Empfohlene Releases)", "Stable (Recommended Releases)", "Stable (Versiones recomendadas)", "Stable (Releases recommandées)", "Stable (Versões recomendadas)", "Stable (Önerilen Sürümler)", "Stable (Aanbevolen releases)", "Stable (Zalecane wydania)" },
        ["upd_stable_hint"] = new[] { "Geprüfte Releases vom main-Branch.", "Verified releases from main branch.", "Versiones verificadas desde main.", "Releases vérifiées depuis main.", "Versões verificadas do branch main.", "main dalından doğrulanmış sürümler.", "Geverifieerde releases van main.", "Zweryfikowane wydania z gałęzi main." },
        ["upd_dev_radio"] = new[] { "Dev (Aktuelle Vorabversionen)", "Dev (Latest Pre-releases)", "Dev (Últimas versiones previas)", "Dev (Dernières préversions)", "Dev (Últimas pré-versões)", "Dev (En son ön sürümler)", "Dev (Nieuwste voorversies)", "Dev (Najnowsze wersje dev)" },
        ["upd_dev_hint"] = new[] { "Neueste Features direkt vom dev-Branch (Commit-gepinnt).", "Latest features directly from dev branch (commit-pinned).", "Últimas funciones desde la rama dev.", "Dernières fonctionnalités depuis la branche dev.", "Recursos mais recentes do branch dev.", "Doğrudan dev dalından en yeni özellikler.", "Nieuwste functies direct van de dev-branch.", "Najnowsze funkcje prosto z gałęzi dev." },
        ["upd_auto_chk"] = new[] { "Beim Start automatisch nach Updates suchen (alle 24h)", "Automatically check for updates on startup (every 24h)", "Buscar actualizaciones al inicio (cada 24h)", "Vérifier les mises à jour au démarrage (toutes les 24h)", "Verificar atualizações ao iniciar (a cada 24h)", "Başlangıçta güncellemeleri otomatik kontrol et (24s)", "Automatisch controleren op updates bij opstarten (24u)", "Automatycznie sprawdzaj aktualizacje przy starcie (24h)" },
        ["upd_notify_chk"] = new[] { "Bei verfügbarem Update Hinweis im Chat posten", "Post notice in chat when an update is available", "Avisar en el chat cuando haya una actualización", "Publier un avis dans le chat si mise à jour disponible", "Avisar no chat quando houver atualização", "Güncelleme olduğunda sohbette bildir", "Melding in chat plaatsen bij beschikbare update", "Powiadom na czacie o dostępnej aktualizacji" },
        ["upd_tok_save"] = new[] { "🔒 GitHub Token speichern", "🔒 Save GitHub Token", "🔒 Guardar token GitHub", "🔒 Enregistrer jeton GitHub", "🔒 Salvar token GitHub", "🔒 GitHub Tokenini Kaydet", "🔒 GitHub-token opslaan", "🔒 Zapisz token GitHub" },
        ["upd_ctrl_title"] = new[] { "🚀 UPDATE-STEUERUNG", "🚀 UPDATE CONTROLS", "🚀 CONTROL DE ACTUALIZACIONES", "🚀 CONTRÔLE DES MISES À JOUR", "🚀 CONTROLE DE ATUALIZAÇÕES", "🚀 GÜNCELLEME KONTROLÜ", "🚀 UPDATEBEHEER", "🚀 STEROWANIE AKTUALIZACJĄ" },
        ["upd_installed_lbl"] = new[] { "Installierte Version:", "Installed Version:", "Versión instalada:", "Version installée :", "Versão instalada:", "Yüklü Sürüm:", "Geïnstalleerde versie:", "Zainstalowana wersja:" },
        ["upd_btn_check"] = new[] { "🔍 Jetzt nach Updates suchen", "🔍 Check for Updates Now", "🔍 Comprobar actualizaciones ahora", "🔍 Vérifier les mises à jour", "🔍 Verificar atualizações agora", "🔍 Şimdi Güncellemeleri Kontrol Et", "🔍 Nu op updates controleren", "🔍 Sprawdź aktualizacje teraz" },
        ["upd_btn_dl"] = new[] { "⬇ Update herunterladen & kopieren", "⬇ Download & Copy Update", "⬇ Descargar y copiar actualización", "⬇ Télécharger & copier la mise à jour", "⬇ Baixar e copiar atualização", "⬇ Güncellemeyi İndir ve Kopyala", "⬇ Update downloaden & kopiëren", "⬇ Pobierz i skopiuj aktualizację" },
        ["upd_btn_rb"] = new[] { "⏪ Rollback auf Stable", "⏪ Rollback to Stable", "⏪ Volver a Stable", "⏪ Revenir à Stable", "⏪ Reverter para Stable", "⏪ Stable'a Geri Dön", "⏪ Terugzetten naar Stable", "⏪ Przywróć Stable" },
        ["upd_btn_open"] = new[] { "📂 Updates-Ordner öffnen", "📂 Open Updates Folder", "📂 Abrir carpeta Updates", "📂 Ouvrir dossier Updates", "📂 Abrir pasta Updates", "📂 Güncelleme Klasörünü Aç", "📂 Updatemap openen", "📂 Otwórz folder aktualizacji" },

        // Tab 5: System & Status
        ["sys_live_title"] = new[] { "📡 LIVE-STATUS & WARTUNG (1s AUTO-REFRESH)", "📡 LIVE STATUS & MAINTENANCE (1s AUTO-REFRESH)", "📡 ESTADO EN VIVO Y MANTENIMIENTO (1s AUTO)", "📡 STATUT EN DIRECT & MAINTENANCE (1s AUTO)", "📡 STATUS AO VIVO E MANUTENÇÃO (1s AUTO)", "📡 CANLI DURUM VE BAKIM (1sn OTOMATİK)", "📡 LIVE STATUS & ONDERHOUD (1s AUTO)", "📡 STATUS NA ŻYWO I KONSERWACJA (1s AUTO)" },
        ["sys_badge_ready"] = new[] { "BEREIT", "READY", "LISTO", "PRÊT", "PRONTO", "HAZIR", "GEREED", "GOTOWE" },
        ["sys_btn_reload"] = new[] { "🔄 settings.json von Disk neu laden", "🔄 Reload settings.json from Disk", "🔄 Recargar settings.json del disco", "🔄 Recharger settings.json du disque", "🔄 Recarregar settings.json do disco", "🔄 settings.json Dosyasını Yeniden Yükle", "🔄 settings.json opnieuw laden van schijf", "🔄 Przeładuj settings.json z dysku" },
        ["sys_btn_github"] = new[] { "🌐 GitHub-Repository öffnen", "🌐 Open GitHub Repository", "🌐 Abrir repositorio en GitHub", "🌐 Ouvrir le dépôt GitHub", "🌐 Abrir repositório no GitHub", "🌐 GitHub Deposunu Aç", "🌐 GitHub-repository openen", "🌐 Otwórz repozytorium GitHub" },
        ["sys_diag_title"] = new[] { "🛠 DIAGNOSE, DEBUG & ABLAGE", "🛠 DIAGNOSTICS, DEBUG & STORAGE", "🛠 DIAGNÓSTICO, DEBUG Y ALMACENAMIENTO", "🛠 DIAGNOSTIC, DEBUG & STOCKAGE", "🛠 DIAGNÓSTICO, DEBUG E ARMAZENAMENTO", "🛠 TANILAMA, HATA AYIKLAMA VE DEPOLAMA", "🛠 DIAGNOSE, DEBUG & OPSLAG", "🛠 DIAGNOSTYKA, DEBUG I PLIKI" },
        ["sys_debug_chk"] = new[] { "Erweitertes Debug-Logging im Streamer.bot-Log aktivieren", "Enable verbose debug logging in Streamer.bot log", "Activar registro de depuración detallado en Streamer.bot", "Activer les logs de débogage détaillés dans Streamer.bot", "Ativar log de depuração detalhado no Streamer.bot", "Streamer.bot günlüğünde ayrıntılı hata ayıklamayı etkinleştir", "Uitgebreide debug-logging in Streamer.bot-log inschakelen", "Włącz szczegółowe logowanie debugowania w Streamer.bot" },
        ["sys_btn_plugin_dir"] = new[] { "📂 Plugin-Ordner", "📂 Plugin Folder", "📂 Carpeta Plugin", "📂 Dossier Plugin", "📂 Pasta do Plugin", "📂 Eklenti Klasörü", "📂 Pluginmap", "📂 Folder wtyczki" },
        ["sys_btn_data_dir"] = new[] { "📁 Data-Ordner", "📁 Data Folder", "📁 Carpeta Data", "📁 Dossier Data", "📁 Pasta Data", "📁 Veri Klasörü", "📁 Datamap", "📁 Folder Data" },
        ["sys_btn_backups_dir"] = new[] { "🗂 Backups-Ordner", "🗂 Backups Folder", "🗂 Carpeta Backups", "🗂 Dossier Backups", "🗂 Pasta Backups", "🗂 Yedekler Klasörü", "🗂 Back-upmap", "🗂 Folder kopii" },
        ["sys_btn_migrate"] = new[] { "📋 Legacy-Migration", "📋 Legacy Migration", "📋 Migración Legacy", "📋 Migration Legacy", "📋 Migração Legacy", "📋 Eski Veri Aktarımı", "📋 Legacy-migratie", "📋 Migracja Legacy" },

        // Tab 6: Changelog
        ["chg_title"] = new[] { "📜 CHANGELOG (GITHUB)", "📜 CHANGELOG (GITHUB)", "📜 HISTORIAL (GITHUB)", "📜 CHANGELOG (GITHUB)", "📜 CHANGELOG (GITHUB)", "📜 DEĞİŞİKLİKLER (GITHUB)", "📜 CHANGELOG (GITHUB)", "📜 HISTORIA ZMIAN (GITHUB)" },
        ["chg_btn_refresh"] = new[] { "🔄 Neu laden", "🔄 Refresh", "🔄 Actualizar", "🔄 Actualiser", "🔄 Atualizar", "🔄 Yenile", "🔄 Vernieuwen", "🔄 Odśwież" }
    };

    protected string UiText(string key, string lang)
    {
        if (string.IsNullOrEmpty(key)) return "";
        int idx = GetGuiLangIndex(ResolveGuiLanguage(lang));
        string[] row;
        if (GuiTexts.TryGetValue(key, out row) && row != null)
        {
            if (idx >= 0 && idx < row.Length && !string.IsNullOrEmpty(row[idx])) return row[idx];
            if (row.Length > 1 && !string.IsNullOrEmpty(row[1])) return row[1];
            if (row.Length > 0 && !string.IsNullOrEmpty(row[0])) return row[0];
        }
        return key;
    }

    protected string UiTextFmt(string key, string lang, params object[] args)
    {
        string tpl = UiText(key, lang);
        if (args == null || args.Length == 0) return tpl;
        try { return string.Format(CultureInfo.InvariantCulture, tpl, args); }
        catch { return tpl; }
    }

    private void ApplyGuiLanguageToTree(DependencyObject root, string uiLang)
    {
        if (root == null) return;
        FrameworkElement fe = root as FrameworkElement;
        if (fe != null && fe.Tag is string tagStr && tagStr.StartsWith("i18n:", StringComparison.Ordinal))
        {
            string spec = tagStr.Substring(5);
            string textKey = spec;
            string tipKey = null;
            int sep = spec.IndexOf("|tip:", StringComparison.Ordinal);
            if (sep >= 0)
            {
                textKey = spec.Substring(0, sep);
                tipKey = spec.Substring(sep + 5);
            }
            if (!string.IsNullOrEmpty(textKey))
            {
                string localized = UiText(textKey, uiLang);
                TextBlock tb = fe as TextBlock;
                if (tb != null) tb.Text = localized;
                else
                {
                    ContentControl cc = fe as ContentControl;
                    if (cc != null) cc.Content = localized;
                }
            }
            if (!string.IsNullOrEmpty(tipKey))
                fe.ToolTip = UiText(tipKey, uiLang);
        }

        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            DependencyObject dep = child as DependencyObject;
            if (dep != null)
                ApplyGuiLanguageToTree(dep, uiLang);
        }
    }

    private string GetLanguage()
    {
        string argLang = GetArgString("musicLanguage");
        if (!string.IsNullOrEmpty(argLang))
        {
            string normalizedArg = NormalizeLanguage(argLang);
            SetVar(VarLanguage, normalizedArg);
            return normalizedArg;
        }
        if (HasSettingsFile())
        {
            PluginSettings s = LoadSettings();
            if (s != null && !string.IsNullOrEmpty(s.Language))
                return NormalizeLanguage(s.Language);
        }
        string globalLang = GetGlobalStringRaw(VarLanguage);
        return !string.IsNullOrEmpty(globalLang) ? NormalizeLanguage(globalLang) : DetectSystemLanguage();
    }

    private string NormalizeLanguage(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return DetectSystemLanguage();
        string s = raw.Trim().ToLowerInvariant().Replace("_", "-");
        switch (s)
        {
            case "custom": case "eigen": case "benutzerdefiniert": return "custom";
            case "de": case "german": case "deutsch": case "deu": return "de";
            case "en": case "english": case "eng": return "en";
            case "es": case "spanish": case "espanol": case "español": case "esp": return "es";
            case "fr": case "french": case "francais": case "français": case "fra": return "fr";
            case "pt": case "pt-br": case "ptbr": case "portuguese": case "portugues": case "português": case "por": return "pt-br";
            case "tr": case "turkish": case "turkce": case "türkçe": case "tur": return "tr";
            case "nl": case "dutch": case "nederlands": case "nld": return "nl";
            case "pl": case "polish": case "polski": case "pol": return "pl";
            default: return "en";
        }
    }

    private string Msg(string key, string lang)
    {
        string normalized = NormalizeLanguage(lang);
        if (normalized == "custom")
        {
            if (HasSettingsFile())
            {
                PluginSettings settings = LoadSettings();
                if (settings != null && settings.CustomMessages != null &&
                    settings.CustomMessages.TryGetValue(key, out string jsonVal) &&
                    !string.IsNullOrEmpty(jsonVal))
                {
                    return jsonVal;
                }
            }
            string savedVal = GetGlobalStringPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(savedVal)) return savedVal;
            return GetBuiltInMessage(key, "en");
        }
        return GetBuiltInMessage(key, normalized);
    }

    private string GetBuiltInMessage(string key, string lang)
    {
        switch (lang)
        {
            case "de": return GetMessagesDe(key);
            case "es": return GetMessagesEs(key);
            case "fr": return GetMessagesFr(key);
            case "pt-br": return GetMessagesPtBr(key);
            case "tr": return GetMessagesTr(key);
            case "nl": return GetMessagesNl(key);
            case "pl": return GetMessagesPl(key);
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesDe(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, du hast keine Berechtigung für diesen Musik-Befehl!";
            case "MsgRequestUsage": return "🎵 %user%, nutze: !sr <Songname oder Spotify/Tidal/YouTube/Amazon-Link>";
            case "MsgRequestAdded": return "🎵 %user% hat \"%track%\" [%provider%] auf Platz #%pos% in die Warteschlange eingereiht!";
            case "MsgTrackNotFound": return "⚠️ %user%, kein passender Song gefunden.";
            case "MsgSpotifyMatchNotFound": return "⚠️ %user%, dieser Song konnte nicht eindeutig auf Spotify gefunden werden (Request abgelehnt).";
            case "MsgTrackTooLong": return "⏳ %user%, der Song ist zu lang (max. %maxDuration%).";
            case "MsgTrackDuplicate": return "🔁 %user%, dieser Song ist bereits in der Warteschlange oder läuft gerade!";
            case "MsgTrackBlacklisted": return "🚫 %user%, dieser Song oder Künstler steht auf der Blacklist.";
            case "MsgTrackExplicitBlocked": return "🚫 %user%, explizite Songs sind aktuell deaktiviert.";
            case "MsgQueueFull": return "📋 %user%, die Warteschlange ist voll (max. %maxQueue% Songs).";
            case "MsgUserLimitReached": return "📋 %user%, du hast bereits %maxUser% Songs in der Warteschlange.";
            case "MsgCooldownActive": return "⏱️ %user%, bitte warte kurz vor deinem nächsten Song-Request.";
            case "MsgQueueDisabled": return "🔇 %user%, Song-Requests sind aktuell deaktiviert.";
            case "MsgQueueEnabledNow": return "✅ %user% hat die Musik-Warteschlange aktiviert!";
            case "MsgQueueDisabledNow": return "🔇 %user% hat die Musik-Warteschlange deaktiviert.";
            case "MsgTrackSkipped": return "⏭️ %user% hat den aktuellen Song übersprungen!";
            case "MsgVoteSkipDisabled": return "⚠️ Vote-Skip ist aktuell deaktiviert.";
            case "MsgVoteSkipAlready": return "🗳️ %user%, du hast bereits abgestimmt (%votes%/%needed%).";
            case "MsgVoteSkipProgress": return "🗳️ %user% stimmt für Skip (%votes%/%needed%)!";
            case "MsgVoteSkipPassed": return "⏭️ Vote-Skip erfolgreich (%needed% Stimmen) — nächster Song!";
            case "MsgNothingPlaying": return "🔇 Aktuell wird keine Musik erkannt.";
            case "MsgNowPlaying": return "🎶 Aktuell läuft: %track% [%provider%]%requester%";
            case "MsgQueueEmpty": return "📋 Die Musik-Warteschlange ist aktuell leer.";
            case "MsgQueueList": return "📋 Warteschlange (%count%): %items%";
            case "MsgWrongSongRemoved": return "🗑️ %user% hat \"%track%\" aus der Warteschlange entfernt.";
            case "MsgWrongSongNone": return "⚠️ %user%, du hast aktuell keinen Song in der Warteschlange.";
            case "MsgQueueCleared": return "🧹 %user% hat die Warteschlange geleert (%count% Songs entfernt).";
            case "MsgPlaybackResumed": return "▶️ %user% hat die Wiedergabe fortgesetzt.";
            case "MsgPlaybackPaused": return "⏸️ %user% hat die Wiedergabe pausiert.";
            case "MsgPlayerControlFailed": return "⚠️ %user%, kein aktiver Player konnte gesteuert werden.";
            case "MsgUpdateAvailable": return "🔔 Music Controller-Update verfügbar! Aktuell: v%currentVersion% → Neu: v%latestVersion% | %url%";
            case "MsgUpdateUpToDate": return "✅ Music Controller ist auf dem neuesten Stand (v%currentVersion%).";
            case "MsgUpdateCheckFailed": return "⚠️ Update-Prüfung fehlgeschlagen (aktuell: v%currentVersion%). Details im Streamer.bot-Log.";
            case "MsgUpdateDenied": return "❌ %user%, nur der Broadcaster darf den Update-Check ausführen!";
            case "MsgUpdateDownloadSuccess": return "📦 Update v%latestVersion% gespeichert (%filePath%) & in die Zwischenablage kopiert! In Streamer.bot: Import → Strg+V → Import.";
            case "MsgUpdateDownloadFileOnly": return "📦 Update v%latestVersion% gespeichert unter: %filePath% (Inhalt kopieren → Streamer.bot → Import).";
            case "MsgUpdateDownloadFailed": return "❌ Download von Update v%latestVersion% fehlgeschlagen. Details im Streamer.bot-Log.";
            case "MsgUpdateDownloadDenied": return "❌ %user%, nur der Broadcaster darf das Update herunterladen!";
            default: return "";
        }
    }

    private string GetMessagesEn(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, you don't have permission for this music command!";
            case "MsgRequestUsage": return "🎵 %user%, usage: !sr <song name or Spotify/Tidal/YouTube/Amazon link>";
            case "MsgRequestAdded": return "🎵 %user% added \"%track%\" [%provider%] to the queue at #%pos%!";
            case "MsgTrackNotFound": return "⚠️ %user%, no matching track found.";
            case "MsgSpotifyMatchNotFound": return "⚠️ %user%, that track could not be reliably matched on Spotify (request rejected).";
            case "MsgTrackTooLong": return "⏳ %user%, that track is too long (max %maxDuration%).";
            case "MsgTrackDuplicate": return "🔁 %user%, that track is already queued or currently playing!";
            case "MsgTrackBlacklisted": return "🚫 %user%, that track or artist is blacklisted.";
            case "MsgTrackExplicitBlocked": return "🚫 %user%, explicit tracks are currently disabled.";
            case "MsgQueueFull": return "📋 %user%, the queue is full (max %maxQueue% tracks).";
            case "MsgUserLimitReached": return "📋 %user%, you already have %maxUser% tracks in the queue.";
            case "MsgCooldownActive": return "⏱️ %user%, please wait before requesting another song.";
            case "MsgQueueDisabled": return "🔇 %user%, song requests are currently closed.";
            case "MsgQueueEnabledNow": return "✅ %user% enabled the music queue!";
            case "MsgQueueDisabledNow": return "🔇 %user% disabled the music queue.";
            case "MsgTrackSkipped": return "⏭️ %user% skipped the current track!";
            case "MsgVoteSkipDisabled": return "⚠️ Vote-skip is currently disabled.";
            case "MsgVoteSkipAlready": return "🗳️ %user%, you already voted to skip (%votes%/%needed%).";
            case "MsgVoteSkipProgress": return "🗳️ %user% voted to skip (%votes%/%needed%)!";
            case "MsgVoteSkipPassed": return "⏭️ Vote-skip passed (%needed% votes) — skipping track!";
            case "MsgNothingPlaying": return "🔇 No music is currently detected.";
            case "MsgNowPlaying": return "🎶 Now playing: %track% [%provider%]%requester%";
            case "MsgQueueEmpty": return "📋 The music queue is currently empty.";
            case "MsgQueueList": return "📋 Queue (%count%): %items%";
            case "MsgWrongSongRemoved": return "🗑️ %user% removed \"%track%\" from the queue.";
            case "MsgWrongSongNone": return "⚠️ %user%, you don't have any songs in the queue.";
            case "MsgQueueCleared": return "🧹 %user% cleared the queue (%count% tracks removed).";
            case "MsgPlaybackResumed": return "▶️ %user% resumed playback.";
            case "MsgPlaybackPaused": return "⏸️ %user% paused playback.";
            case "MsgPlayerControlFailed": return "⚠️ %user%, could not control any active player.";
            case "MsgUpdateAvailable": return "🔔 Music Controller update available! Current: v%currentVersion% → Latest: v%latestVersion% | %url%";
            case "MsgUpdateUpToDate": return "✅ Music Controller is up to date (v%currentVersion%).";
            case "MsgUpdateCheckFailed": return "⚠️ Update check failed (current: v%currentVersion%). Check Streamer.bot logs.";
            case "MsgUpdateDenied": return "❌ %user%, only the broadcaster can run the update check!";
            case "MsgUpdateDownloadSuccess": return "📦 Update v%latestVersion% saved (%filePath%) & copied to clipboard! Streamer.bot: Import → Ctrl+V → Import.";
            case "MsgUpdateDownloadFileOnly": return "📦 Update v%latestVersion% saved to: %filePath% (copy contents → Streamer.bot → Import).";
            case "MsgUpdateDownloadFailed": return "❌ Failed to download update v%latestVersion%. Check Streamer.bot logs.";
            case "MsgUpdateDownloadDenied": return "❌ %user%, only the broadcaster can download updates!";
            default: return GetMessagesDe(key);
        }
    }

    private string GetMessagesEs(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, no tienes permiso para este comando de música.";
            case "MsgRequestAdded": return "🎵 ¡%user% añadió \"%track%\" [%provider%] a la cola (#%pos%)!";
            case "MsgNowPlaying": return "🎶 Sonando ahora: %track% [%provider%]%requester%";
            case "MsgTrackSkipped": return "⏭️ ¡%user% saltó la canción actual!";
            case "MsgQueueEmpty": return "📋 La cola de música está vacía.";
            case "MsgUpdateDenied": return "❌ %user%, ¡solo el broadcaster puede comprobar actualizaciones!";
            case "MsgUpdateDownloadDenied": return "❌ %user%, ¡solo el broadcaster puede descargar actualizaciones!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesFr(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, vous n'avez pas la permission pour cette commande musicale !";
            case "MsgRequestAdded": return "🎵 %user% a ajouté \"%track%\" [%provider%] à la file (#%pos%) !";
            case "MsgNowPlaying": return "🎶 En cours : %track% [%provider%]%requester%";
            case "MsgTrackSkipped": return "⏭️ %user% a passé le morceau actuel !";
            case "MsgQueueEmpty": return "📋 La file d'attente musicale est vide.";
            case "MsgUpdateDenied": return "❌ %user%, seul le broadcaster peut vérifier les mises à jour !";
            case "MsgUpdateDownloadDenied": return "❌ %user%, seul le broadcaster peut télécharger les mises à jour !";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesPtBr(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, você não tem permissão para este comando de música!";
            case "MsgRequestAdded": return "🎵 %user% adicionou \"%track%\" [%provider%] à fila (#%pos%)!";
            case "MsgNowPlaying": return "🎶 Tocando agora: %track% [%provider%]%requester%";
            case "MsgTrackSkipped": return "⏭️ %user% pulou a música atual!";
            case "MsgQueueEmpty": return "📋 A fila de música está vazia.";
            case "MsgUpdateDenied": return "❌ %user%, apenas o broadcaster pode verificar atualizações!";
            case "MsgUpdateDownloadDenied": return "❌ %user%, apenas o broadcaster pode baixar atualizações!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesTr(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, bu müzik komutu için yetkiniz yok!";
            case "MsgRequestAdded": return "🎵 %user%, \"%track%\" [%provider%] şarkısını sıraya (#%pos%) ekledi!";
            case "MsgNowPlaying": return "🎶 Şu an çalıyor: %track% [%provider%]%requester%";
            case "MsgTrackSkipped": return "⏭️ %user% mevcut şarkıyı atladı!";
            case "MsgQueueEmpty": return "📋 Müzik sırası şu an boş.";
            case "MsgUpdateDenied": return "❌ %user%, güncelleme kontrolünü sadece yayıncı çalıştırabilir!";
            case "MsgUpdateDownloadDenied": return "❌ %user%, güncellemeleri sadece yayıncı indirebilir!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesNl(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, je hebt geen rechten voor dit muziekcommando!";
            case "MsgRequestAdded": return "🎵 %user% heeft \"%track%\" [%provider%] toegevoegd aan de wachtrij (#%pos%)!";
            case "MsgNowPlaying": return "🎶 Nu aan het spelen: %track% [%provider%]%requester%";
            case "MsgTrackSkipped": return "⏭️ %user% heeft het huidige nummer overgeslagen!";
            case "MsgQueueEmpty": return "📋 De muziekwachtrij is momenteel leeg.";
            case "MsgUpdateDenied": return "❌ %user%, alleen de broadcaster mag op updates controleren!";
            case "MsgUpdateDownloadDenied": return "❌ %user%, alleen de broadcaster mag updates downloaden!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesPl(string key)
    {
        switch (key)
        {
            case "MsgPermissionDenied": return "❌ %user%, nie masz uprawnień do tej komendy muzycznej!";
            case "MsgRequestAdded": return "🎵 %user% dodał(a) \"%track%\" [%provider%] do kolejki (#%pos%)!";
            case "MsgNowPlaying": return "🎶 Teraz gra: %track% [%provider%]%requester%";
            case "MsgTrackSkipped": return "⏭️ %user% pominął(ęła) bieżący utwór!";
            case "MsgQueueEmpty": return "📋 Kolejka muzyki jest obecnie pusta.";
            case "MsgUpdateDenied": return "❌ %user%, tylko streamer może sprawdzać aktualizacje!";
            case "MsgUpdateDownloadDenied": return "❌ %user%, tylko streamer może pobierać aktualizacje!";
            default: return GetMessagesEn(key);
        }
    }

    // =========================================================================
    // 13. DUAL-CHANNEL GITHUB UPDATER & CHANGELOG
    // =========================================================================
    private string NormalizeUpdateChannel(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return DefaultUpdateChannel;
        string s = raw.Trim().ToLowerInvariant();
        if (s == "stable" || s == "release" || s == "main") return "stable";
        if (s == "dev" || s == "beta") return "dev";
        return DefaultUpdateChannel;
    }

    private string GetEffectiveUpdateChannel(string channelOverride = null)
    {
        if (!string.IsNullOrWhiteSpace(channelOverride))
            return NormalizeUpdateChannel(channelOverride);
        PluginSettings settings = LoadSettings();
        return NormalizeUpdateChannel(settings.UpdateChannel);
    }

    private string ReadGitHubToken()
    {
        string fileTok = ReadSecretFile(GitHubTokenFileName);
        if (!string.IsNullOrEmpty(fileTok)) return fileTok;
        try
        {
            string envTok = StripControlChars(Environment.GetEnvironmentVariable(GitHubTokenEnvVar) ?? "").Trim();
            if (!string.IsNullOrEmpty(envTok)) return envTok;
            string pcTokenPath = Path.Combine(GetStreamerBotBaseDirectory(), PluginsRootFolderName, "sbot_plugin_center", PluginDataFolderName, GitHubTokenFileName);
            if (File.Exists(pcTokenPath))
            {
                string raw = StripControlChars(File.ReadAllText(pcTokenPath, Encoding.UTF8)).Trim();
                if (raw.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
                {
                    if (TryUnprotectSecretDpapi(raw, out string dec) && !string.IsNullOrWhiteSpace(dec))
                        return StripControlChars(dec).Trim();
                }
                else if (!string.IsNullOrWhiteSpace(raw))
                {
                    return raw;
                }
            }
        }
        catch { }
        return "";
    }

    protected virtual string HttpGetBounded(string url, string allowedHost, string acceptHeader, int timeoutMs, int maxBytes)
    {
        string token = ReadGitHubToken();
        string[] hosts = new string[] { allowedHost, "*.githubusercontent.com" };
        string body = HttpSendBounded(url, "GET", hosts, token, null, null, acceptHeader, timeoutMs, maxBytes, out int sc, addGitHubHeaders: true);
        if (sc < 200 || sc >= 300)
            throw new InvalidOperationException("GitHub HTTP " + sc);
        return body;
    }

    private static string ValidateReleaseUrl(string rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl)) return GitHubReleasesFallbackUrl;
        if (Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out Uri uri) &&
            string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
            uri.AbsoluteUri.StartsWith(GitHubReleaseUrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsoluteUri;
        }
        return GitHubReleasesFallbackUrl;
    }

    private static string ExtractCleanVersion(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim().TrimStart('v', 'V');
        int dash = s.IndexOf('-');
        if (dash > 0) s = s.Substring(0, dash);
        return StrictCleanVersionRegex.IsMatch(s) ? s : "";
    }

    private static int CompareSemVer(string a, string b)
    {
        string ca = ExtractCleanVersion(a);
        string cb = ExtractCleanVersion(b);
        if (string.IsNullOrEmpty(ca) || string.IsNullOrEmpty(cb)) return 0;
        if (Version.TryParse(ca, out Version va) && Version.TryParse(cb, out Version vb))
            return va.CompareTo(vb);
        return string.Compare(ca, cb, StringComparison.OrdinalIgnoreCase);
    }

    private bool IsManualUpdateRateLimited()
    {
        string lastIso = GetGlobalStringRaw(VarLastManualUpdateIso);
        if (TryParseIsoUtc(lastIso, out DateTime lastDt))
            return (GetUtcNow() - lastDt).TotalSeconds < ManualUpdateCooldownSeconds;
        return false;
    }

    private void ParseUpdateDownloadFlags(string rawInput, out bool forceDownload, out bool fullImport, out string channelOverride)
    {
        forceDownload = false;
        fullImport = false;
        channelOverride = null;
        string[] tokens = (rawInput ?? "").ToLowerInvariant().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            if (tokens[i] == "force") forceDownload = true;
            else if (tokens[i] == "full" || tokens[i] == "import") fullImport = true;
            else if (tokens[i] == "stable" || tokens[i] == "dev") channelOverride = tokens[i];
        }
    }

    public bool CheckForUpdate()
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            PluginSettings settings = LoadSettings();
            if (!settings.CheckForUpdates) return true;
            string lastIso = GetGlobalStringRaw(VarLastUpdateCheckIso);
            if (TryParseIsoUtc(lastIso, out DateTime lastDt) && (GetUtcNow() - lastDt).TotalHours < UpdateCheckIntervalHours)
                return true;
            RunUpdateCheck(GetLanguage(), isManualCommand: false, channelOverride: null);
        }
        catch (Exception ex) { CPH.LogError($"{LogTag} CheckForUpdate error: {SanitizeLogText(ex.Message)}"); }
        return true;
    }

    public bool CheckUpdateManual()
    {
        try
        {
            string lang = GetLanguage();
            if (!HasBroadcasterPermission(out string userName))
            {
                SafeSendMessage(Msg("MsgUpdateDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }
            if (IsManualUpdateRateLimited()) return true;
            ParseUpdateDownloadFlags(GetArgString("rawInput"), out bool _, out bool _, out string chan);
            SetVar(VarLastManualUpdateIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
            RunUpdateCheck(lang, isManualCommand: true, channelOverride: chan);
        }
        catch (Exception ex) { CPH.LogError($"{LogTag} CheckUpdateManual error: {SanitizeLogText(ex.Message)}"); }
        return true;
    }

    public bool DownloadUpdate()
    {
        try
        {
            string lang = GetLanguage();
            ParseUpdateDownloadFlags(GetArgString("rawInput"), out bool force, out bool full, out string chan);
            bool allowDowngrade = string.Equals(chan, "stable", StringComparison.OrdinalIgnoreCase);
            HandleGetUpdateCommand(lang, force, full, chan, allowDowngrade, out string _, out string _, out bool _);
        }
        catch (Exception ex) { CPH.LogError($"{LogTag} DownloadUpdate error: {SanitizeLogText(ex.Message)}"); }
        return true;
    }

    private bool CheckRemoteUpdateInfo(string channel, out string remoteLabel, out string remoteRef, out string remoteUrl, out bool updateAvailable, out string errorMsg)
    {
        remoteLabel = "";
        remoteRef = "";
        remoteUrl = channel == "dev" ? GitHubDevBranchUrl : GitHubReleasesFallbackUrl;
        updateAvailable = false;
        errorMsg = "";
        try
        {
            if (channel == "dev")
            {
                string json = HttpGetBounded(GitHubDevCommitUrl, "api.github.com", "application/vnd.github+json", UpdateCheckTimeoutMs, MaxReleaseJsonBytes);
                JObject obj = JObject.Parse(json);
                string sha = (obj["sha"]?.ToString() ?? "").Trim();
                if (!StrictCommitShaRegex.IsMatch(sha))
                {
                    errorMsg = "Ungültiger Commit-SHA.";
                    return false;
                }
                string shortSha = sha.Substring(0, 7);
                remoteRef = sha;
                remoteLabel = "v" + ScriptVersion + " • Commit " + shortSha + " (DEV)";
                remoteUrl = ValidateReleaseUrl(obj["html_url"]?.ToString() ?? GitHubDevBranchUrl);
                string installedSha = !string.IsNullOrEmpty(BuiltDevSha) ? BuiltDevSha : GetGlobalStringRaw(VarInstalledDevSha);
                installedSha = (installedSha ?? "").Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(installedSha))
                {
                    try
                    {
                        string updDir = GetUpdatesDirectory();
                        if (Directory.Exists(updDir))
                        {
                            string latestDir = null;
                            DateTime latestWt = DateTime.MinValue;
                            string[] dirs = Directory.GetDirectories(updDir, "dev-*");
                            for (int di = 0; di < dirs.Length; di++)
                            {
                                DateTime wt = Directory.GetLastWriteTimeUtc(dirs[di]);
                                if (wt > latestWt) { latestWt = wt; latestDir = Path.GetFileName(dirs[di]); }
                            }
                            if (!string.IsNullOrEmpty(latestDir) && latestDir.Length > 4)
                                installedSha = latestDir.Substring(4).Trim().ToLowerInvariant();
                        }
                    }
                    catch { }
                }
                if (installedSha.StartsWith("dev-", StringComparison.Ordinal)) installedSha = installedSha.Substring(4).Trim();
                if (installedSha.Length > 7) installedSha = installedSha.Substring(0, 7);
                updateAvailable = string.IsNullOrEmpty(installedSha) || !string.Equals(installedSha, shortSha, StringComparison.OrdinalIgnoreCase);
                SetVar(VarLatestDevSha, shortSha);
            }
            else
            {
                string json = HttpGetBounded(GitHubLatestReleaseUrl, "api.github.com", "application/vnd.github+json", UpdateCheckTimeoutMs, MaxReleaseJsonBytes);
                JObject obj = JObject.Parse(json);
                string tag = (obj["tag_name"]?.ToString() ?? "").Trim();
                if (!StrictTagNameRegex.IsMatch(tag))
                {
                    errorMsg = "Ungültiger Release-Tag.";
                    return false;
                }
                remoteRef = tag;
                string clean = ExtractCleanVersion(tag);
                remoteLabel = "v" + clean + " (STABLE)";
                remoteUrl = ValidateReleaseUrl(obj["html_url"]?.ToString() ?? GitHubReleasesFallbackUrl);
                updateAvailable = CompareSemVer(clean, ScriptVersion) > 0;
                SetVar(VarLatestVersion, clean);
            }
            SetVar(VarUpdateAvailable, updateAvailable ? "true" : "false");
            SetVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
            return true;
        }
        catch (Exception ex)
        {
            errorMsg = SanitizeLogText(ex.Message);
            return false;
        }
    }

    private void RunUpdateCheck(string lang, bool isManualCommand, string channelOverride)
    {
        string channel = GetEffectiveUpdateChannel(channelOverride);
        if (!CheckRemoteUpdateInfo(channel, out string remoteLabel, out string _, out string remoteUrl, out bool avail, out string err))
        {
            if (isManualCommand)
                SafeSendMessage(Msg("MsgUpdateCheckFailed", lang).Replace("%currentVersion%", ScriptVersion));
            return;
        }
        if (avail)
        {
            PluginSettings s = LoadSettings();
            if (isManualCommand || s.UpdateNotifyChat)
            {
                SafeSendMessage(Msg("MsgUpdateAvailable", lang)
                    .Replace("%currentVersion%", ScriptVersion)
                    .Replace("%latestVersion%", remoteLabel)
                    .Replace("%url%", remoteUrl));
            }
        }
        else if (isManualCommand)
        {
            SafeSendMessage(Msg("MsgUpdateUpToDate", lang).Replace("%currentVersion%", ScriptVersion));
        }
    }

    private static string ComputeSha256Hex(byte[] data)
    {
        using (var sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(data);
            var sb = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
                sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }

    private bool HandleGetUpdateCommand(string lang, bool forceDownload, bool fullImport, string channelOverride, bool allowDowngrade, out string savedPath, out string downloadedContent, out bool copiedClipboard, bool fromGui = false)
    {
        savedPath = "";
        downloadedContent = "";
        copiedClipboard = false;

        if (!fromGui && !HasBroadcasterPermission(out string userName))
        {
            SafeSendMessage(Msg("MsgUpdateDownloadDenied", lang).Replace("%user%", SanitizeUserName(userName)));
            return false;
        }

        string channel = GetEffectiveUpdateChannel(channelOverride);
        if (!CheckRemoteUpdateInfo(channel, out string remoteLabel, out string remoteRef, out string _, out bool avail, out string err))
        {
            if (!fromGui)
                SafeSendMessage(Msg("MsgUpdateDownloadFailed", lang).Replace("%latestVersion%", channel));
            return false;
        }

        if (!avail && !forceDownload && !allowDowngrade)
        {
            if (!fromGui)
                SafeSendMessage(Msg("MsgUpdateUpToDate", lang).Replace("%currentVersion%", ScriptVersion));
            return false;
        }

        try
        {
            string fileName = fullImport ? "import.sb" : "update.sb";
            string rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, remoteRef, fileName);
            string sbContent = HttpGetBounded(rawUrl, "raw.githubusercontent.com", "text/plain", UpdateDownloadTimeoutMs, MaxImportDownloadBytes).Trim();

            if (!sbContent.StartsWith("U0JBRR+LCAAAAAAA", StringComparison.Ordinal))
                throw new InvalidOperationException("Downloaded .sb payload has invalid header.");

            if (RequireSha256Verification)
            {
                string sumsUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, remoteRef, Sha256SumsFileName);
                string sumsText = HttpGetBounded(sumsUrl, "raw.githubusercontent.com", "text/plain", UpdateDownloadTimeoutMs, MaxSha256SumsBytes);
                string expectedHash = "";
                string[] lines = sumsText.Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] parts = lines[i].Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && string.Equals(parts[1].TrimStart('*'), fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        expectedHash = parts[0].ToLowerInvariant();
                        break;
                    }
                }
                string actualHash = ComputeSha256Hex(Encoding.UTF8.GetBytes(sbContent));
                bool shaMatched = !string.IsNullOrEmpty(expectedHash) && (
                    string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase) ||
                    (!sbContent.EndsWith("\n", StringComparison.Ordinal) && string.Equals(expectedHash, ComputeSha256Hex(Encoding.UTF8.GetBytes(sbContent + "\n")), StringComparison.OrdinalIgnoreCase)) ||
                    string.Equals(expectedHash, ComputeSha256Hex(Encoding.UTF8.GetBytes(sbContent.Trim())), StringComparison.OrdinalIgnoreCase));
                if (!shaMatched)
                    throw new InvalidOperationException("SHA256SUMS verification failed for " + fileName);
            }

            string folderName = channel == "dev"
                ? "dev-" + remoteRef.Substring(0, 7)
                : ExtractCleanVersion(remoteRef);
            if (!StrictUpdateFolderNameRegex.IsMatch(folderName))
                throw new InvalidOperationException("Invalid update folder name.");

            // Flat update path: plugins\sbot_music\updates\<ver|dev-sha>\<file>
            string targetDir = Path.Combine(GetUpdatesDirectory(), folderName);
            Directory.CreateDirectory(targetDir);
            savedPath = Path.Combine(targetDir, fileName);
            File.WriteAllText(savedPath, sbContent, new UTF8Encoding(false));
            downloadedContent = sbContent;

            if (channel == "dev")
            {
                string shortSha = remoteRef.Substring(0, 7).ToLowerInvariant();
                SetVar(VarInstalledDevSha, shortSha);
                SetVar(VarLatestDevSha, shortSha);
                SetVar(VarLastDownloadedDevSha, shortSha);
            }
            else
            {
                SetVar(VarInstalledDevSha, "");
            }
            SetVar(VarUpdateAvailable, "false");
            SetVar(VarUpdateChannel, channel);

            bool copiedOk = false;
            try
            {
                Thread sta = new Thread((ThreadStart)delegate
                {
                    try { Clipboard.SetText(sbContent); copiedOk = true; } catch { }
                });
                sta.SetApartmentState(ApartmentState.STA);
                sta.Start();
                sta.Join(1500);
            }
            catch { }
            copiedClipboard = copiedOk;

            if (!fromGui)
            {
                string msgKey = copiedClipboard ? "MsgUpdateDownloadSuccess" : "MsgUpdateDownloadFileOnly";
                SafeSendMessage(Msg(msgKey, lang)
                    .Replace("%latestVersion%", remoteLabel)
                    .Replace("%filePath%", FormatChatSafePath(savedPath)));
            }
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Update download failed: {SanitizeLogText(ex.Message)}");
            if (!fromGui)
                SafeSendMessage(Msg("MsgUpdateDownloadFailed", lang).Replace("%latestVersion%", remoteLabel));
            return false;
        }
    }

    private string FormatIsoLocalShort(string rawIso)
    {
        if (TryParseIsoUtc(rawIso, out DateTime dt))
            return dt.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        return !string.IsNullOrEmpty(rawIso) && rawIso.Length >= 10 ? rawIso.Substring(0, 10) : "";
    }

    private List<ChangelogEntry> FetchRepositoryChangelog(string mode, bool forceRefresh, out string errorMsg)
    {
        errorMsg = "";
        bool isDev = !string.Equals(mode, "stable", StringComparison.OrdinalIgnoreCase);
        string cacheKey = isDev ? "dev" : "stable";

        lock (StateLock)
        {
            if (!forceRefresh && ChangelogCache.TryGetValue(cacheKey, out List<ChangelogEntry> cached) && cached != null)
                return cached;
        }

        var items = new List<ChangelogEntry>();
        string apiUrl = isDev ? GitHubDevCommitsListUrl : GitHubReleasesListUrl;
        try
        {
            string json = HttpGetBounded(apiUrl, "api.github.com", "application/vnd.github+json", UpdateDownloadTimeoutMs, MaxChangelogJsonBytes);
            JArray arr = JArray.Parse(json);
            for (int i = 0; i < arr.Count; i++)
            {
                JObject obj = arr[i] as JObject;
                if (obj == null) continue;
                if (isDev)
                {
                    string sha = (obj["sha"]?.ToString() ?? "").Trim();
                    string shortSha = sha.Length >= 7 ? sha.Substring(0, 7) : sha;
                    string rawMsg = obj["commit"]?["message"]?.ToString() ?? "";
                    string dateRaw = obj["commit"]?["author"]?["date"]?.ToString() ?? "";
                    string[] lines = rawMsg.Replace("\r\n", "\n").Split('\n');
                    string title = lines.Length > 0 ? lines[0].Trim() : "(ohne Nachricht)";
                    items.Add(new ChangelogEntry
                    {
                        Badge = title.ToLowerInvariant().StartsWith("fix") ? "FIX" : (title.ToLowerInvariant().StartsWith("feat") ? "FEAT" : "CHORE"),
                        RefCode = shortSha,
                        DateText = FormatIsoLocalShort(dateRaw),
                        Title = title,
                        Details = lines.Length > 1 ? lines[1].Trim() : "",
                        Url = ValidateReleaseUrl(obj["html_url"]?.ToString() ?? GitHubDevCommitsWebUrl)
                    });
                }
                else
                {
                    if (obj["draft"] != null && obj["draft"].Value<bool>()) continue;
                    string tag = (obj["tag_name"]?.ToString() ?? "").Trim();
                    items.Add(new ChangelogEntry
                    {
                        Badge = "RELEASE",
                        RefCode = tag,
                        DateText = FormatIsoLocalShort(obj["published_at"]?.ToString() ?? ""),
                        Title = !string.IsNullOrEmpty(obj["name"]?.ToString()) ? obj["name"].ToString() : tag,
                        Details = (obj["body"]?.ToString() ?? "").Replace("\r\n", "\n").Trim(),
                        Url = ValidateReleaseUrl(obj["html_url"]?.ToString() ?? GitHubReleasesWebUrl)
                    });
                }
            }
            lock (StateLock) { ChangelogCache[cacheKey] = items; }
        }
        catch (Exception ex) { errorMsg = SanitizeLogText(ex.Message); }
        return items;
    }

    // =========================================================================
    // 14. NATIVE WPF + XAML DARK-MODE SETTINGS GUI (6-TAB STANDARD)
    // =========================================================================
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private static void TryEnableDarkTitleBar(IntPtr handle)
    {
        try
        {
            if (handle == IntPtr.Zero) return;
            int useDark = 1;
            if (DwmSetWindowAttribute(handle, 20, ref useDark, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, 19, ref useDark, sizeof(int));
        }
        catch { }
    }

    private ImageSource CreatePluginWindowIcon()
    {
        try
        {
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                var bodyBrush = new SolidColorBrush(Color.FromRgb(28, 28, 38));
                var purplePen = new Pen(new SolidColorBrush(Color.FromRgb(145, 70, 255)), 2.2);
                dc.DrawRoundedRectangle(bodyBrush, purplePen, new Rect(2, 2, 28, 28), 6, 6);

                var noteBrush = new SolidColorBrush(Color.FromRgb(106, 230, 255));
                var stemPen = new Pen(noteBrush, 2.4);
                dc.DrawLine(stemPen, new Point(14, 21), new Point(14, 10));
                dc.DrawLine(stemPen, new Point(23, 19), new Point(23, 8));
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(169, 112, 255)), 3.0), new Point(13, 10), new Point(24, 8));
                dc.DrawEllipse(noteBrush, null, new Point(11.5, 21.5), 3.3, 2.5);
                dc.DrawEllipse(noteBrush, null, new Point(20.5, 19.5), 3.3, 2.5);
            }
            var bmp = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    private void OpenDirectoryInExplorer(string dirPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dirPath)) return;
            Directory.CreateDirectory(dirPath);
            Process.Start(new ProcessStartInfo { FileName = dirPath, UseShellExecute = true });
        }
        catch (Exception ex) { CPH.LogWarn($"{LogTag} OpenDirectoryInExplorer error: {SanitizeLogText(ex.Message)}"); }
    }

    private PluginVarDescriptor[] GetKnownPluginVariables()
    {
        return new PluginVarDescriptor[]
        {
            new PluginVarDescriptor(VarQueueEnabled, "Queue", "bool", "true", "Aktiviert/deaktiviert die Song-Request-Warteschlange."),
            new PluginVarDescriptor(VarQueueCount, "Queue", "int", "0", "Aktuelle Anzahl Songs in der Warteschlange."),
            new PluginVarDescriptor(VarCurrentTitle, "Now Playing", "string", "", "Titel des aktuell erkannten Songs."),
            new PluginVarDescriptor(VarCurrentArtist, "Now Playing", "string", "", "Interpret des aktuell erkannten Songs."),
            new PluginVarDescriptor(VarCurrentProvider, "Now Playing", "string", "", "Erkannter Musik-Anbieter (spotify/tidal/youtube/amazon/smtc)."),
            new PluginVarDescriptor(VarIsPlaying, "Now Playing", "bool", "false", "Ob aktuell Musik abgespielt wird."),
            new PluginVarDescriptor(VarStateJson, "Now Playing", "string", "{}", "Aktueller JSON-Status für das Zelda BotW Now-Playing Widget."),
            new PluginVarDescriptor(VarLanguage, "System", "string", "de", "Aktive Plugin-Sprache (de, en, es, fr, pt-br, tr, nl, pl, custom)."),
            new PluginVarDescriptor(VarUpdateChannel, "Update", "string", DefaultUpdateChannel, "Aktiver Update-Kanal (stable oder dev)."),
            new PluginVarDescriptor(VarCheckForUpdates, "Update", "bool", "true", "Automatischer Update-Check beim Start."),
            new PluginVarDescriptor(VarUpdateNotifyChat, "Update", "bool", "true", "Chat-Benachrichtigung bei verfügbarem Update."),
            new PluginVarDescriptor(VarScriptVersion, "System", "string", ScriptVersion, "Installierte Script-Version.")
        };
    }

    public bool OpenSettingsGui()
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            LoadSettings();

            lock (UiLock)
            {
                if (ActiveSettingsWindow != null)
                {
                    try
                    {
                        ActiveSettingsWindow.Dispatcher.Invoke((Action)delegate
                        {
                            if (ActiveSettingsWindow.WindowState == WindowState.Minimized)
                                ActiveSettingsWindow.WindowState = WindowState.Normal;
                            ActiveSettingsWindow.Activate();
                            ActiveSettingsWindow.Topmost = true;
                            ActiveSettingsWindow.Topmost = false;
                        });
                        return true;
                    }
                    catch { ActiveSettingsWindow = null; }
                }
            }

            var uiThread = new Thread(RunSettingsGuiThread);
            uiThread.SetApartmentState(ApartmentState.STA);
            uiThread.IsBackground = true;
            uiThread.Start();
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error opening Settings GUI: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    private void RunSettingsGuiThread()
    {
        try
        {
            Window win = BuildSettingsWindow();
            lock (UiLock) { ActiveSettingsWindow = win; }
            win.Closed += delegate
            {
                lock (UiLock)
                {
                    if (ActiveSettingsWindow == win) ActiveSettingsWindow = null;
                }
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            };
            win.Show();
            Dispatcher.Run();
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} WPF Settings GUI error: {SanitizeLogText(ex.Message)}");
        }
    }

    private string BuildSettingsXaml()
    {
        return @"<Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
        xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
        Title=""Music Controller Settings""
        Width=""1060"" Height=""740"" MinWidth=""860"" MinHeight=""620""
        WindowStartupLocation=""CenterScreen""
        Background=""#1C1C23"" Foreground=""#F0F0F8"" FontFamily=""Segoe UI"" FontSize=""13"">
    <Window.Resources>
        <SolidColorBrush x:Key=""BgWindow"" Color=""#1C1C23""/>
        <SolidColorBrush x:Key=""BgHeader"" Color=""#16161C""/>
        <SolidColorBrush x:Key=""BgNav"" Color=""#191920""/>
        <SolidColorBrush x:Key=""BgCard"" Color=""#23232D""/>
        <SolidColorBrush x:Key=""BgInput"" Color=""#17171E""/>
        <SolidColorBrush x:Key=""BorderSubtle"" Color=""#323242""/>
        <SolidColorBrush x:Key=""BorderInput"" Color=""#3A3A4C""/>
        <SolidColorBrush x:Key=""AccentPurple"" Color=""#9146FF""/>
        <SolidColorBrush x:Key=""AccentHover"" Color=""#A970FF""/>
        <SolidColorBrush x:Key=""TextPrimary"" Color=""#F0F0F8""/>
        <SolidColorBrush x:Key=""TextMuted"" Color=""#9A9AB0""/>

        <Style x:Key=""CardStyle"" TargetType=""Border"">
            <Setter Property=""Background"" Value=""{StaticResource BgCard}""/>
            <Setter Property=""BorderBrush"" Value=""{StaticResource BorderSubtle}""/>
            <Setter Property=""BorderThickness"" Value=""1""/>
            <Setter Property=""CornerRadius"" Value=""8""/>
            <Setter Property=""Padding"" Value=""16""/>
        </Style>

        <Style x:Key=""SectionTitle"" TargetType=""TextBlock"">
            <Setter Property=""FontSize"" Value=""12""/>
            <Setter Property=""FontWeight"" Value=""Bold""/>
            <Setter Property=""Foreground"" Value=""#C49BFF""/>
            <Setter Property=""Margin"" Value=""0,0,0,10""/>
        </Style>

        <Style x:Key=""FieldLabel"" TargetType=""TextBlock"">
            <Setter Property=""FontSize"" Value=""12""/>
            <Setter Property=""Foreground"" Value=""#D0D0E2""/>
            <Setter Property=""Margin"" Value=""0,0,0,4""/>
            <Setter Property=""TextWrapping"" Value=""Wrap""/>
        </Style>

        <Style x:Key=""MutedHint"" TargetType=""TextBlock"">
            <Setter Property=""FontSize"" Value=""11.5""/>
            <Setter Property=""Foreground"" Value=""{StaticResource TextMuted}""/>
            <Setter Property=""TextWrapping"" Value=""Wrap""/>
        </Style>

        <Style x:Key=""DarkTextBox"" TargetType=""TextBox"">
            <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
            <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
            <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
            <Setter Property=""BorderThickness"" Value=""1""/>
            <Setter Property=""Padding"" Value=""8,6""/>
            <Setter Property=""MinHeight"" Value=""32""/>
            <Setter Property=""CaretBrush"" Value=""#FFFFFF""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""TextBox"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""5"">
                            <ScrollViewer x:Name=""PART_ContentHost"" Margin=""2,0""/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsKeyboardFocused"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""#9146FF""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""DarkPasswordBox"" TargetType=""PasswordBox"">
            <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
            <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
            <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
            <Setter Property=""BorderThickness"" Value=""1""/>
            <Setter Property=""Padding"" Value=""8,6""/>
            <Setter Property=""MinHeight"" Value=""32""/>
            <Setter Property=""CaretBrush"" Value=""#FFFFFF""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""PasswordBox"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""5"">
                            <ScrollViewer x:Name=""PART_ContentHost"" Margin=""2,0""/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsKeyboardFocused"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""#9146FF""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""DarkButton"" TargetType=""Button"">
            <Setter Property=""Background"" Value=""#272733""/>
            <Setter Property=""BorderBrush"" Value=""#3C3C4E""/>
            <Setter Property=""Foreground"" Value=""#E8E8F4""/>
            <Setter Property=""BorderThickness"" Value=""1""/>
            <Setter Property=""Padding"" Value=""14,7""/>
            <Setter Property=""FontSize"" Value=""12.5""/>
            <Setter Property=""Cursor"" Value=""Hand""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""Button"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
                            <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsMouseOver"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#333344""/>
                            </Trigger>
                            <Trigger Property=""IsPressed"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Opacity"" Value=""0.85""/>
                            </Trigger>
                            <Trigger Property=""IsEnabled"" Value=""False"">
                                <Setter TargetName=""Bd"" Property=""Opacity"" Value=""0.45""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""PrimaryButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
            <Setter Property=""Background"" Value=""#9146FF""/>
            <Setter Property=""BorderBrush"" Value=""#A970FF""/>
            <Setter Property=""Foreground"" Value=""#FFFFFF""/>
            <Setter Property=""FontWeight"" Value=""SemiBold""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""Button"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""1"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
                            <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsMouseOver"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#A970FF""/>
                            </Trigger>
                            <Trigger Property=""IsPressed"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#772CE8""/>
                            </Trigger>
                            <Trigger Property=""IsEnabled"" Value=""False"">
                                <Setter TargetName=""Bd"" Property=""Opacity"" Value=""0.45""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""GreenButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
            <Setter Property=""Background"" Value=""#143222""/>
            <Setter Property=""BorderBrush"" Value=""#22C55E""/>
            <Setter Property=""Foreground"" Value=""#86EFAC""/>
        </Style>

        <Style x:Key=""AmberButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
            <Setter Property=""Background"" Value=""#2E2414""/>
            <Setter Property=""BorderBrush"" Value=""#F59E0B""/>
            <Setter Property=""Foreground"" Value=""#FCD34D""/>
        </Style>

        <Style x:Key=""DangerButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
            <Setter Property=""Background"" Value=""#331A1D""/>
            <Setter Property=""BorderBrush"" Value=""#EF4444""/>
            <Setter Property=""Foreground"" Value=""#FCA5A5""/>
        </Style>

        <Style x:Key=""NavButton"" TargetType=""Button"">
            <Setter Property=""Background"" Value=""Transparent""/>
            <Setter Property=""Foreground"" Value=""#9A9AB0""/>
            <Setter Property=""BorderBrush"" Value=""Transparent""/>
            <Setter Property=""BorderThickness"" Value=""0,0,0,2""/>
            <Setter Property=""Padding"" Value=""14,10""/>
            <Setter Property=""FontSize"" Value=""13""/>
            <Setter Property=""FontWeight"" Value=""SemiBold""/>
            <Setter Property=""Cursor"" Value=""Hand""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""Button"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" Padding=""{TemplateBinding Padding}"">
                            <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsMouseOver"" Value=""True"">
                                <Setter Property=""Foreground"" Value=""#FFFFFF""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""DarkCheckBox"" TargetType=""CheckBox"">
            <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
            <Setter Property=""Cursor"" Value=""Hand""/>
            <Setter Property=""Margin"" Value=""0,4""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""CheckBox"">
                        <Grid VerticalAlignment=""Center"">
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""Auto""/>
                                <ColumnDefinition Width=""*""/>
                            </Grid.ColumnDefinitions>
                            <Border x:Name=""Box"" Grid.Column=""0"" Width=""17"" Height=""17"" CornerRadius=""4"" Background=""#17171E"" BorderBrush=""#4A4A62"" BorderThickness=""1.5"" Margin=""0,1,8,0"" VerticalAlignment=""Top"">
                                <TextBlock x:Name=""CheckMark"" Text=""&#10003;"" Foreground=""#FFFFFF"" FontSize=""11"" FontWeight=""Bold"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                            </Border>
                            <TextBlock Grid.Column=""1"" Text=""{TemplateBinding Content}"" TextWrapping=""Wrap"" VerticalAlignment=""Center""/>
                        </Grid>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsChecked"" Value=""True"">
                                <Setter TargetName=""Box"" Property=""Background"" Value=""#9146FF""/>
                                <Setter TargetName=""Box"" Property=""BorderBrush"" Value=""#A970FF""/>
                                <Setter TargetName=""CheckMark"" Property=""Visibility"" Value=""Visible""/>
                            </Trigger>
                            <Trigger Property=""IsEnabled"" Value=""False"">
                                <Setter Property=""Opacity"" Value=""0.45""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""DarkRadio"" TargetType=""RadioButton"">
            <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
            <Setter Property=""Cursor"" Value=""Hand""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""RadioButton"">
                        <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
                            <Border x:Name=""Ring"" Width=""16"" Height=""16"" CornerRadius=""8"" Background=""#17171E"" BorderBrush=""#4A4A62"" BorderThickness=""1.5"" Margin=""0,0,8,0"">
                                <Border x:Name=""Dot"" Width=""8"" Height=""8"" CornerRadius=""4"" Background=""#9146FF"" Visibility=""Collapsed""/>
                            </Border>
                            <ContentPresenter VerticalAlignment=""Center""/>
                        </StackPanel>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsChecked"" Value=""True"">
                                <Setter TargetName=""Ring"" Property=""BorderBrush"" Value=""#9146FF""/>
                                <Setter TargetName=""Dot"" Property=""Visibility"" Value=""Visible""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType=""ComboBoxItem"">
            <Setter Property=""Background"" Value=""#1C1C26""/>
            <Setter Property=""Foreground"" Value=""#F0F0F8""/>
            <Setter Property=""Padding"" Value=""10,6""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""ComboBoxItem"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
                            <ContentPresenter/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsHighlighted"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#2E2248""/>
                            </Trigger>
                            <Trigger Property=""IsSelected"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#9146FF""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key=""DarkComboBox"" TargetType=""ComboBox"">
            <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
            <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
            <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
            <Setter Property=""BorderThickness"" Value=""1""/>
            <Setter Property=""MinHeight"" Value=""32""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""ComboBox"">
                        <Grid MinHeight=""32"">
                            <ToggleButton x:Name=""Toggle"" Focusable=""False"" IsChecked=""{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"" ClickMode=""Press"">
                                <ToggleButton.Template>
                                    <ControlTemplate TargetType=""ToggleButton"">
                                        <Border MinHeight=""30"" Background=""#17171E"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" CornerRadius=""5"">
                                            <TextBlock Text=""&#9662;"" Foreground=""#9A9AB0"" HorizontalAlignment=""Right"" VerticalAlignment=""Center"" Margin=""0,0,10,0""/>
                                        </Border>
                                    </ControlTemplate>
                                </ToggleButton.Template>
                            </ToggleButton>
                            <ContentPresenter IsHitTestVisible=""False"" Content=""{TemplateBinding SelectionBoxItem}"" ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}"" Margin=""10,4,26,4"" VerticalAlignment=""Center"" HorizontalAlignment=""Left""/>
                            <Popup IsOpen=""{TemplateBinding IsDropDownOpen}"" Placement=""Bottom"" AllowsTransparency=""True"" Focusable=""False"">
                                <Border Background=""#1C1C26"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" CornerRadius=""5"" MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""240"">
                                    <ScrollViewer><ItemsPresenter/></ScrollViewer>
                                </Border>
                            </Popup>
                        </Grid>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType=""ListBoxItem"">
            <Setter Property=""Background"" Value=""Transparent""/>
            <Setter Property=""Foreground"" Value=""#E8E8F4""/>
            <Setter Property=""Padding"" Value=""8,6""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""ListBoxItem"">
                        <Border x:Name=""Bd"" Background=""{TemplateBinding Background}"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"" Margin=""0,1"">
                            <ContentPresenter/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsMouseOver"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#2A2A38""/>
                            </Trigger>
                            <Trigger Property=""IsSelected"" Value=""True"">
                                <Setter TargetName=""Bd"" Property=""Background"" Value=""#352558""/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType=""ScrollBar"">
            <Setter Property=""Background"" Value=""#17171E""/>
            <Setter Property=""Width"" Value=""10""/>
            <Setter Property=""Template"">
                <Setter.Value>
                    <ControlTemplate TargetType=""ScrollBar"">
                        <Grid Background=""#17171E"">
                            <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                                <Track.Thumb>
                                    <Thumb>
                                        <Thumb.Template>
                                            <ControlTemplate TargetType=""Thumb"">
                                                <Border Background=""#3A3A4E"" CornerRadius=""4"" Margin=""2""/>
                                            </ControlTemplate>
                                        </Thumb.Template>
                                    </Thumb>
                                </Track.Thumb>
                            </Track>
                        </Grid>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Window.Resources>

    <DockPanel>
        <!-- HEADER -->
        <Border DockPanel.Dock=""Top"" Background=""{StaticResource BgHeader}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,0,0,1"" Padding=""16,12"">
            <DockPanel>
                <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
                    <TextBlock Text=""Music Controller Settings"" Tag=""i18n:hdr_title"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#F5F5FF"" VerticalAlignment=""Center""/>
                    <Border Background=""#2E2248"" BorderBrush=""#6B3FA0"" BorderThickness=""1"" CornerRadius=""10"" Padding=""8,2"" Margin=""10,0,0,0"" VerticalAlignment=""Center"">
                        <TextBlock x:Name=""TxtHeaderVer"" Text=""v1.0.0-dev"" FontSize=""11"" FontWeight=""Bold"" Foreground=""#C49BFF""/>
                    </Border>
                    <Border x:Name=""BdChanBadge"" Background=""#3A2B12"" BorderBrush=""#B47409"" BorderThickness=""1"" CornerRadius=""10"" Padding=""8,2"" Margin=""6,0,0,0"" VerticalAlignment=""Center"">
                        <TextBlock x:Name=""TxtChanBadge"" Text=""DEV"" FontSize=""11"" FontWeight=""Bold"" Foreground=""#FBBF24""/>
                    </Border>
                </StackPanel>
                <TextBlock Text=""Spotify • Tidal • YouTube Music • Amazon Music • Windows SMTC"" HorizontalAlignment=""Right"" VerticalAlignment=""Center"" FontSize=""11.5"" Foreground=""{StaticResource TextMuted}""/>
            </DockPanel>
        </Border>

        <!-- HORIZONTAL TOP NAVIGATION -->
        <Border DockPanel.Dock=""Top"" Background=""{StaticResource BgNav}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,0,0,1"" Padding=""12,0"">
            <StackPanel Orientation=""Horizontal"">
                <Button x:Name=""NavBtn0"" Content=""1. Musik &amp; Queue"" Tag=""i18n:nav_0"" Style=""{StaticResource NavButton}""/>
                <Button x:Name=""NavBtn1"" Content=""2. Provider &amp; APIs"" Tag=""i18n:nav_1"" Style=""{StaticResource NavButton}""/>
                <Button x:Name=""NavBtn2"" Content=""3. Sprache &amp; Texte"" Tag=""i18n:nav_2"" Style=""{StaticResource NavButton}""/>
                <Button x:Name=""NavBtn3"" Content=""4. Update &amp; Kanal"" Tag=""i18n:nav_3"" Style=""{StaticResource NavButton}""/>
                <Button x:Name=""NavBtn4"" Content=""5. System &amp; Status"" Tag=""i18n:nav_4"" Style=""{StaticResource NavButton}""/>
                <Button x:Name=""NavBtn5"" Content=""6. Changelog"" Tag=""i18n:nav_5"" Style=""{StaticResource NavButton}""/>
            </StackPanel>
        </Border>

        <!-- FOOTER -->
        <Border DockPanel.Dock=""Bottom"" Background=""{StaticResource BgHeader}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,1,0,0"" Padding=""16,10"">
            <DockPanel>
                <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
                    <Ellipse x:Name=""FooterStatusDot"" Width=""8"" Height=""8"" Fill=""#22C55E"" Margin=""0,0,8,0""/>
                    <TextBlock x:Name=""TxtFooterStatus"" Text=""Bereit"" Foreground=""#9A9AB0"" FontSize=""12""/>
                </StackPanel>
                <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"">
                    <Button x:Name=""BtnResetDefaults"" Content=""&#8634; Standardwerte"" Tag=""i18n:btn_defaults"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" MinWidth=""125""/>
                    <Button x:Name=""BtnCancel"" Content=""Schließen"" Tag=""i18n:btn_close"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0""/>
                    <Button x:Name=""BtnSave"" Content=""&#128190; Speichern"" Tag=""i18n:btn_save"" Style=""{StaticResource PrimaryButton}"" MinWidth=""125""/>
                </StackPanel>
            </DockPanel>
        </Border>

        <!-- MAIN CONTENT -->
        <Grid Margin=""16"">
            <!-- TAB 1: MUSIK & QUEUE (WITH SUB-NAV) -->
            <Grid x:Name=""TabPanel0"" Visibility=""Visible"">
                <Grid.RowDefinitions>
                    <RowDefinition Height=""Auto""/>
                    <RowDefinition Height=""12""/>
                    <RowDefinition Height=""*""/>
                </Grid.RowDefinitions>

                <WrapPanel Grid.Row=""0"">
                    <Button x:Name=""Tab1SubBtn0"" Content=""&#127925; Steuerung &amp; Queue"" Tag=""i18n:t1_sub_ctrl"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                    <Button x:Name=""Tab1SubBtn1"" Content=""&#128203; Limits &amp; Filter"" Tag=""i18n:t1_sub_limits"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                    <Button x:Name=""Tab1SubBtn2"" Content=""&#128737; Rechte &amp; Vote-Skip"" Tag=""i18n:t1_sub_rbac"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                    <Button x:Name=""Tab1SubBtn3"" Content=""&#128295; Erweitert (Variablen)"" Tag=""i18n:subtab_vars"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,4""/>
                </WrapPanel>

                <!-- SUB-TAB 1.0: LIVE CONTROL & QUEUE -->
                <ScrollViewer x:Name=""Tab1SubPanel0"" Grid.Row=""2"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
                    <WrapPanel x:Name=""Tab1Wrap0"">
                        <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                            <StackPanel>
                                <TextBlock Text=""&#127926; NOW PLAYING &amp; SCHNELLSTEUERUNG"" Tag=""i18n:t1_np_title"" Style=""{StaticResource SectionTitle}""/>
                                <Border Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12"" Margin=""0,0,0,12"">
                                    <StackPanel>
                                        <TextBlock x:Name=""TxtLiveTrackTitle"" Text=""Keine Musik erkannt"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#F5F5FF"" TextTrimming=""CharacterEllipsis""/>
                                        <TextBlock x:Name=""TxtLiveTrackArtist"" Text=""Warte auf Spotify API oder Windows SMTC..."" FontSize=""12.5"" Foreground=""#9A9AB0"" Margin=""0,2,0,6"" TextTrimming=""CharacterEllipsis""/>
                                        <TextBlock x:Name=""TxtLiveTrackMeta"" Text=""Provider: — • Status: Pausiert"" FontSize=""11.5"" Foreground=""#6AE6FF""/>
                                    </StackPanel>
                                </Border>
                                <WrapPanel Margin=""0,0,0,10"">
                                    <Button x:Name=""BtnLivePlay"" Content=""&#9654; Play"" Style=""{StaticResource GreenButton}"" Margin=""0,0,8,6""/>
                                    <Button x:Name=""BtnLivePause"" Content=""&#9208; Pause"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,6""/>
                                    <Button x:Name=""BtnLiveSkip"" Content=""&#9197; Skip"" Style=""{StaticResource AmberButton}"" Margin=""0,0,8,6""/>
                                    <Button x:Name=""BtnLiveSyncNow"" Content=""&#128260; Jetzt syncen"" Tag=""i18n:t1_btn_sync"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,6""/>
                                </WrapPanel>
                                <CheckBox x:Name=""ChkQueueEnabled"" Content=""Song-Request-Warteschlange aktiv (!sr / Rewards)"" Tag=""i18n:t1_chk_queue"" Style=""{StaticResource DarkCheckBox}""/>
                                <CheckBox x:Name=""ChkBroadcastOverlay"" Content=""Now-Playing &amp; Queue live an Zelda-Overlay senden"" Tag=""i18n:t1_chk_overlay"" Style=""{StaticResource DarkCheckBox}""/>
                            </StackPanel>
                        </Border>

                        <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                            <StackPanel>
                                <DockPanel Margin=""0,0,0,8"">
                                    <TextBlock Text=""&#128203; AKTUELLE WARTESCHLANGE"" Tag=""i18n:t1_queue_title"" Style=""{StaticResource SectionTitle}"" Margin=""0""/>
                                    <TextBlock x:Name=""TxtQueueHeaderCount"" Text=""0 Songs"" HorizontalAlignment=""Right"" FontSize=""12"" Foreground=""#9A9AB0""/>
                                </DockPanel>
                                <ListBox x:Name=""ListQueue"" Height=""220"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" Margin=""0,0,0,10""/>
                                <WrapPanel>
                                    <Button x:Name=""BtnQueueRemoveSel"" Content=""&#128465; Markierten entfernen"" Tag=""i18n:t1_btn_rm_sel"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                                    <Button x:Name=""BtnQueueClear"" Content=""&#129529; Warteschlange leeren"" Tag=""i18n:t1_btn_clr_q"" Style=""{StaticResource DangerButton}"" Margin=""0,0,0,4""/>
                                </WrapPanel>
                            </StackPanel>
                        </Border>
                    </WrapPanel>
                </ScrollViewer>

                <!-- SUB-TAB 1.1: LIMITS & FILTER -->
                <ScrollViewer x:Name=""Tab1SubPanel1"" Grid.Row=""2"" Visibility=""Collapsed"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
                    <WrapPanel x:Name=""Tab1Wrap1"">
                        <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                            <StackPanel>
                                <TextBlock Text=""&#128207; QUEUE-LIMITS &amp; COOLDOWNS"" Style=""{StaticResource SectionTitle}""/>
                                <TextBlock Text=""Max. Songs in der Warteschlange"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtMaxQueueSize"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Max. Songs pro Zuschauer"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtMaxPerUser"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Max. Song-Dauer (Sekunden, z. B. 420 = 7 Min.)"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtMaxDurationSec"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""User-Cooldown (Sekunden)"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtUserCooldown"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Globaler Cooldown (Sekunden)"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtGlobalCooldown"" Style=""{StaticResource DarkTextBox}""/>
                            </StackPanel>
                        </Border>

                        <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                            <StackPanel>
                                <TextBlock Text=""&#128683; FILTER, BLACKLIST &amp; REWARDS"" Style=""{StaticResource SectionTitle}""/>
                                <CheckBox x:Name=""ChkPreventDuplicates"" Content=""Doppelte Songs in Queue / Now-Playing verhindern"" Style=""{StaticResource DarkCheckBox}""/>
                                <CheckBox x:Name=""ChkBlockExplicit"" Content=""Explizite Songs blockieren (Spotify-Metadaten)"" Style=""{StaticResource DarkCheckBox}""/>
                                <CheckBox x:Name=""ChkAutoRefund"" Content=""Twitch Channel Points bei abgelehntem Request erstatten"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,4,0,10""/>
                                <TextBlock Text=""Blacklist Wörter (kommagetrennt)"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtBlacklistWords"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Blacklist Künstler (kommagetrennt)"" Style=""{StaticResource FieldLabel}""/>
                                <TextBox x:Name=""TxtBlacklistArtists"" Style=""{StaticResource DarkTextBox}""/>
                            </StackPanel>
                        </Border>
                    </WrapPanel>
                </ScrollViewer>

                <!-- SUB-TAB 1.2: RBAC PERMISSIONS & VOTE-SKIP -->
                <ScrollViewer x:Name=""Tab1SubPanel2"" Grid.Row=""2"" Visibility=""Collapsed"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
                    <WrapPanel x:Name=""Tab1Wrap2"">
                        <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                            <StackPanel>
                                <TextBlock Text=""&#128737; BENUTZERRECHTE PRO BEFEHL"" Style=""{StaticResource SectionTitle}""/>
                                <TextBlock Text=""Song Request (!sr)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermRequest"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Direkt-Skip (!skip)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermSkip"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Vote-Skip (!voteskip)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermVoteSkip"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Queue Ein/Aus (!sr on/off)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermQueueToggle"" Style=""{StaticResource DarkComboBox}""/>
                            </StackPanel>
                        </Border>

                        <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                            <StackPanel>
                                <TextBlock Text=""&#127899; STEUERUNG &amp; VOTE-SKIP"" Style=""{StaticResource SectionTitle}""/>
                                <TextBlock Text=""Play / Pause (!play / !pause)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermPlayback"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Queue leeren (!clearqueue)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermQueueManage"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8""/>
                                <TextBlock Text=""Eigenen Song entfernen (!wrongsong)"" Style=""{StaticResource FieldLabel}""/>
                                <ComboBox x:Name=""CmbPermWrongSong"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,12""/>
                                <CheckBox x:Name=""ChkVoteSkipEnabled"" Content=""Vote-Skip (!voteskip) aktivieren"" Style=""{StaticResource DarkCheckBox}""/>
                                <TextBlock Text=""Benötigte Stimmen für Vote-Skip"" Style=""{StaticResource FieldLabel}"" Margin=""0,6,0,4""/>
                                <TextBox x:Name=""TxtVoteSkipThreshold"" Style=""{StaticResource DarkTextBox}""/>
                            </StackPanel>
                        </Border>
                    </WrapPanel>
                </ScrollViewer>

                <!-- SUB-TAB 1.3: LIVE VARIABLES EDITOR (Standard-Layout) -->
                <Grid x:Name=""Tab1SubPanel3"" Grid.Row=""2"" Visibility=""Collapsed"">
                    <Grid.RowDefinitions>
                        <RowDefinition Height=""Auto""/>
                        <RowDefinition Height=""12""/>
                        <RowDefinition Height=""*""/>
                    </Grid.RowDefinitions>
                    <Border Grid.Row=""0"" Style=""{StaticResource CardStyle}"" Padding=""14,10"" Margin=""0"">
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""180""/>
                                <ColumnDefinition Width=""10""/>
                                <ColumnDefinition Width=""*""/>
                                <ColumnDefinition Width=""10""/>
                                <ColumnDefinition Width=""Auto""/>
                            </Grid.ColumnDefinitions>
                            <ComboBox x:Name=""CmbVarCat"" Grid.Column=""0"" Style=""{StaticResource DarkComboBox}"" MinHeight=""32""/>
                            <TextBox x:Name=""TxtVarSearch"" Grid.Column=""2"" Style=""{StaticResource DarkTextBox}""/>
                            <Button x:Name=""BtnVarReload"" Grid.Column=""4"" Content=""&#128260; Live laden"" Tag=""i18n:var_btn_reload"" Style=""{StaticResource PrimaryButton}""/>
                        </Grid>
                    </Border>
                    <Grid Grid.Row=""2"">
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width=""*""/>
                            <ColumnDefinition Width=""14""/>
                            <ColumnDefinition Width=""380""/>
                        </Grid.ColumnDefinitions>
                        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"" Margin=""0"">
                            <DockPanel>
                                <TextBlock DockPanel.Dock=""Top"" Text=""&#128203; STREAMER.BOT GLOBAL VARIABLES (LIVE)"" Style=""{StaticResource SectionTitle}"" Margin=""0,0,0,10""/>
                                <ListBox x:Name=""ListPluginVars"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1""/>
                            </DockPanel>
                        </Border>
                        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"" Margin=""0"">
                            <DockPanel>
                                <Border DockPanel.Dock=""Bottom"" Background=""#1A1A24"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,12,0,0"">
                                    <StackPanel>
                                        <TextBlock Text=""&#10133; Freie Global-Variable setzen"" Tag=""i18n:var_custom_title"" FontWeight=""SemiBold"" Foreground=""#E8E8F4"" FontSize=""12"" Margin=""0,0,0,8""/>
                                        <TextBox x:Name=""TxtCustomVarKey"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,6""/>
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width=""*""/>
                                                <ColumnDefinition Width=""8""/>
                                                <ColumnDefinition Width=""Auto""/>
                                            </Grid.ColumnDefinitions>
                                            <TextBox x:Name=""TxtCustomVarVal"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}""/>
                                            <Button x:Name=""BtnCustomVarApply"" Grid.Column=""2"" Content=""Setzen"" Tag=""i18n:var_custom_apply"" Style=""{StaticResource PrimaryButton}"" Padding=""12,6""/>
                                        </Grid>
                                    </StackPanel>
                                </Border>
                                <StackPanel>
                                    <TextBlock Text=""&#9999;&#65039; WERT KORRIGIEREN / LIVE SETZEN"" Style=""{StaticResource SectionTitle}"" Margin=""0,0,0,10""/>
                                    <TextBlock x:Name=""TxtVarSelKey"" Text=""Variable auswählen"" FontWeight=""Bold"" Foreground=""#C49BFF"" FontFamily=""Consolas"" Margin=""0,0,0,4""/>
                                    <TextBlock x:Name=""TxtVarSelDesc"" Text=""Wähle links eine Global-Variable aus."" Style=""{StaticResource MutedHint}"" Margin=""0,0,0,10""/>
                                    <TextBox x:Name=""TxtVarEditVal"" Style=""{StaticResource DarkTextBox}"" MinHeight=""56"" AcceptsReturn=""True"" TextWrapping=""Wrap"" Margin=""0,0,0,12""/>
                                    <Grid>
                                        <Grid.ColumnDefinitions>
                                            <ColumnDefinition Width=""*""/>
                                            <ColumnDefinition Width=""8""/>
                                            <ColumnDefinition Width=""Auto""/>
                                            <ColumnDefinition Width=""8""/>
                                            <ColumnDefinition Width=""Auto""/>
                                        </Grid.ColumnDefinitions>
                                        <Button x:Name=""BtnVarApply"" Grid.Column=""0"" Content=""&#9989; Live setzen"" Tag=""i18n:var_btn_apply"" Style=""{StaticResource GreenButton}""/>
                                        <Button x:Name=""BtnVarReset"" Grid.Column=""2"" Content=""&#8634; Standard"" Tag=""i18n:var_btn_reset"" Style=""{StaticResource DarkButton}""/>
                                        <Button x:Name=""BtnVarUnset"" Grid.Column=""4"" Content=""&#128465;"" ToolTip=""Variable löschen (Unset)"" Tag=""i18n:var_btn_unset"" Style=""{StaticResource DangerButton}"" Padding=""10,6""/>
                                    </Grid>
                                </StackPanel>
                            </DockPanel>
                        </Border>
                    </Grid>
                </Grid>
            </Grid>

            <!-- TAB 2: PROVIDER & APIS -->
            <ScrollViewer x:Name=""TabPanel1"" Visibility=""Collapsed"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
                <WrapPanel x:Name=""Tab2Wrap0"">
                    <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                        <StackPanel>
                            <TextBlock Text=""&#127911; SPOTIFY (OAUTH2 PKCE + CONNECT)"" Style=""{StaticResource SectionTitle}""/>
                            <CheckBox x:Name=""ChkSpotifyEnabled"" Content=""Spotify Web API &amp; Connect aktivieren"" Style=""{StaticResource DarkCheckBox}""/>
                            <CheckBox x:Name=""ChkCrossResolveSpotify"" Content=""YouTube / Tidal / Apple / Amazon automatisch auf Spotify auflösen"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,2,0,4""/>
                            <CheckBox x:Name=""ChkRejectUnresolvedSpotify"" Content=""Requests ablehnen, wenn kein eindeutiger Treffer im Ziel-Player gefunden wird"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,6""/>
                            <TextBlock Text=""Spotify-Matching-Strenge (Fallback-Suche)"" Style=""{StaticResource FieldLabel}""/>
                            <ComboBox x:Name=""CmbSpotifyMatchStrictness"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8"">
                                <ComboBoxItem Tag=""balanced"" Content=""Ausgewogen (0.55) — empfohlen""/>
                                <ComboBoxItem Tag=""strict"" Content=""Streng (0.70) — nur sehr exakte Treffer""/>
                            </ComboBox>
                            <TextBlock Text=""Spotify App Client-ID (DPAPI-verschlüsselt, kostenlos im Spotify Developer Dashboard erstellen)"" Style=""{StaticResource FieldLabel}""/>
                            <Grid Margin=""0,0,0,6"">
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width=""*""/>
                                    <ColumnDefinition Width=""Auto""/>
                                </Grid.ColumnDefinitions>
                                <PasswordBox x:Name=""PwdSpotifyClientId"" Grid.Column=""0"" PasswordChar=""*"" Style=""{StaticResource DarkPasswordBox}""/>
                                <TextBox x:Name=""TxtSpotifyClientId"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" Visibility=""Collapsed""/>
                                <Button x:Name=""BtnToggleSpotifyClientId"" Grid.Column=""1"" Content=""&#128065;"" ToolTip=""Client-ID ein-/ausblenden"" Style=""{StaticResource DarkButton}"" Padding=""10,0"" Margin=""6,0,0,0"" MinWidth=""36""/>
                            </Grid>
                            <Border Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""5"" Padding=""8,5"" Margin=""0,0,0,6"">
                                <TextBlock x:Name=""TxtSpotifyRedirectPreview"" Text=""Redirect-URI: http://127.0.0.1:27182/callback"" FontFamily=""Consolas"" FontSize=""11.5"" Foreground=""#6AE6FF"" TextWrapping=""Wrap""/>
                            </Border>
                            <WrapPanel Margin=""0,0,0,6"">
                                <Button x:Name=""BtnOpenSpotifyPortal"" Content=""&#127760; Spotify Dashboard öffnen"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                                <Button x:Name=""BtnCopySpotifyRedirect"" Content=""&#128203; Redirect-URI kopieren"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,4""/>
                            </WrapPanel>
                            <TextBlock Text=""1. Dashboard öffnen → Create App → obige Redirect-URI eintragen → Web API anhaken → Client-ID oben einfügen → Verbinden."" Style=""{StaticResource MutedHint}"" Margin=""0,0,0,8""/>
                            <TextBlock x:Name=""TxtSpotifyAuthStatus"" Text=""Status: Nicht verbunden"" Style=""{StaticResource MutedHint}"" Margin=""0,0,0,8""/>
                            <WrapPanel Margin=""0,0,0,10"">
                                <Button x:Name=""BtnSpotifyConnect"" Content=""&#128279; Mit Spotify verbinden"" Tag=""i18n:t2_sp_connect"" Style=""{StaticResource GreenButton}"" Margin=""0,0,8,4""/>
                                <Button x:Name=""BtnSpotifyDisconnect"" Content=""Trennen"" Tag=""i18n:t2_disconnect"" Style=""{StaticResource DangerButton}"" Margin=""0,0,8,4""/>
                                <Button x:Name=""BtnSpotifyLoadDevices"" Content=""Geräte laden"" Tag=""i18n:t2_sp_devices"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,4""/>
                            </WrapPanel>
                            <Border x:Name=""PnlSpotifyManualCallback"" Visibility=""Collapsed"" Background=""#17171E"" BorderBrush=""#F59E0B"" BorderThickness=""1"" CornerRadius=""6"" Padding=""8"" Margin=""0,0,0,10"">
                                <StackPanel>
                                    <TextBlock Text=""Manueller Callback-Fallback (ohne lokalen Port): Nach Browser-Login die URL aus der Adresszeile hier einfügen:"" Style=""{StaticResource MutedHint}"" Foreground=""#FCD34D"" Margin=""0,0,0,6""/>
                                    <Grid>
                                        <Grid.ColumnDefinitions>
                                            <ColumnDefinition Width=""*""/>
                                            <ColumnDefinition Width=""Auto""/>
                                        </Grid.ColumnDefinitions>
                                        <TextBox x:Name=""TxtSpotifyManualCallback"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}""/>
                                        <Button x:Name=""BtnSpotifyCompleteManual"" Grid.Column=""1"" Content=""&#10004; Abschließen"" Style=""{StaticResource GreenButton}"" Margin=""6,0,0,0""/>
                                    </Grid>
                                </StackPanel>
                            </Border>
                            <TextBlock Text=""Bevorzugtes Spotify-Gerät (optional)"" Style=""{StaticResource FieldLabel}""/>
                            <ComboBox x:Name=""CmbSpotifyDevice"" Style=""{StaticResource DarkComboBox}""/>
                        </StackPanel>
                    </Border>

                    <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                        <StackPanel>
                            <TextBlock Text=""&#127754; TIDAL &amp; YOUTUBE MUSIC APIS"" Style=""{StaticResource SectionTitle}""/>
                            <CheckBox x:Name=""ChkTidalEnabled"" Content=""Tidal OpenAPI v2 aktivieren"" Style=""{StaticResource DarkCheckBox}""/>
                            <TextBlock Text=""Tidal Client-ID (DPAPI-verschlüsselt, kostenlos im Tidal Developer Portal erstellen)"" Style=""{StaticResource FieldLabel}"" Margin=""0,4,0,4""/>
                            <Grid Margin=""0,0,0,6"">
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width=""*""/>
                                    <ColumnDefinition Width=""Auto""/>
                                </Grid.ColumnDefinitions>
                                <PasswordBox x:Name=""PwdTidalClientId"" Grid.Column=""0"" PasswordChar=""*"" Style=""{StaticResource DarkPasswordBox}""/>
                                <TextBox x:Name=""TxtTidalClientId"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" Visibility=""Collapsed""/>
                                <Button x:Name=""BtnToggleTidalClientId"" Grid.Column=""1"" Content=""&#128065;"" ToolTip=""Client-ID ein-/ausblenden"" Style=""{StaticResource DarkButton}"" Padding=""10,0"" Margin=""6,0,0,0"" MinWidth=""36""/>
                            </Grid>
                            <Border Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""5"" Padding=""8,5"" Margin=""0,0,0,6"">
                                <TextBlock x:Name=""TxtTidalRedirectPreview"" Text=""Redirect-URI: http://127.0.0.1:27182/callback"" FontFamily=""Consolas"" FontSize=""11.5"" Foreground=""#6AE6FF"" TextWrapping=""Wrap""/>
                            </Border>
                            <WrapPanel Margin=""0,0,0,6"">
                                <Button x:Name=""BtnOpenTidalPortal"" Content=""&#127760; Tidal Developer öffnen"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                                <Button x:Name=""BtnCopyTidalRedirect"" Content=""&#128203; Redirect-URI kopieren"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,4""/>
                            </WrapPanel>
                            <TextBlock x:Name=""TxtTidalAuthStatus"" Text=""Status: Nicht verbunden"" Style=""{StaticResource MutedHint}"" Margin=""0,0,0,6""/>
                            <WrapPanel Margin=""0,0,0,12"">
                                <Button x:Name=""BtnTidalConnect"" Content=""&#128279; Mit Tidal verbinden"" Tag=""i18n:t2_ti_connect"" Style=""{StaticResource GreenButton}"" Margin=""0,0,8,4""/>
                                <Button x:Name=""BtnTidalDisconnect"" Content=""Trennen"" Tag=""i18n:t2_disconnect"" Style=""{StaticResource DangerButton}"" Margin=""0,0,0,4""/>
                            </WrapPanel>
                            <Border x:Name=""PnlTidalManualCallback"" Visibility=""Collapsed"" Background=""#17171E"" BorderBrush=""#F59E0B"" BorderThickness=""1"" CornerRadius=""6"" Padding=""8"" Margin=""0,0,0,12"">
                                <StackPanel>
                                    <TextBlock Text=""Manueller Callback-Fallback (ohne lokalen Port): Nach Browser-Login die URL aus der Adresszeile hier einfügen:"" Style=""{StaticResource MutedHint}"" Foreground=""#FCD34D"" Margin=""0,0,0,6""/>
                                    <Grid>
                                        <Grid.ColumnDefinitions>
                                            <ColumnDefinition Width=""*""/>
                                            <ColumnDefinition Width=""Auto""/>
                                        </Grid.ColumnDefinitions>
                                        <TextBox x:Name=""TxtTidalManualCallback"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}""/>
                                        <Button x:Name=""BtnTidalCompleteManual"" Grid.Column=""1"" Content=""&#10004; Abschließen"" Style=""{StaticResource GreenButton}"" Margin=""6,0,0,0""/>
                                    </Grid>
                                </StackPanel>
                            </Border>
                            <CheckBox x:Name=""ChkYouTubeEnabled"" Content=""YouTube / YouTube Music aktivieren"" Style=""{StaticResource DarkCheckBox}""/>
                            <TextBlock Text=""YouTube Data API v3 Key (DPAPI-verschlüsselt, optional — Links gehen auch ohne Key per oEmbed)"" Style=""{StaticResource FieldLabel}"" Margin=""0,4,0,4""/>
                            <Grid Margin=""0,0,0,6"">
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width=""*""/>
                                    <ColumnDefinition Width=""Auto""/>
                                </Grid.ColumnDefinitions>
                                <PasswordBox x:Name=""PwdYouTubeKey"" Grid.Column=""0"" Style=""{StaticResource DarkPasswordBox}""/>
                                <TextBox x:Name=""TxtYouTubeKey"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" Visibility=""Collapsed""/>
                                <Button x:Name=""BtnToggleYouTubeKey"" Grid.Column=""1"" Content=""&#128065;"" ToolTip=""API-Key ein-/ausblenden"" Style=""{StaticResource DarkButton}"" Padding=""10,0"" Margin=""6,0,0,0"" MinWidth=""36""/>
                            </Grid>
                            <WrapPanel>
                                <Button x:Name=""BtnSaveYouTubeKey"" Content=""&#128274; YouTube API-Key speichern"" Tag=""i18n:t2_yt_save"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,4""/>
                                <Button x:Name=""BtnOpenYouTubePortal"" Content=""&#127760; Google Cloud API-Keys öffnen"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,4""/>
                            </WrapPanel>
                        </StackPanel>
                    </Border>

                    <Border Style=""{StaticResource CardStyle}"" VerticalAlignment=""Top"">
                        <StackPanel>
                            <TextBlock Text=""&#128187; WINDOWS SMTC, AMAZON &amp; APPLE MUSIC"" Style=""{StaticResource SectionTitle}""/>
                            <CheckBox x:Name=""ChkSmtcEnabled"" Content=""Windows SMTC Bridge aktivieren (Tidal, Amazon, Apple, YTM, Browser)"" Style=""{StaticResource DarkCheckBox}""/>
                            <CheckBox x:Name=""ChkAmazonEnabled"" Content=""Amazon Music Links &amp; SMTC-Erkennung aktivieren"" Style=""{StaticResource DarkCheckBox}""/>
                            <CheckBox x:Name=""ChkAppleEnabled"" Content=""Apple Music Links (iTunes Lookup) &amp; SMTC-Erkennung aktivieren"" Style=""{StaticResource DarkCheckBox}""/>
                            <CheckBox x:Name=""ChkOpenDeepLink"" Content=""Bei SMTC-Queue-Wechsel Deep-Link/URL öffnen"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,2,0,4""/>
                            <CheckBox x:Name=""ChkSmtcAutoPlay"" Content=""Nach Deep-Link-Öffnung SMTC-Play-Impuls senden (1,5s, falls pausiert)"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,8""/>
                            <TextBlock Text=""Bevorzugter Ziel-Player (Cross-Resolve &amp; Wiedergabe)"" Style=""{StaticResource FieldLabel}""/>
                            <ComboBox x:Name=""CmbTargetPlayerMode"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8""/>
                            <TextBlock Text=""Start-Methode für Nicht-Spotify-Player (Tidal, Apple, Amazon, YTM)"" Style=""{StaticResource FieldLabel}""/>
                            <ComboBox x:Name=""CmbDeepLinkLaunchMode"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,8"">
                                <ComboBoxItem Content=""Desktop-App Deep-Link (mit Web-Fallback)"" Tag=""app""/>
                                <ComboBoxItem Content=""Web-Player im Standard-Browser"" Tag=""web""/>
                            </ComboBox>
                            <TextBlock Text=""SMTC App-Filter (kommagetrennt)"" Style=""{StaticResource FieldLabel}""/>
                            <TextBox x:Name=""TxtSmtcFilter"" Style=""{StaticResource DarkTextBox}"" Margin=""0,0,0,8""/>
                            <TextBlock Text=""OAuth Callback-Port (127.0.0.1)"" Style=""{StaticResource FieldLabel}""/>
                            <TextBox x:Name=""TxtOAuthPort"" Style=""{StaticResource DarkTextBox}""/>
                        </StackPanel>
                    </Border>
                </WrapPanel>
            </ScrollViewer>

            <!-- TAB 3: SPRACHE & TEXTE -->
            <Grid x:Name=""TabPanel2"" Visibility=""Collapsed"">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width=""300""/>
                    <ColumnDefinition Width=""14""/>
                    <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>
                <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
                    <StackPanel>
                        <TextBlock Text=""&#127760; SPRACHE"" Tag=""i18n:lang_title"" Style=""{StaticResource SectionTitle}""/>
                        <ComboBox x:Name=""CmbLanguage"" Style=""{StaticResource DarkComboBox}"" Margin=""0,0,0,12""/>
                        <TextBlock Text=""Nachrichten-Schlüssel"" Tag=""i18n:lang_keys_lbl"" Style=""{StaticResource FieldLabel}""/>
                        <ListBox x:Name=""ListMsgKeys"" Height=""390"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1""/>
                    </StackPanel>
                </Border>
                <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
                    <StackPanel>
                        <TextBlock Text=""&#9998; TEXT-VORSCHAU &amp; CUSTOM OVERRIDE"" Tag=""i18n:lang_edit_title"" Style=""{StaticResource SectionTitle}""/>
                        <TextBlock x:Name=""TxtMsgKeyLabel"" Text=""Wähle links einen Schlüssel."" FontWeight=""Bold"" Foreground=""#C49BFF"" Margin=""0,0,0,8""/>
                        <TextBox x:Name=""TxtMsgEditor"" Style=""{StaticResource DarkTextBox}"" Height=""110"" AcceptsReturn=""True"" TextWrapping=""Wrap"" Margin=""0,0,0,10""/>
                        <WrapPanel>
                            <Button x:Name=""BtnMsgApply"" Content=""Override übernehmen"" Tag=""i18n:lang_btn_apply"" Style=""{StaticResource PrimaryButton}"" Margin=""0,0,8,0""/>
                            <Button x:Name=""BtnMsgReset"" Content=""Standardtext wiederherstellen"" Tag=""i18n:lang_btn_reset"" Style=""{StaticResource DarkButton}""/>
                        </WrapPanel>
                    </StackPanel>
                </Border>
            </Grid>

            <!-- TAB 4: UPDATE & KANAL (2-COLUMN STANDARD) -->
            <Grid x:Name=""TabPanel3"" Visibility=""Collapsed"">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width=""*""/>
                    <ColumnDefinition Width=""16""/>
                    <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>

                <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
                    <StackPanel>
                        <TextBlock Text=""&#128225; UPDATE-KANAL &amp; AUTOMATIK"" Tag=""i18n:upd_chan_title"" Style=""{StaticResource SectionTitle}""/>
                        <Border x:Name=""BdChanStable"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12"" Margin=""0,0,0,8"">
                            <StackPanel>
                                <RadioButton x:Name=""RbChanStable"" Content=""Stable (Empfohlene Releases)"" Tag=""i18n:upd_stable_radio"" Style=""{StaticResource DarkRadio}"" GroupName=""UpdChan""/>
                                <TextBlock Text=""Geprüfte Releases vom main-Branch."" Tag=""i18n:upd_stable_hint"" Style=""{StaticResource MutedHint}"" Margin=""24,4,0,0""/>
                            </StackPanel>
                        </Border>
                        <Border x:Name=""BdChanDev"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12"" Margin=""0,0,0,12"">
                            <StackPanel>
                                <RadioButton x:Name=""RbChanDev"" Content=""Dev (Aktuelle Vorabversionen)"" Tag=""i18n:upd_dev_radio"" Style=""{StaticResource DarkRadio}"" GroupName=""UpdChan""/>
                                <TextBlock Text=""Neueste Features direkt vom dev-Branch (Commit-gepinnt)."" Tag=""i18n:upd_dev_hint"" Style=""{StaticResource MutedHint}"" Margin=""24,4,0,0""/>
                            </StackPanel>
                        </Border>
                        <CheckBox x:Name=""ChkCheckForUpdates"" Content=""Beim Start automatisch nach Updates suchen (alle 24h)"" Tag=""i18n:upd_auto_chk"" Style=""{StaticResource DarkCheckBox}""/>
                        <CheckBox x:Name=""ChkUpdateNotifyChat"" Content=""Bei verfügbarem Update Hinweis im Chat posten"" Tag=""i18n:upd_notify_chk"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,4,0,12""/>
                        <Border Height=""1"" Background=""#30303E"" Margin=""0,2,0,12""/>
                        <TextBlock Text=""&#128273; GITHUB-TOKEN (OPTIONAL, DPAPI-VERSCHLÜSSELT)"" Style=""{StaticResource SectionTitle}"" FontSize=""12"" Margin=""0,0,0,6""/>
                        <TextBlock x:Name=""TxtTokenStatus"" Text=""Kein lokales Token gespeichert (optional für private Repos)"" Foreground=""#9A9AB0"" FontSize=""11.5"" Margin=""0,0,0,6""/>
                        <PasswordBox x:Name=""PwdGitHubToken"" Style=""{StaticResource DarkPasswordBox}"" Margin=""0,0,0,8""/>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""*""/>
                                <ColumnDefinition Width=""8""/>
                                <ColumnDefinition Width=""Auto""/>
                            </Grid.ColumnDefinitions>
                            <Button x:Name=""BtnSaveGitHubToken"" Grid.Column=""0"" Content=""&#128274; Token verschlüsselt speichern"" Tag=""i18n:upd_tok_save"" Style=""{StaticResource DarkButton}""/>
                            <Button x:Name=""BtnDelGitHubToken"" Grid.Column=""2"" Content=""&#128465; Entfernen"" Style=""{StaticResource DangerButton}""/>
                        </Grid>
                        <Button x:Name=""BtnOpenGitHubTokenPortal"" Visibility=""Collapsed""/>
                    </StackPanel>
                </Border>

                <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
                    <DockPanel>
                        <TextBlock DockPanel.Dock=""Top"" Text=""&#128640; UPDATE-STEUERUNG"" Tag=""i18n:upd_ctrl_title"" Style=""{StaticResource SectionTitle}""/>
                        <Border x:Name=""BdUpdBanner"" DockPanel.Dock=""Top"" Background=""#2E2414"" BorderBrush=""#F59E0B"" BorderThickness=""1"" CornerRadius=""8"" Padding=""14"" Margin=""0,0,0,14"">
                            <StackPanel>
                                <TextBlock Text=""Installierte Version:"" Tag=""i18n:upd_installed_lbl"" FontSize=""11"" Foreground=""#FDE68A""/>
                                <TextBlock x:Name=""TxtUpdBannerVer"" Text=""v1.0.0-dev"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#FCD34D"" Margin=""0,2,0,4""/>
                                <TextBlock x:Name=""TxtUpdBannerRemote"" Text=""Remote-Version: wird geprüft..."" FontSize=""12"" Foreground=""#FCD34D""/>
                                <TextBlock x:Name=""TxtUpdBannerStatus"" Text=""Abgleich mit GitHub läuft..."" FontSize=""12"" Foreground=""#FDE68A"" Margin=""0,4,0,0"" TextWrapping=""Wrap""/>
                            </StackPanel>
                        </Border>
                        <StackPanel DockPanel.Dock=""Top"">
                            <Button x:Name=""BtnCheckNow"" Content=""&#128269; Jetzt nach Updates suchen"" Tag=""i18n:upd_btn_check"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,8""/>
                            <Button x:Name=""BtnDlUpdate"" Content=""&#11015; Update herunterladen &amp; kopieren"" Tag=""i18n:upd_btn_dl"" Style=""{StaticResource PrimaryButton}"" Margin=""0,0,0,8""/>
                            <Button x:Name=""BtnRollback"" Content=""&#9194; Rollback auf Stable"" Tag=""i18n:upd_btn_rb"" Style=""{StaticResource AmberButton}"" Margin=""0,0,0,8""/>
                            <Button x:Name=""BtnOpenUpdDir"" Content=""&#128194; Updates-Ordner öffnen"" Tag=""i18n:upd_btn_open"" Style=""{StaticResource DarkButton}""/>
                        </StackPanel>
                        <TextBlock DockPanel.Dock=""Bottom"" Text=""Ablage: plugins\sbot_music\updates\&lt;ver|dev-sha&gt;\update.sb (SHA256SUMS geprüft)"" Style=""{StaticResource MutedHint}"" VerticalAlignment=""Bottom""/>
                    </DockPanel>
                </Border>
            </Grid>

            <!-- TAB 5: SYSTEM & STATUS (2-COLUMN STANDARD) -->
            <Grid x:Name=""TabPanel4"" Visibility=""Collapsed"">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width=""*""/>
                    <ColumnDefinition Width=""16""/>
                    <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>

                <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
                    <DockPanel>
                        <DockPanel DockPanel.Dock=""Top"" Margin=""0,0,0,10"">
                            <TextBlock Text=""&#128225; LIVE-STATUS &amp; WARTUNG (1s AUTO-REFRESH)"" Tag=""i18n:sys_live_title"" Style=""{StaticResource SectionTitle}"" Margin=""0""/>
                            <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"" VerticalAlignment=""Center"">
                                <Ellipse Width=""8"" Height=""8"" Fill=""#22C55E"" Margin=""0,0,6,0""/>
                                <TextBlock Text=""BEREIT"" Tag=""i18n:sys_badge_ready"" Foreground=""#4ADE80"" FontWeight=""Bold"" FontSize=""11.5""/>
                            </StackPanel>
                        </DockPanel>
                        <Border DockPanel.Dock=""Top"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12"" Margin=""0,0,0,12"">
                            <TextBlock x:Name=""TxtSystemLiveStatus"" Text=""Lade Live-Status..."" FontFamily=""Consolas"" FontSize=""12"" Foreground=""#D0D0E2"" TextWrapping=""Wrap""/>
                        </Border>
                        <StackPanel DockPanel.Dock=""Bottom"" VerticalAlignment=""Bottom"">
                            <Button x:Name=""BtnReloadSettings"" Content=""&#128260; settings.json von Disk neu laden"" Tag=""i18n:sys_btn_reload"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,8""/>
                            <Button x:Name=""BtnOpenGitHub"" Content=""&#127760; GitHub-Repository öffnen"" Tag=""i18n:sys_btn_github"" Style=""{StaticResource DarkButton}""/>
                        </StackPanel>
                    </DockPanel>
                </Border>

                <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
                    <DockPanel>
                        <TextBlock DockPanel.Dock=""Top"" Text=""&#128736; DIAGNOSE, DEBUG &amp; ABLAGE"" Tag=""i18n:sys_diag_title"" Style=""{StaticResource SectionTitle}""/>
                        <CheckBox x:Name=""ChkDebug"" DockPanel.Dock=""Top"" Content=""Erweitertes Debug-Logging im Streamer.bot-Log aktivieren"" Tag=""i18n:sys_debug_chk"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,12""/>
                        <Border DockPanel.Dock=""Top"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12"">
                            <TextBlock Text=""&#128190; Einheitliche Plugin-Ablagestruktur:&#10;• plugins\sbot_music\data\settings.json&#10;• plugins\sbot_music\data\backups\ (10er-Rotation)&#10;• plugins\sbot_music\data\spotify_client_id.txt (DPAPI)&#10;• plugins\sbot_music\data\spotify_auth.txt (DPAPI)&#10;• plugins\sbot_music\data\tidal_client_id.txt (DPAPI)&#10;• plugins\sbot_music\data\tidal_auth.txt (DPAPI)&#10;• plugins\sbot_music\data\youtube_api_key.txt (DPAPI)&#10;• plugins\sbot_music\updates\&lt;ver|dev-sha&gt;\"" Style=""{StaticResource MutedHint}""/>
                        </Border>
                        <Grid DockPanel.Dock=""Bottom"" VerticalAlignment=""Bottom"" Margin=""0,12,0,0"">
                            <Grid.RowDefinitions>
                                <RowDefinition Height=""Auto""/>
                                <RowDefinition Height=""8""/>
                                <RowDefinition Height=""Auto""/>
                            </Grid.RowDefinitions>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""*""/>
                                <ColumnDefinition Width=""8""/>
                                <ColumnDefinition Width=""*""/>
                            </Grid.ColumnDefinitions>
                            <Button x:Name=""BtnOpenPluginDir"" Grid.Row=""0"" Grid.Column=""0"" Content=""&#128194; Plugin-Ordner"" Tag=""i18n:sys_btn_plugin_dir"" Style=""{StaticResource DarkButton}""/>
                            <Button x:Name=""BtnOpenDataDir"" Grid.Row=""0"" Grid.Column=""2"" Content=""&#128193; Data-Ordner"" Tag=""i18n:sys_btn_data_dir"" Style=""{StaticResource DarkButton}""/>
                            <Button x:Name=""BtnOpenBackupsDir"" Grid.Row=""2"" Grid.Column=""0"" Content=""&#128450; Backups-Ordner"" Tag=""i18n:sys_btn_backups_dir"" Style=""{StaticResource DarkButton}""/>
                            <Button x:Name=""BtnMigrate"" Grid.Row=""2"" Grid.Column=""2"" Content=""&#128203; Legacy-Migration"" Tag=""i18n:sys_btn_migrate"" Style=""{StaticResource AmberButton}""/>
                        </Grid>
                    </DockPanel>
                </Border>
            </Grid>

            <!-- TAB 6: CHANGELOG (Standard-Layout) -->
            <Border x:Name=""TabPanel5"" Visibility=""Collapsed"" Style=""{StaticResource CardStyle}"">
                <DockPanel>
                    <DockPanel DockPanel.Dock=""Top"" Margin=""0,0,0,8"">
                        <TextBlock Text=""&#128220; LETZTE FIXES &amp; ÄNDERUNGEN (GITHUB)"" Tag=""i18n:chg_title"" Style=""{StaticResource SectionTitle}"" VerticalAlignment=""Center"" Margin=""0""/>
                        <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"">
                            <Button x:Name=""BtnChangelogDev"" Content=""&#127991; Dev-Commits"" Style=""{StaticResource DarkButton}"" Margin=""0,0,6,0""/>
                            <Button x:Name=""BtnChangelogStable"" Content=""&#128230; Releases"" Style=""{StaticResource DarkButton}"" Margin=""0,0,6,0""/>
                            <Button x:Name=""BtnChangelogRefresh"" Content=""&#128260; Aktualisieren"" Tag=""i18n:chg_btn_refresh"" Style=""{StaticResource DarkButton}"" Margin=""0,0,6,0""/>
                            <Button x:Name=""BtnChangelogOpenGitHub"" Content=""&#127760; Auf GitHub öffnen"" Style=""{StaticResource DarkButton}""/>
                        </StackPanel>
                    </DockPanel>
                    <TextBlock x:Name=""TxtChangelogMeta"" DockPanel.Dock=""Top"" Text=""Lade Changelog..."" Foreground=""#9A9AB0"" FontSize=""11.5"" Margin=""0,0,0,10""/>
                    <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
                        <StackPanel x:Name=""PnlChangelogList"" Margin=""0,0,4,0""/>
                    </ScrollViewer>
                </DockPanel>
            </Border>
        </Grid>
    </DockPanel>
</Window>";
    }

    private Window BuildSettingsWindow()
    {
        Window win = (Window)XamlReader.Parse(BuildSettingsXaml());
        ImageSource icon = CreatePluginWindowIcon();
        if (icon != null) win.Icon = icon;

        win.SourceInitialized += delegate
        {
            try { TryEnableDarkTitleBar(new WindowInteropHelper(win).Handle); } catch { }
        };

        bool isWindowClosed = false;
        PluginSettings working = LoadSettings(true).Clone();
        string currentUiLang = ResolveGuiLanguage(working.Language);
        Action<string> applyGuiLanguage = null;
        DateTime lastKnownSettingsWriteUtc = File.Exists(GetSettingsFilePath())
            ? File.GetLastWriteTimeUtc(GetSettingsFilePath())
            : DateTime.MinValue;
        int updateCheckSeq = 0;

        Func<byte, byte, byte, SolidColorBrush> rgb = delegate (byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        };

        // Header & Footer
        var txtHeaderVer = (TextBlock)win.FindName("TxtHeaderVer");
        var bdChanBadge = (Border)win.FindName("BdChanBadge");
        var txtChanBadge = (TextBlock)win.FindName("TxtChanBadge");
        var txtFooterStatus = (TextBlock)win.FindName("TxtFooterStatus");
        var btnResetDefaults = (Button)win.FindName("BtnResetDefaults");
        var btnCancel = (Button)win.FindName("BtnCancel");
        var btnSave = (Button)win.FindName("BtnSave");

        // Top Nav & Panels
        var navBtns = new Button[]
        {
            (Button)win.FindName("NavBtn0"),
            (Button)win.FindName("NavBtn1"),
            (Button)win.FindName("NavBtn2"),
            (Button)win.FindName("NavBtn3"),
            (Button)win.FindName("NavBtn4"),
            (Button)win.FindName("NavBtn5")
        };
        var tabPanels = new UIElement[]
        {
            (UIElement)win.FindName("TabPanel0"),
            (UIElement)win.FindName("TabPanel1"),
            (UIElement)win.FindName("TabPanel2"),
            (UIElement)win.FindName("TabPanel3"),
            (UIElement)win.FindName("TabPanel4"),
            (UIElement)win.FindName("TabPanel5")
        };

        // Tab 1 Sub-Nav & Fluid WrapPanels
        var subBtns = new Button[]
        {
            (Button)win.FindName("Tab1SubBtn0"),
            (Button)win.FindName("Tab1SubBtn1"),
            (Button)win.FindName("Tab1SubBtn2"),
            (Button)win.FindName("Tab1SubBtn3")
        };
        var subPanels = new UIElement[]
        {
            (UIElement)win.FindName("Tab1SubPanel0"),
            (UIElement)win.FindName("Tab1SubPanel1"),
            (UIElement)win.FindName("Tab1SubPanel2"),
            (UIElement)win.FindName("Tab1SubPanel3")
        };
        var svTab1_0 = (ScrollViewer)win.FindName("Tab1SubPanel0");
        var wpTab1_0 = (WrapPanel)win.FindName("Tab1Wrap0");
        var svTab1_1 = (ScrollViewer)win.FindName("Tab1SubPanel1");
        var wpTab1_1 = (WrapPanel)win.FindName("Tab1Wrap1");
        var svTab1_2 = (ScrollViewer)win.FindName("Tab1SubPanel2");
        var wpTab1_2 = (WrapPanel)win.FindName("Tab1Wrap2");
        var svTab2 = (ScrollViewer)win.FindName("TabPanel1");
        var wpTab2 = (WrapPanel)win.FindName("Tab2Wrap0");

        // Tab 1 Controls
        var txtLiveTrackTitle = (TextBlock)win.FindName("TxtLiveTrackTitle");
        var txtLiveTrackArtist = (TextBlock)win.FindName("TxtLiveTrackArtist");
        var txtLiveTrackMeta = (TextBlock)win.FindName("TxtLiveTrackMeta");
        var btnLivePlay = (Button)win.FindName("BtnLivePlay");
        var btnLivePause = (Button)win.FindName("BtnLivePause");
        var btnLiveSkip = (Button)win.FindName("BtnLiveSkip");
        var btnLiveSyncNow = (Button)win.FindName("BtnLiveSyncNow");
        var chkQueueEnabled = (CheckBox)win.FindName("ChkQueueEnabled");
        var chkBroadcastOverlay = (CheckBox)win.FindName("ChkBroadcastOverlay");
        var txtQueueHeaderCount = (TextBlock)win.FindName("TxtQueueHeaderCount");
        var listQueue = (ListBox)win.FindName("ListQueue");
        var btnQueueRemoveSel = (Button)win.FindName("BtnQueueRemoveSel");
        var btnQueueClear = (Button)win.FindName("BtnQueueClear");

        var txtMaxQueueSize = (TextBox)win.FindName("TxtMaxQueueSize");
        var txtMaxPerUser = (TextBox)win.FindName("TxtMaxPerUser");
        var txtMaxDurationSec = (TextBox)win.FindName("TxtMaxDurationSec");
        var txtUserCooldown = (TextBox)win.FindName("TxtUserCooldown");
        var txtGlobalCooldown = (TextBox)win.FindName("TxtGlobalCooldown");
        var chkPreventDuplicates = (CheckBox)win.FindName("ChkPreventDuplicates");
        var chkBlockExplicit = (CheckBox)win.FindName("ChkBlockExplicit");
        var chkAutoRefund = (CheckBox)win.FindName("ChkAutoRefund");
        var txtBlacklistWords = (TextBox)win.FindName("TxtBlacklistWords");
        var txtBlacklistArtists = (TextBox)win.FindName("TxtBlacklistArtists");

        var cmbPermRequest = (ComboBox)win.FindName("CmbPermRequest");
        var cmbPermSkip = (ComboBox)win.FindName("CmbPermSkip");
        var cmbPermVoteSkip = (ComboBox)win.FindName("CmbPermVoteSkip");
        var cmbPermQueueToggle = (ComboBox)win.FindName("CmbPermQueueToggle");
        var cmbPermPlayback = (ComboBox)win.FindName("CmbPermPlayback");
        var cmbPermQueueManage = (ComboBox)win.FindName("CmbPermQueueManage");
        var cmbPermWrongSong = (ComboBox)win.FindName("CmbPermWrongSong");
        var chkVoteSkipEnabled = (CheckBox)win.FindName("ChkVoteSkipEnabled");
        var txtVoteSkipThreshold = (TextBox)win.FindName("TxtVoteSkipThreshold");

        // Tab 1.3 Live Variables
        var cmbVarCat = (ComboBox)win.FindName("CmbVarCat");
        var txtVarSearch = (TextBox)win.FindName("TxtVarSearch");
        var btnVarReload = (Button)win.FindName("BtnVarReload");
        var listPluginVars = (ListBox)win.FindName("ListPluginVars");
        var txtVarSelKey = (TextBlock)win.FindName("TxtVarSelKey");
        var txtVarSelDesc = (TextBlock)win.FindName("TxtVarSelDesc");
        var txtVarEditVal = (TextBox)win.FindName("TxtVarEditVal");
        var btnVarApply = (Button)win.FindName("BtnVarApply");
        var btnVarReset = (Button)win.FindName("BtnVarReset");
        var btnVarUnset = (Button)win.FindName("BtnVarUnset");
        var txtCustomVarKey = (TextBox)win.FindName("TxtCustomVarKey");
        var txtCustomVarVal = (TextBox)win.FindName("TxtCustomVarVal");
        var btnCustomVarApply = (Button)win.FindName("BtnCustomVarApply");

        // Tab 2 Provider Controls
        var chkSpotifyEnabled = (CheckBox)win.FindName("ChkSpotifyEnabled");
        var chkCrossResolveSpotify = (CheckBox)win.FindName("ChkCrossResolveSpotify");
        var chkRejectUnresolvedSpotify = (CheckBox)win.FindName("ChkRejectUnresolvedSpotify");
        var cmbSpotifyMatchStrictness = (ComboBox)win.FindName("CmbSpotifyMatchStrictness");
        var pwdSpotifyClientId = (PasswordBox)win.FindName("PwdSpotifyClientId");
        var txtSpotifyClientId = (TextBox)win.FindName("TxtSpotifyClientId");
        var btnToggleSpotifyClientId = (Button)win.FindName("BtnToggleSpotifyClientId");
        var txtSpotifyAuthStatus = (TextBlock)win.FindName("TxtSpotifyAuthStatus");
        var btnSpotifyConnect = (Button)win.FindName("BtnSpotifyConnect");
        var btnSpotifyDisconnect = (Button)win.FindName("BtnSpotifyDisconnect");
        var btnSpotifyLoadDevices = (Button)win.FindName("BtnSpotifyLoadDevices");
        var pnlSpotifyManualCallback = (Border)win.FindName("PnlSpotifyManualCallback");
        var txtSpotifyManualCallback = (TextBox)win.FindName("TxtSpotifyManualCallback");
        var btnSpotifyCompleteManual = (Button)win.FindName("BtnSpotifyCompleteManual");
        var btnOpenSpotifyPortal = (Button)win.FindName("BtnOpenSpotifyPortal");
        var btnCopySpotifyRedirect = (Button)win.FindName("BtnCopySpotifyRedirect");
        var txtSpotifyRedirectPreview = (TextBlock)win.FindName("TxtSpotifyRedirectPreview");
        var cmbSpotifyDevice = (ComboBox)win.FindName("CmbSpotifyDevice");

        var chkTidalEnabled = (CheckBox)win.FindName("ChkTidalEnabled");
        var pwdTidalClientId = (PasswordBox)win.FindName("PwdTidalClientId");
        var txtTidalClientId = (TextBox)win.FindName("TxtTidalClientId");
        var btnToggleTidalClientId = (Button)win.FindName("BtnToggleTidalClientId");
        var txtTidalAuthStatus = (TextBlock)win.FindName("TxtTidalAuthStatus");
        var btnTidalConnect = (Button)win.FindName("BtnTidalConnect");
        var btnTidalDisconnect = (Button)win.FindName("BtnTidalDisconnect");
        var pnlTidalManualCallback = (Border)win.FindName("PnlTidalManualCallback");
        var txtTidalManualCallback = (TextBox)win.FindName("TxtTidalManualCallback");
        var btnTidalCompleteManual = (Button)win.FindName("BtnTidalCompleteManual");
        var btnOpenTidalPortal = (Button)win.FindName("BtnOpenTidalPortal");
        var btnCopyTidalRedirect = (Button)win.FindName("BtnCopyTidalRedirect");
        var txtTidalRedirectPreview = (TextBlock)win.FindName("TxtTidalRedirectPreview");
        var chkYouTubeEnabled = (CheckBox)win.FindName("ChkYouTubeEnabled");
        var pwdYouTubeKey = (PasswordBox)win.FindName("PwdYouTubeKey");
        var txtYouTubeKey = (TextBox)win.FindName("TxtYouTubeKey");
        var btnToggleYouTubeKey = (Button)win.FindName("BtnToggleYouTubeKey");
        var btnSaveYouTubeKey = (Button)win.FindName("BtnSaveYouTubeKey");
        var btnOpenYouTubePortal = (Button)win.FindName("BtnOpenYouTubePortal");

        var chkSmtcEnabled = (CheckBox)win.FindName("ChkSmtcEnabled");
        var chkAmazonEnabled = (CheckBox)win.FindName("ChkAmazonEnabled");
        var chkAppleEnabled = (CheckBox)win.FindName("ChkAppleEnabled");
        var chkOpenDeepLink = (CheckBox)win.FindName("ChkOpenDeepLink");
        var chkSmtcAutoPlay = (CheckBox)win.FindName("ChkSmtcAutoPlay");
        var cmbTargetPlayerMode = (ComboBox)win.FindName("CmbTargetPlayerMode");
        var cmbDeepLinkLaunchMode = (ComboBox)win.FindName("CmbDeepLinkLaunchMode");
        var txtSmtcFilter = (TextBox)win.FindName("TxtSmtcFilter");
        var txtOAuthPort = (TextBox)win.FindName("TxtOAuthPort");

        // Tab 3 Language
        var cmbLanguage = (ComboBox)win.FindName("CmbLanguage");
        var listMsgKeys = (ListBox)win.FindName("ListMsgKeys");
        var txtMsgKeyLabel = (TextBlock)win.FindName("TxtMsgKeyLabel");
        var txtMsgEditor = (TextBox)win.FindName("TxtMsgEditor");
        var btnMsgApply = (Button)win.FindName("BtnMsgApply");
        var btnMsgReset = (Button)win.FindName("BtnMsgReset");

        // Tab 4 Update
        var rbChanStable = (RadioButton)win.FindName("RbChanStable");
        var rbChanDev = (RadioButton)win.FindName("RbChanDev");
        var chkCheckForUpdates = (CheckBox)win.FindName("ChkCheckForUpdates");
        var chkUpdateNotifyChat = (CheckBox)win.FindName("ChkUpdateNotifyChat");
        var pwdGitHubToken = (PasswordBox)win.FindName("PwdGitHubToken");
        var btnSaveGitHubToken = (Button)win.FindName("BtnSaveGitHubToken");
        var btnOpenGitHubTokenPortal = (Button)win.FindName("BtnOpenGitHubTokenPortal");
        var bdUpdBanner = (Border)win.FindName("BdUpdBanner");
        var txtUpdBannerVer = (TextBlock)win.FindName("TxtUpdBannerVer");
        var txtUpdBannerRemote = (TextBlock)win.FindName("TxtUpdBannerRemote");
        var txtUpdBannerStatus = (TextBlock)win.FindName("TxtUpdBannerStatus");
        var btnCheckNow = (Button)win.FindName("BtnCheckNow");
        var btnDlUpdate = (Button)win.FindName("BtnDlUpdate");
        var btnRollback = (Button)win.FindName("BtnRollback");
        var btnOpenUpdDir = (Button)win.FindName("BtnOpenUpdDir");

        // Tab 5 System
        var txtSystemLiveStatus = (TextBlock)win.FindName("TxtSystemLiveStatus");
        var btnReloadSettings = (Button)win.FindName("BtnReloadSettings");
        var btnOpenGitHub = (Button)win.FindName("BtnOpenGitHub");
        var chkDebug = (CheckBox)win.FindName("ChkDebug");
        var btnOpenPluginDir = (Button)win.FindName("BtnOpenPluginDir");
        var btnOpenDataDir = (Button)win.FindName("BtnOpenDataDir");
        var btnOpenBackupsDir = (Button)win.FindName("BtnOpenBackupsDir");
        var btnMigrate = (Button)win.FindName("BtnMigrate");

        // Tab 6 Changelog
        var btnChangelogDev = (Button)win.FindName("BtnChangelogDev");
        var btnChangelogStable = (Button)win.FindName("BtnChangelogStable");
        var btnChangelogRefresh = (Button)win.FindName("BtnChangelogRefresh");
        var pnlChangelogList = (StackPanel)win.FindName("PnlChangelogList");
        var txtChangelogMeta = (TextBlock)win.FindName("TxtChangelogMeta");
        var btnChangelogOpenGitHub = (Button)win.FindName("BtnChangelogOpenGitHub");

        // Populate dropdowns
        string[] roleItems = new string[] { "everyone", "follower", "subscriber", "vip", "moderator", "broadcaster" };
        ComboBox[] roleCombos = new ComboBox[] { cmbPermRequest, cmbPermSkip, cmbPermVoteSkip, cmbPermQueueToggle, cmbPermPlayback, cmbPermQueueManage, cmbPermWrongSong };
        for (int c = 0; c < roleCombos.Length; c++)
        {
            for (int r = 0; r < roleItems.Length; r++)
                roleCombos[c].Items.Add(roleItems[r]);
        }

        string[] targetModes = new string[] { "auto", "spotify", "tidal", "apple_music", "amazon_music", "youtube_music", "smtc" };
        for (int m = 0; m < targetModes.Length; m++) cmbTargetPlayerMode.Items.Add(targetModes[m]);

        string[] langs = new string[] { "de", "en", "es", "fr", "pt-br", "tr", "nl", "pl", "custom" };
        for (int l = 0; l < langs.Length; l++) cmbLanguage.Items.Add(langs[l]);

        cmbVarCat.Items.Add("Alle");
        cmbVarCat.Items.Add("Queue");
        cmbVarCat.Items.Add("Now Playing");
        cmbVarCat.Items.Add("Update");
        cmbVarCat.Items.Add("System");
        cmbVarCat.SelectedIndex = 0;

        for (int k = 0; k < CustomMessageKeys.Length; k++)
            listMsgKeys.Items.Add(CustomMessageKeys[k]);

        // Responsives Masonry-Kachel-Layout (3 -> 2 -> 1 Spalte, 100% Height)
        ReplaceWrapPanelWithMasonry(svTab1_0, wpTab1_0, 340.0, 3, 14.0);
        ReplaceWrapPanelWithMasonry(svTab1_1, wpTab1_1, 340.0, 3, 14.0);
        ReplaceWrapPanelWithMasonry(svTab1_2, wpTab1_2, 340.0, 3, 14.0);
        ReplaceWrapPanelWithMasonry(svTab2, wpTab2, 340.0, 3, 14.0);

        // 3-State Update Banner Styling (Green / Orange / Red)
        Action<string, string, string, string> styleUpdateBanner = delegate (string state, string verLine, string remoteLine, string statusLine)
        {
            if (state == "ok")
            {
                bdUpdBanner.Background = rgb(20, 43, 32);
                bdUpdBanner.BorderBrush = rgb(34, 197, 94);
                txtUpdBannerVer.Foreground = rgb(74, 222, 128);
                txtUpdBannerRemote.Foreground = rgb(134, 239, 172);
                txtUpdBannerStatus.Foreground = rgb(208, 245, 224);
            }
            else if (state == "outdated")
            {
                bdUpdBanner.Background = rgb(46, 22, 27);
                bdUpdBanner.BorderBrush = rgb(239, 68, 68);
                txtUpdBannerVer.Foreground = rgb(248, 113, 113);
                txtUpdBannerRemote.Foreground = rgb(252, 165, 165);
                txtUpdBannerStatus.Foreground = rgb(254, 202, 202);
            }
            else
            {
                bdUpdBanner.Background = rgb(46, 36, 20);
                bdUpdBanner.BorderBrush = rgb(245, 158, 11);
                txtUpdBannerVer.Foreground = rgb(252, 211, 77);
                txtUpdBannerRemote.Foreground = rgb(252, 211, 77);
                txtUpdBannerStatus.Foreground = rgb(253, 230, 138);
            }
            txtUpdBannerVer.Text = verLine;
            txtUpdBannerRemote.Text = remoteLine;
            txtUpdBannerStatus.Text = statusLine;
        };

        Action updateHeaderBadges = delegate
        {
            bool isDevChan = rbChanDev.IsChecked == true;
            string chanLabel = isDevChan ? "DEV" : "STABLE";
            win.Title = ProjectName + " Settings — v" + ScriptVersion + " (" + chanLabel + ")";
            txtHeaderVer.Text = "v" + ScriptVersion;
            txtChanBadge.Text = chanLabel;
            if (isDevChan)
            {
                bdChanBadge.Background = rgb(58, 43, 18);
                bdChanBadge.BorderBrush = rgb(180, 116, 9);
                txtChanBadge.Foreground = rgb(251, 191, 36);
            }
            else
            {
                bdChanBadge.Background = rgb(20, 50, 34);
                bdChanBadge.BorderBrush = rgb(34, 197, 94);
                txtChanBadge.Foreground = rgb(74, 222, 128);
            }
        };

        Action triggerAsyncUpdateCheck = delegate
        {
            int mySeq = Interlocked.Increment(ref updateCheckSeq);
            bool isDevChan = rbChanDev.IsChecked == true;
            string chan = isDevChan ? "dev" : "stable";
            string installedSha = !string.IsNullOrEmpty(BuiltDevSha) ? BuiltDevSha : GetGlobalStringRaw(VarInstalledDevSha);
            installedSha = (installedSha ?? "").Trim().ToLowerInvariant();
            if (installedSha.StartsWith("dev-", StringComparison.Ordinal)) installedSha = installedSha.Substring(4).Trim();
            if (installedSha.Length > 7) installedSha = installedSha.Substring(0, 7);
            string installedLine = isDevChan
                ? "v" + ScriptVersion + (string.IsNullOrEmpty(installedSha) ? " • Commit unbekannt" : " • Commit " + installedSha) + " (DEV)"
                : "v" + ScriptVersion + " (STABLE)";
            styleUpdateBanner("unknown", installedLine, "Remote-Version: wird geprüft...", "Abgleich mit GitHub läuft...");

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = CheckRemoteUpdateInfo(chan, out string remoteLabel, out string _, out string _, out bool avail, out string err);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        if (isWindowClosed || mySeq != updateCheckSeq) return;
                        if (!ok)
                            styleUpdateBanner("unknown", installedLine, "Remote-Version: unbekannt", "Prüfung fehlgeschlagen: " + err);
                        else if (avail)
                            styleUpdateBanner("outdated", installedLine, "Remote-Version: " + remoteLabel, "Update verfügbar! Klicke unten auf Herunterladen.");
                        else
                            styleUpdateBanner("ok", installedLine, "Remote-Version: " + remoteLabel, "Aktuellste Version installiert.");
                    });
                }
                catch { }
            });
        };

        // Bind settings -> UI
        Action bindToUi = delegate
        {
            chkQueueEnabled.IsChecked = working.QueueEnabled;
            chkBroadcastOverlay.IsChecked = working.BroadcastNowPlayingOverlay;
            txtMaxQueueSize.Text = working.MaxQueueSize.ToString(CultureInfo.InvariantCulture);
            txtMaxPerUser.Text = working.MaxRequestsPerUser.ToString(CultureInfo.InvariantCulture);
            txtMaxDurationSec.Text = working.MaxTrackDurationSec.ToString(CultureInfo.InvariantCulture);
            txtUserCooldown.Text = working.UserCooldownSec.ToString(CultureInfo.InvariantCulture);
            txtGlobalCooldown.Text = working.GlobalCooldownSec.ToString(CultureInfo.InvariantCulture);
            chkPreventDuplicates.IsChecked = working.PreventDuplicates;
            chkBlockExplicit.IsChecked = working.BlockExplicitTracks;
            chkAutoRefund.IsChecked = working.AutoRefundFailedRewards;
            txtBlacklistWords.Text = working.BlacklistWordsCsv ?? "";
            txtBlacklistArtists.Text = working.BlacklistArtistsCsv ?? "";

            cmbPermRequest.SelectedItem = working.PermRequest;
            cmbPermSkip.SelectedItem = working.PermSkip;
            cmbPermVoteSkip.SelectedItem = working.PermVoteSkip;
            cmbPermQueueToggle.SelectedItem = working.PermQueueToggle;
            cmbPermPlayback.SelectedItem = working.PermPlaybackControl;
            cmbPermQueueManage.SelectedItem = working.PermQueueManage;
            cmbPermWrongSong.SelectedItem = working.PermWrongSong;
            chkVoteSkipEnabled.IsChecked = working.VoteSkipEnabled;
            txtVoteSkipThreshold.Text = working.VoteSkipThreshold.ToString(CultureInfo.InvariantCulture);

            chkSpotifyEnabled.IsChecked = working.SpotifyEnabled;
            chkCrossResolveSpotify.IsChecked = working.CrossResolveToSpotify;
            chkRejectUnresolvedSpotify.IsChecked = working.RejectUnresolvedSpotifyFallback;
            string strictness = NormalizeSpotifyMatchStrictness(working.SpotifyMatchStrictness);
            for (int si = 0; si < cmbSpotifyMatchStrictness.Items.Count; si++)
            {
                if (cmbSpotifyMatchStrictness.Items[si] is ComboBoxItem cbi &&
                    string.Equals(cbi.Tag as string, strictness, StringComparison.OrdinalIgnoreCase))
                {
                    cmbSpotifyMatchStrictness.SelectedIndex = si;
                    break;
                }
            }
            string spCid = GetSpotifyClientId();
            pwdSpotifyClientId.Password = spCid;
            txtSpotifyClientId.Text = spCid;

            cmbSpotifyDevice.Items.Clear();
            cmbSpotifyDevice.Items.Add(new ComboBoxItem { Content = "(Aktives Gerät automatisch)", Tag = "" });
            if (!string.IsNullOrWhiteSpace(working.SpotifyPreferredDeviceId))
            {
                string devLabel = !string.IsNullOrWhiteSpace(working.SpotifyPreferredDeviceName)
                    ? working.SpotifyPreferredDeviceName
                    : ("Gespeichertes Gerät (" + working.SpotifyPreferredDeviceId + ")");
                cmbSpotifyDevice.Items.Add(new ComboBoxItem { Content = devLabel, Tag = working.SpotifyPreferredDeviceId });
                cmbSpotifyDevice.SelectedIndex = 1;
            }
            else
            {
                cmbSpotifyDevice.SelectedIndex = 0;
            }
            chkTidalEnabled.IsChecked = working.TidalEnabled;
            string tiCid = GetTidalClientId();
            pwdTidalClientId.Password = tiCid;
            txtTidalClientId.Text = tiCid;
            chkYouTubeEnabled.IsChecked = working.YouTubeEnabled;
            string ytKey = ReadSecretFile(YouTubeApiKeyFileName);
            pwdYouTubeKey.Password = ytKey;
            txtYouTubeKey.Text = ytKey;
            chkSmtcEnabled.IsChecked = working.SmtcEnabled;
            chkAmazonEnabled.IsChecked = working.AmazonMusicEnabled;
            chkAppleEnabled.IsChecked = working.AppleMusicEnabled;
            chkOpenDeepLink.IsChecked = working.OpenDeepLinkOnSmtcAdvance;
            chkSmtcAutoPlay.IsChecked = working.SmtcAutoPlayAfterDeepLink;
            cmbTargetPlayerMode.SelectedItem = NormalizeTargetPlayerMode(working.TargetPlayerMode);
            string launchModeNorm = NormalizeDeepLinkLaunchMode(working.DeepLinkLaunchMode);
            cmbDeepLinkLaunchMode.SelectedIndex = launchModeNorm == "web" ? 1 : 0;
            txtSmtcFilter.Text = working.SmtcAppFilterCsv ?? "";
            txtOAuthPort.Text = working.OAuthCallbackPort.ToString(CultureInfo.InvariantCulture);
            string liveRedirect = "Redirect-URI: http://127.0.0.1:" + working.OAuthCallbackPort.ToString(CultureInfo.InvariantCulture) + "/callback";
            txtSpotifyRedirectPreview.Text = liveRedirect;
            txtTidalRedirectPreview.Text = liveRedirect;

            cmbLanguage.SelectedItem = working.Language;
            rbChanDev.IsChecked = string.Equals(working.UpdateChannel, "dev", StringComparison.OrdinalIgnoreCase);
            rbChanStable.IsChecked = !rbChanDev.IsChecked;
            chkCheckForUpdates.IsChecked = working.CheckForUpdates;
            chkUpdateNotifyChat.IsChecked = working.UpdateNotifyChat;
            chkDebug.IsChecked = working.DebugMode;

            OAuthTokenData spTok = LoadOAuthToken(SpotifyAuthFileName);
            txtSpotifyAuthStatus.Text = spTok != null && !string.IsNullOrEmpty(spTok.RefreshToken)
                ? "Status: Verbunden (DPAPI-verschlüsselt)"
                : "Status: Nicht verbunden";
            OAuthTokenData tiTok = LoadOAuthToken(TidalAuthFileName);
            txtTidalAuthStatus.Text = tiTok != null && !string.IsNullOrEmpty(tiTok.RefreshToken)
                ? "Status: Verbunden (DPAPI-verschlüsselt)"
                : "Status: Nicht verbunden";

            updateHeaderBadges();
            if (applyGuiLanguage != null) applyGuiLanguage(working.Language);
            txtFooterStatus.Text = UiTextFmt("status_ready", currentUiLang, FormatChatSafePath(GetSettingsFilePath()));
        };

        // Read UI -> working
        Action readFromUi = delegate
        {
            working.QueueEnabled = chkQueueEnabled.IsChecked == true;
            working.BroadcastNowPlayingOverlay = chkBroadcastOverlay.IsChecked == true;
            if (int.TryParse(txtMaxQueueSize.Text, out int mq)) working.MaxQueueSize = mq;
            if (int.TryParse(txtMaxPerUser.Text, out int mu)) working.MaxRequestsPerUser = mu;
            if (int.TryParse(txtMaxDurationSec.Text, out int md)) working.MaxTrackDurationSec = md;
            if (int.TryParse(txtUserCooldown.Text, out int uc)) working.UserCooldownSec = uc;
            if (int.TryParse(txtGlobalCooldown.Text, out int gc)) working.GlobalCooldownSec = gc;
            working.PreventDuplicates = chkPreventDuplicates.IsChecked == true;
            working.BlockExplicitTracks = chkBlockExplicit.IsChecked == true;
            working.AutoRefundFailedRewards = chkAutoRefund.IsChecked == true;
            working.BlacklistWordsCsv = txtBlacklistWords.Text ?? "";
            working.BlacklistArtistsCsv = txtBlacklistArtists.Text ?? "";

            working.PermRequest = Convert.ToString(cmbPermRequest.SelectedItem ?? "everyone");
            working.PermSkip = Convert.ToString(cmbPermSkip.SelectedItem ?? "moderator");
            working.PermVoteSkip = Convert.ToString(cmbPermVoteSkip.SelectedItem ?? "everyone");
            working.PermQueueToggle = Convert.ToString(cmbPermQueueToggle.SelectedItem ?? "moderator");
            working.PermPlaybackControl = Convert.ToString(cmbPermPlayback.SelectedItem ?? "moderator");
            working.PermQueueManage = Convert.ToString(cmbPermQueueManage.SelectedItem ?? "moderator");
            working.PermWrongSong = Convert.ToString(cmbPermWrongSong.SelectedItem ?? "everyone");
            working.VoteSkipEnabled = chkVoteSkipEnabled.IsChecked == true;
            if (int.TryParse(txtVoteSkipThreshold.Text, out int vt)) working.VoteSkipThreshold = vt;

            working.SpotifyEnabled = chkSpotifyEnabled.IsChecked == true;
            working.CrossResolveToSpotify = chkCrossResolveSpotify.IsChecked == true;
            working.RejectUnresolvedSpotifyFallback = chkRejectUnresolvedSpotify.IsChecked == true;
            if (cmbSpotifyMatchStrictness.SelectedItem is ComboBoxItem strictCbi && strictCbi.Tag is string strictTag)
                working.SpotifyMatchStrictness = NormalizeSpotifyMatchStrictness(strictTag);
            working.SpotifyClientId = "";
            if (cmbSpotifyDevice.SelectedItem is ComboBoxItem devItem)
            {
                string devId = Convert.ToString(devItem.Tag ?? "");
                working.SpotifyPreferredDeviceId = devId;
                working.SpotifyPreferredDeviceName = string.IsNullOrEmpty(devId) ? "" : Convert.ToString(devItem.Content ?? "");
            }
            working.TidalEnabled = chkTidalEnabled.IsChecked == true;
            working.TidalClientId = "";
            working.YouTubeEnabled = chkYouTubeEnabled.IsChecked == true;
            working.SmtcEnabled = chkSmtcEnabled.IsChecked == true;
            working.AmazonMusicEnabled = chkAmazonEnabled.IsChecked == true;
            working.AppleMusicEnabled = chkAppleEnabled.IsChecked == true;
            working.OpenDeepLinkOnSmtcAdvance = chkOpenDeepLink.IsChecked == true;
            working.SmtcAutoPlayAfterDeepLink = chkSmtcAutoPlay.IsChecked == true;
            working.TargetPlayerMode = NormalizeTargetPlayerMode(Convert.ToString(cmbTargetPlayerMode.SelectedItem ?? "auto"));
            if (cmbDeepLinkLaunchMode.SelectedItem is ComboBoxItem launchCbi && launchCbi.Tag is string launchTag)
                working.DeepLinkLaunchMode = NormalizeDeepLinkLaunchMode(launchTag);
            working.SmtcAppFilterCsv = txtSmtcFilter.Text ?? "";
            if (int.TryParse(txtOAuthPort.Text, out int op)) working.OAuthCallbackPort = op;

            working.Language = NormalizeLanguage(Convert.ToString(cmbLanguage.SelectedItem ?? ""));
            working.UpdateChannel = rbChanDev.IsChecked == true ? "dev" : "stable";
            working.CheckForUpdates = chkCheckForUpdates.IsChecked == true;
            working.UpdateNotifyChat = chkUpdateNotifyChat.IsChecked == true;
            working.DebugMode = chkDebug.IsChecked == true;
        };

        // Top tab switching
        Action<int> selectTab = delegate (int idx)
        {
            for (int i = 0; i < tabPanels.Length; i++)
            {
                bool active = i == idx;
                tabPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                navBtns[i].Foreground = active ? rgb(255, 255, 255) : rgb(154, 154, 176);
                navBtns[i].BorderBrush = active ? rgb(145, 70, 255) : Brushes.Transparent;
            }
        };
        for (int i = 0; i < navBtns.Length; i++)
        {
            int captured = i;
            navBtns[i].Click += delegate { selectTab(captured); };
        }

        // Sub-tab switching (Tab 1)
        Action<int> selectSubTab = delegate (int idx)
        {
            for (int i = 0; i < subPanels.Length; i++)
            {
                bool active = i == idx;
                subPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                subBtns[i].Background = active ? rgb(46, 34, 72) : rgb(39, 39, 51);
                subBtns[i].BorderBrush = active ? rgb(145, 70, 255) : rgb(60, 60, 78);
            }
        };
        for (int i = 0; i < subBtns.Length; i++)
        {
            int captured = i;
            subBtns[i].Click += delegate { selectSubTab(captured); };
        }

        // Live queue & status refresh
        Action refreshLiveUi = delegate
        {
            NowPlayingState np;
            List<QueueEntry> qCopy;
            lock (StateLock)
            {
                np = CurrentNowPlaying;
                qCopy = new List<QueueEntry>(QueueItems);
            }
            if (np != null && np.HasTrack)
            {
                txtLiveTrackTitle.Text = np.Title ?? "";
                txtLiveTrackArtist.Text = np.Artist ?? "";
                txtLiveTrackMeta.Text = "Provider: " + (np.Provider ?? "smtc").ToUpperInvariant() +
                    " • Status: " + (np.IsPlaying ? "Spielt" : "Pausiert") +
                    " • " + FormatDurationMs(np.PositionMs) + " / " + FormatDurationMs(np.DurationMs) +
                    (string.IsNullOrEmpty(np.RequestedBy) ? "" : " • Req: @" + np.RequestedBy);
            }
            else
            {
                txtLiveTrackTitle.Text = "Keine Musik erkannt";
                txtLiveTrackArtist.Text = "Warte auf Spotify API oder Windows SMTC...";
                txtLiveTrackMeta.Text = "Provider: — • Status: Pausiert";
            }

            txtQueueHeaderCount.Text = qCopy.Count.ToString(CultureInfo.InvariantCulture) + " Songs";
            int selIdx = listQueue.SelectedIndex;
            listQueue.Items.Clear();
            for (int i = 0; i < qCopy.Count; i++)
            {
                QueueEntry qe = qCopy[i];
                if (qe == null || qe.Track == null) continue;
                listQueue.Items.Add("#" + (i + 1) + " [" + qe.EntryId + "] " + qe.Track.GetDisplayLabel() + " (@" + qe.RequestedBy + ")");
            }
            if (selIdx >= 0 && selIdx < listQueue.Items.Count) listQueue.SelectedIndex = selIdx;

            txtSystemLiveStatus.Text =
                "Version:       v" + ScriptVersion + " (" + working.UpdateChannel.ToUpperInvariant() + ")\n" +
                "Queue aktiv:   " + (working.QueueEnabled ? "JA" : "NEIN") + " (" + qCopy.Count + " Songs)\n" +
                "SMTC Bridge:   " + (SmtcBridgeRunning ? "AKTIV" : "INAKTIV") + (string.IsNullOrEmpty(SmtcBridgeLastError) ? "" : " (" + SmtcBridgeLastError + ")") + "\n" +
                "Aktueller Song:" + (np != null && np.HasTrack ? " " + np.Artist + " — " + np.Title : " (keiner)") + "\n" +
                "Settings-Pfad: " + FormatChatSafePath(GetSettingsFilePath());
        };

        // Live control buttons (off UI thread!)
        btnLivePlay.Click += delegate { ThreadPool.QueueUserWorkItem(delegate { TriggerPlayerPlayPause(true, LoadSettings()); Thread.Sleep(350); SyncNowPlayingTick(); }); };
        btnLivePause.Click += delegate { ThreadPool.QueueUserWorkItem(delegate { TriggerPlayerPlayPause(false, LoadSettings()); Thread.Sleep(350); SyncNowPlayingTick(); }); };
        btnLiveSkip.Click += delegate { ThreadPool.QueueUserWorkItem(delegate { TriggerPlayerSkip(LoadSettings()); Thread.Sleep(450); SyncNowPlayingTick(); }); };
        btnLiveSyncNow.Click += delegate { ThreadPool.QueueUserWorkItem(delegate { SyncNowPlayingTick(); }); };

        btnQueueRemoveSel.Click += delegate
        {
            string sel = listQueue.SelectedItem as string;
            if (string.IsNullOrEmpty(sel)) return;
            int lb = sel.IndexOf('[');
            int rb = sel.IndexOf(']');
            if (lb >= 0 && rb > lb + 1)
            {
                RemoveQueueEntryById(sel.Substring(lb + 1, rb - lb - 1));
                BroadcastMusicState("MUSIC_QUEUE_UPDATE", CurrentNowPlaying, LoadSettings());
                refreshLiveUi();
            }
        };
        btnQueueClear.Click += delegate
        {
            ClearQueueInternal();
            BroadcastMusicState("MUSIC_QUEUE_UPDATE", CurrentNowPlaying, LoadSettings());
            refreshLiveUi();
        };

        // Live Variables Editor
        PluginVarDescriptor[] knownVars = GetKnownPluginVariables();
        var visibleVars = new List<PluginVarDescriptor>();
        Action refreshVarsList = delegate
        {
            string cat = Convert.ToString(cmbVarCat.SelectedItem ?? "Alle");
            string search = (txtVarSearch.Text ?? "").Trim();
            visibleVars.Clear();
            listPluginVars.Items.Clear();
            for (int i = 0; i < knownVars.Length; i++)
            {
                PluginVarDescriptor d = knownVars[i];
                if (cat != "Alle" && !string.Equals(d.Category, cat, StringComparison.OrdinalIgnoreCase)) continue;
                if (search.Length > 0 && d.Key.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                visibleVars.Add(d);
                string cur = GetGlobalStringRaw(d.Key);
                listPluginVars.Items.Add((d.Persisted ? "" : "[TEMP] ") + d.Key + " = " + (string.IsNullOrEmpty(cur) ? "(leer)" : cur));
            }
        };
        btnVarReload.Click += delegate { refreshVarsList(); };
        cmbVarCat.SelectionChanged += delegate { refreshVarsList(); };
        txtVarSearch.TextChanged += delegate { refreshVarsList(); };
        listPluginVars.SelectionChanged += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= visibleVars.Count) return;
            PluginVarDescriptor d = visibleVars[idx];
            txtVarSelKey.Text = d.Key + " (" + d.Type + ")";
            txtVarSelDesc.Text = d.Description;
            txtVarEditVal.Text = GetGlobalStringPreserveSpaces(d.Key);
        };
        btnVarApply.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= visibleVars.Count) return;
            PluginVarDescriptor d = visibleVars[idx];
            SetVar(d.Key, txtVarEditVal.Text ?? "", d.Persisted);
            refreshVarsList();
        };
        btnVarReset.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= visibleVars.Count) return;
            PluginVarDescriptor d = visibleVars[idx];
            SetVar(d.Key, d.DefaultValue, d.Persisted);
            txtVarEditVal.Text = d.DefaultValue;
            refreshVarsList();
        };
        btnVarUnset.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= visibleVars.Count) return;
            CPH.UnsetGlobalVar(visibleVars[idx].Key, visibleVars[idx].Persisted);
            refreshVarsList();
        };
        btnCustomVarApply.Click += delegate
        {
            string k = (txtCustomVarKey.Text ?? "").Trim();
            if (string.IsNullOrEmpty(k)) return;
            SetVar(k, txtCustomVarVal.Text ?? "", true);
            txtFooterStatus.Text = "Global-Variable gesetzt: " + k;
        };

        // Provider OAuth & Secret Buttons (always async on ThreadPool!)
        Action<string> openExternalUrl = delegate (string targetUrl)
        {
            try { Process.Start(new ProcessStartInfo { FileName = targetUrl, UseShellExecute = true }); }
            catch (Exception ex) { txtFooterStatus.Text = "Konnte Browser nicht öffnen: " + SanitizeLogText(ex.Message); }
        };
        Action copyRedirectUriToClipboard = delegate
        {
            readFromUi();
            string uri = "http://127.0.0.1:" + working.OAuthCallbackPort.ToString(CultureInfo.InvariantCulture) + "/callback";
            try
            {
                Clipboard.SetText(uri);
                txtFooterStatus.Text = "Redirect-URI in Zwischenablage kopiert: " + uri;
            }
            catch { txtFooterStatus.Text = "Redirect-URI: " + uri; }
        };
        btnOpenSpotifyPortal.Click += delegate { openExternalUrl("https://developer.spotify.com/dashboard"); };
        btnCopySpotifyRedirect.Click += delegate { copyRedirectUriToClipboard(); };
        btnOpenTidalPortal.Click += delegate { openExternalUrl("https://developer.tidal.com/dashboard"); };
        btnCopyTidalRedirect.Click += delegate { copyRedirectUriToClipboard(); };
        btnOpenYouTubePortal.Click += delegate { openExternalUrl("https://console.cloud.google.com/apis/credentials"); };
        btnOpenGitHubTokenPortal.Click += delegate { openExternalUrl("https://github.com/settings/tokens?type=beta"); };
        txtOAuthPort.TextChanged += delegate
        {
            int p = working.OAuthCallbackPort;
            if (int.TryParse((txtOAuthPort.Text ?? "").Trim(), out int parsedP) && parsedP >= 1024 && parsedP <= 65535)
                p = parsedP;
            string preview = "Redirect-URI: http://127.0.0.1:" + p.ToString(CultureInfo.InvariantCulture) + "/callback";
            txtSpotifyRedirectPreview.Text = preview;
            txtTidalRedirectPreview.Text = preview;
        };

        bool spotifyCidVisible = false;
        Func<string> getSpotifyClientIdFromUi = delegate
        {
            return StripControlChars((spotifyCidVisible ? txtSpotifyClientId.Text : pwdSpotifyClientId.Password) ?? "").Trim();
        };
        btnToggleSpotifyClientId.Click += delegate
        {
            spotifyCidVisible = !spotifyCidVisible;
            if (spotifyCidVisible)
            {
                txtSpotifyClientId.Text = pwdSpotifyClientId.Password ?? "";
                pwdSpotifyClientId.Visibility = Visibility.Collapsed;
                txtSpotifyClientId.Visibility = Visibility.Visible;
                btnToggleSpotifyClientId.Content = "\U0001F648";
            }
            else
            {
                pwdSpotifyClientId.Password = txtSpotifyClientId.Text ?? "";
                txtSpotifyClientId.Visibility = Visibility.Collapsed;
                pwdSpotifyClientId.Visibility = Visibility.Visible;
                btnToggleSpotifyClientId.Content = "\U0001F441";
            }
        };

        bool tidalCidVisible = false;
        Func<string> getTidalClientIdFromUi = delegate
        {
            return StripControlChars((tidalCidVisible ? txtTidalClientId.Text : pwdTidalClientId.Password) ?? "").Trim();
        };
        btnToggleTidalClientId.Click += delegate
        {
            tidalCidVisible = !tidalCidVisible;
            if (tidalCidVisible)
            {
                txtTidalClientId.Text = pwdTidalClientId.Password ?? "";
                pwdTidalClientId.Visibility = Visibility.Collapsed;
                txtTidalClientId.Visibility = Visibility.Visible;
                btnToggleTidalClientId.Content = "\U0001F648";
            }
            else
            {
                pwdTidalClientId.Password = txtTidalClientId.Text ?? "";
                txtTidalClientId.Visibility = Visibility.Collapsed;
                pwdTidalClientId.Visibility = Visibility.Visible;
                btnToggleTidalClientId.Content = "\U0001F441";
            }
        };

        btnSpotifyConnect.Click += delegate
        {
            readFromUi();
            string cid = getSpotifyClientIdFromUi();
            if (!string.IsNullOrEmpty(cid)) SaveSpotifyClientId(cid);
            int port = working.OAuthCallbackPort;
            txtSpotifyAuthStatus.Text = "Status: Browser-Login läuft...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = StartOAuthPkceFlow(
                    "Spotify", cid,
                    "https://accounts.spotify.com/authorize",
                    "https://accounts.spotify.com/api/token",
                    "accounts.spotify.com",
                    "user-read-currently-playing user-read-playback-state user-modify-playback-state",
                    SpotifyAuthFileName, port, out bool needsManual, out string msg);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        txtSpotifyAuthStatus.Text = "Status: " + msg;
                        if (needsManual) pnlSpotifyManualCallback.Visibility = Visibility.Visible;
                        else if (ok) pnlSpotifyManualCallback.Visibility = Visibility.Collapsed;
                    });
                }
                catch { }
            });
        };
        btnSpotifyCompleteManual.Click += delegate
        {
            string rawCb = txtSpotifyManualCallback.Text ?? "";
            txtSpotifyAuthStatus.Text = "Status: Prüfe Callback-URL...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = CompleteManualOAuthPkceFlow("Spotify", rawCb, out string msg);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        txtSpotifyAuthStatus.Text = "Status: " + msg;
                        if (ok)
                        {
                            txtSpotifyManualCallback.Text = "";
                            pnlSpotifyManualCallback.Visibility = Visibility.Collapsed;
                        }
                    });
                }
                catch { }
            });
        };
        btnSpotifyDisconnect.Click += delegate
        {
            SaveOAuthToken(SpotifyAuthFileName, null);
            txtSpotifyAuthStatus.Text = "Status: Getrennt";
            pnlSpotifyManualCallback.Visibility = Visibility.Collapsed;
        };
        btnSpotifyLoadDevices.Click += delegate
        {
            readFromUi();
            ThreadPool.QueueUserWorkItem(delegate
            {
                var devs = SpotifyGetDevices(working);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        cmbSpotifyDevice.Items.Clear();
                        cmbSpotifyDevice.Items.Add(new ComboBoxItem { Content = "(Aktives Gerät automatisch)", Tag = "" });
                        int selectIdx = 0;
                        string savedDevId = working.SpotifyPreferredDeviceId ?? "";
                        for (int i = 0; i < devs.Count; i++)
                        {
                            cmbSpotifyDevice.Items.Add(new ComboBoxItem { Content = devs[i].Value, Tag = devs[i].Key });
                            if (!string.IsNullOrEmpty(savedDevId) &&
                                string.Equals(devs[i].Key, savedDevId, StringComparison.Ordinal))
                                selectIdx = i + 1;
                        }
                        if (!string.IsNullOrEmpty(savedDevId) && selectIdx == 0)
                        {
                            string devLabel = !string.IsNullOrWhiteSpace(working.SpotifyPreferredDeviceName)
                                ? working.SpotifyPreferredDeviceName + " (offline)"
                                : ("Gespeichertes Gerät (" + savedDevId + ")");
                            cmbSpotifyDevice.Items.Add(new ComboBoxItem { Content = devLabel, Tag = savedDevId });
                            selectIdx = cmbSpotifyDevice.Items.Count - 1;
                        }
                        cmbSpotifyDevice.SelectedIndex = selectIdx;
                    });
                }
                catch { }
            });
        };

        btnTidalConnect.Click += delegate
        {
            readFromUi();
            string cid = getTidalClientIdFromUi();
            if (!string.IsNullOrEmpty(cid)) SaveTidalClientId(cid);
            int port = working.OAuthCallbackPort;
            txtTidalAuthStatus.Text = "Status: Browser-Login läuft...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = StartOAuthPkceFlow(
                    "Tidal", cid,
                    "https://login.tidal.com/authorize",
                    "https://auth.tidal.com/v1/oauth2/token",
                    "auth.tidal.com",
                    "user.read search.read playlists.read",
                    TidalAuthFileName, port, out bool needsManual, out string msg);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        txtTidalAuthStatus.Text = "Status: " + msg;
                        if (needsManual) pnlTidalManualCallback.Visibility = Visibility.Visible;
                        else if (ok) pnlTidalManualCallback.Visibility = Visibility.Collapsed;
                    });
                }
                catch { }
            });
        };
        btnTidalCompleteManual.Click += delegate
        {
            string rawCb = txtTidalManualCallback.Text ?? "";
            txtTidalAuthStatus.Text = "Status: Prüfe Callback-URL...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = CompleteManualOAuthPkceFlow("Tidal", rawCb, out string msg);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        txtTidalAuthStatus.Text = "Status: " + msg;
                        if (ok)
                        {
                            txtTidalManualCallback.Text = "";
                            pnlTidalManualCallback.Visibility = Visibility.Collapsed;
                        }
                    });
                }
                catch { }
            });
        };
        btnTidalDisconnect.Click += delegate
        {
            SaveOAuthToken(TidalAuthFileName, null);
            txtTidalAuthStatus.Text = "Status: Getrennt";
            pnlTidalManualCallback.Visibility = Visibility.Collapsed;
        };
        btnToggleYouTubeKey.Click += delegate
        {
            if (txtYouTubeKey.Visibility == Visibility.Visible)
            {
                pwdYouTubeKey.Password = txtYouTubeKey.Text ?? "";
                txtYouTubeKey.Visibility = Visibility.Collapsed;
                pwdYouTubeKey.Visibility = Visibility.Visible;
            }
            else
            {
                txtYouTubeKey.Text = pwdYouTubeKey.Password ?? "";
                pwdYouTubeKey.Visibility = Visibility.Collapsed;
                txtYouTubeKey.Visibility = Visibility.Visible;
            }
        };
        btnSaveYouTubeKey.Click += delegate
        {
            string rawYtKey = (txtYouTubeKey.Visibility == Visibility.Visible ? txtYouTubeKey.Text : pwdYouTubeKey.Password) ?? "";
            rawYtKey = rawYtKey.Trim();
            bool saved = SaveSecretFile(YouTubeApiKeyFileName, rawYtKey);
            pwdYouTubeKey.Password = rawYtKey;
            txtYouTubeKey.Text = rawYtKey;
            txtFooterStatus.Text = saved
                ? (string.IsNullOrEmpty(rawYtKey) ? "YouTube API-Key entfernt." : "YouTube API-Key DPAPI-verschlüsselt gespeichert.")
                : "Fehler: DPAPI-Verschlüsselung fehlgeschlagen!";
        };

        applyGuiLanguage = delegate (string lang)
        {
            currentUiLang = ResolveGuiLanguage(lang);
            ApplyGuiLanguageToTree(win, currentUiLang);
            bool isDev = rbChanDev.IsChecked == true;
            win.Title = UiTextFmt("win_title_fmt", currentUiLang, ScriptVersion, isDev ? "DEV" : "STABLE");
        };

        // Language & Custom Message Editor
        cmbLanguage.SelectionChanged += delegate
        {
            string selLang = Convert.ToString(cmbLanguage.SelectedItem ?? "");
            if (!string.IsNullOrEmpty(selLang))
            {
                working.Language = NormalizeLanguage(selLang);
                applyGuiLanguage(working.Language);
            }
        };
        listMsgKeys.SelectionChanged += delegate
        {
            string key = listMsgKeys.SelectedItem as string;
            if (string.IsNullOrEmpty(key)) return;
            txtMsgKeyLabel.Text = key;
            string lang = Convert.ToString(cmbLanguage.SelectedItem ?? currentUiLang);
            txtMsgEditor.Text = working.CustomMessages != null && working.CustomMessages.TryGetValue(key, out string ov) && !string.IsNullOrEmpty(ov)
                ? ov
                : GetBuiltInMessage(key, lang == "custom" ? "en" : lang);
        };
        btnMsgApply.Click += delegate
        {
            string key = listMsgKeys.SelectedItem as string;
            if (string.IsNullOrEmpty(key)) return;
            if (working.CustomMessages == null) working.CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal);
            working.CustomMessages[key] = txtMsgEditor.Text ?? "";
            cmbLanguage.SelectedItem = "custom";
            txtFooterStatus.Text = "Custom-Text vorgemerkt: " + key;
        };
        btnMsgReset.Click += delegate
        {
            string key = listMsgKeys.SelectedItem as string;
            if (string.IsNullOrEmpty(key)) return;
            if (working.CustomMessages != null) working.CustomMessages.Remove(key);
            txtMsgEditor.Text = GetBuiltInMessage(key, currentUiLang);
        };

        // Update Tab buttons
        rbChanStable.Checked += delegate { updateHeaderBadges(); triggerAsyncUpdateCheck(); };
        rbChanDev.Checked += delegate { updateHeaderBadges(); triggerAsyncUpdateCheck(); };
        var txtTokenStatus = win.FindName("TxtTokenStatus") as TextBlock;
        var btnDelGitHubToken = win.FindName("BtnDelGitHubToken") as Button;
        Action refreshTokenStatus = delegate
        {
            if (txtTokenStatus == null) return;
            string tokPath = Path.Combine(GetDataDirectory(), GitHubTokenFileName);
            bool hasTok = File.Exists(tokPath) && !string.IsNullOrWhiteSpace(ReadSecretFile(GitHubTokenFileName));
            txtTokenStatus.Text = hasTok ? "🔒 Gespeichert in data\\github_token.txt (Windows DPAPI verschlüsselt)" : "Kein lokales Token gespeichert (optional für private Repos)";
            txtTokenStatus.Foreground = hasTok ? rgb(74, 222, 128) : rgb(154, 154, 176);
        };
        refreshTokenStatus();
        btnSaveGitHubToken.Click += delegate
        {
            string val = (pwdGitHubToken.Password ?? "").Trim();
            if (string.IsNullOrEmpty(val)) { txtFooterStatus.Text = "Bitte zuerst ein GitHub-Token eingeben."; return; }
            bool saved = SaveSecretFile(GitHubTokenFileName, val);
            pwdGitHubToken.Password = "";
            refreshTokenStatus();
            txtFooterStatus.Text = saved ? "🔒 GitHub Token DPAPI-verschlüsselt gespeichert." : "Fehler: DPAPI-Verschlüsselung fehlgeschlagen!";
        };
        if (btnDelGitHubToken != null) btnDelGitHubToken.Click += delegate
        {
            try
            {
                string tokPath = Path.Combine(GetDataDirectory(), GitHubTokenFileName);
                if (File.Exists(tokPath)) File.Delete(tokPath);
            }
            catch { }
            pwdGitHubToken.Password = "";
            refreshTokenStatus();
            txtFooterStatus.Text = "🗑 Lokales GitHub-Token entfernt.";
        };
        btnCheckNow.Click += delegate { triggerAsyncUpdateCheck(); };
        btnOpenUpdDir.Click += delegate { OpenDirectoryInExplorer(GetUpdatesDirectory()); };

        Action<string, bool> runDownloadFromGui = delegate (string chanOverride, bool allowDowngrade)
        {
            readFromUi();
            btnDlUpdate.IsEnabled = false;
            btnRollback.IsEnabled = false;
            txtFooterStatus.Text = "Lade Update herunter...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = HandleGetUpdateCommand(working.Language, true, false, chanOverride, allowDowngrade, out string savedPath, out string sbContent, out bool copied, fromGui: true);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        btnDlUpdate.IsEnabled = true;
                        btnRollback.IsEnabled = true;
                        if (ok)
                        {
                            if (!copied && !string.IsNullOrEmpty(sbContent))
                            {
                                try { Clipboard.SetText(sbContent); copied = true; } catch { }
                            }
                            SaveSettings(working);
                            if (File.Exists(GetSettingsFilePath()))
                                lastKnownSettingsWriteUtc = File.GetLastWriteTimeUtc(GetSettingsFilePath());
                            MessageBox.Show(win,
                                "Update gespeichert unter:\n" + FormatChatSafePath(savedPath) +
                                "\n\nDer Inhalt wurde in die Zwischenablage kopiert.\nIn Streamer.bot: Import → Strg+V → Overwrite Existing → Import.\n\nDieses Fenster wird jetzt automatisch geschlossen.",
                                ProjectName + " — Update bereit", MessageBoxButton.OK, MessageBoxImage.Information);
                            win.Close();
                        }
                        else
                        {
                            MessageBox.Show(win, "Update-Download fehlgeschlagen. Details im Streamer.bot-Log.", ProjectName, MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    });
                }
                catch { }
            });
        };

        btnDlUpdate.Click += delegate { runDownloadFromGui(rbChanDev.IsChecked == true ? "dev" : "stable", false); };
        btnRollback.Click += delegate { runDownloadFromGui("stable", true); };

        // System Tab buttons
        btnReloadSettings.Click += delegate
        {
            working = LoadSettings(true).Clone();
            if (File.Exists(GetSettingsFilePath()))
                lastKnownSettingsWriteUtc = File.GetLastWriteTimeUtc(GetSettingsFilePath());
            bindToUi();
            txtFooterStatus.Text = "settings.json neu geladen.";
        };
        btnOpenGitHub.Click += delegate { try { Process.Start(new ProcessStartInfo { FileName = GitHubRepoUrl, UseShellExecute = true }); } catch { } };
        btnOpenPluginDir.Click += delegate { OpenDirectoryInExplorer(GetPluginDirectory()); };
        btnOpenDataDir.Click += delegate { OpenDirectoryInExplorer(GetDataDirectory()); };
        btnOpenBackupsDir.Click += delegate { OpenDirectoryInExplorer(GetSettingsBackupsDirectory()); };
        btnMigrate.Click += delegate
        {
            if (HasLegacySettings())
            {
                ApplyLegacySettingsTo(working);
                SaveSettings(working);
                bindToUi();
                MessageBox.Show(win, "Legacy-GlobalVars wurden erfolgreich in settings.json migriert.", ProjectName, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(win, "Keine Legacy-Einstellungen gefunden.", ProjectName, MessageBoxButton.OK, MessageBoxImage.Information);
            }
        };

        // Changelog Tab
        string activeChangelogMode = "dev";
        Action<string, bool> loadChangelogAsync = delegate (string mode, bool force)
        {
            activeChangelogMode = mode;
            if (txtChangelogMeta != null) txtChangelogMeta.Text = "Lade Changelog von GitHub...";
            pnlChangelogList.Children.Clear();
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<ChangelogEntry> entries = FetchRepositoryChangelog(mode, force, out string err);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke((Action)delegate
                    {
                        pnlChangelogList.Children.Clear();
                        if (!string.IsNullOrEmpty(err))
                        {
                            if (txtChangelogMeta != null) txtChangelogMeta.Text = "Fehler: " + err;
                            return;
                        }
                        if (entries.Count == 0)
                        {
                            if (txtChangelogMeta != null) txtChangelogMeta.Text = "Keine Einträge gefunden.";
                            return;
                        }
                        if (txtChangelogMeta != null)
                            txtChangelogMeta.Text = "Quelle: " + GitHubRepoOwner + "/" + GitHubRepoName + " (Branch: " + (mode == "dev" ? "dev" : "main") + ")  •  " + entries.Count + " Einträge  •  Stand: " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                        for (int i = 0; i < entries.Count; i++)
                        {
                            ChangelogEntry e = entries[i];
                            string badgeText = string.IsNullOrWhiteSpace(e.Badge) ? (mode == "dev" ? "COMMIT" : "RELEASE") : e.Badge.Trim().ToUpperInvariant();
                            SolidColorBrush bBg = rgb(34, 34, 46);
                            SolidColorBrush bBd = rgb(78, 78, 102);
                            SolidColorBrush bFg = rgb(210, 210, 228);
                            if (badgeText == "FIX") { bBg = rgb(20, 50, 34); bBd = rgb(34, 197, 94); bFg = rgb(74, 222, 128); }
                            else if (badgeText == "FEAT" || badgeText == "RELEASE") { bBg = rgb(46, 34, 72); bBd = rgb(145, 70, 255); bFg = rgb(196, 155, 255); }

                            var card = new Border { Background = rgb(23, 23, 30), BorderBrush = rgb(50, 50, 66), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 8) };
                            var stack = new StackPanel();
                            var topDock = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 6) };

                            string openUrl = !string.IsNullOrWhiteSpace(e.Url) ? e.Url : GitHubRepoUrl;
                            var btnOpen = new Button { Content = "↗ GitHub", Style = (Style)win.FindResource("DarkButton"), Padding = new Thickness(10, 3, 10, 3), FontSize = 11.5 };
                            btnOpen.Click += delegate { try { Process.Start(new ProcessStartInfo(openUrl) { UseShellExecute = true }); } catch { } };
                            DockPanel.SetDock(btnOpen, Dock.Right);
                            topDock.Children.Add(btnOpen);

                            var leftMeta = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                            var badge = new Border { Background = bBg, BorderBrush = bBd, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2, 7, 2), Margin = new Thickness(0, 0, 8, 0) };
                            badge.Child = new TextBlock { Text = badgeText, Foreground = bFg, FontSize = 10.5, FontWeight = FontWeights.Bold };
                            leftMeta.Children.Add(badge);
                            if (!string.IsNullOrEmpty(e.RefCode))
                                leftMeta.Children.Add(new TextBlock { Text = e.RefCode, Foreground = rgb(167, 139, 250), FontFamily = new FontFamily("Consolas"), FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
                            if (!string.IsNullOrEmpty(e.DateText))
                                leftMeta.Children.Add(new TextBlock { Text = e.DateText, Foreground = rgb(140, 140, 165), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center });
                            DockPanel.SetDock(leftMeta, Dock.Left);
                            topDock.Children.Add(leftMeta);

                            stack.Children.Add(topDock);
                            stack.Children.Add(new TextBlock { Text = e.Title, Foreground = rgb(240, 240, 248), FontSize = 12.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
                            card.Child = stack;
                            pnlChangelogList.Children.Add(card);
                        }
                    });
                }
                catch { }
            });
        };
        btnChangelogDev.Click += delegate { loadChangelogAsync("dev", false); };
        btnChangelogStable.Click += delegate { loadChangelogAsync("stable", false); };
        btnChangelogRefresh.Click += delegate { loadChangelogAsync(activeChangelogMode, true); };
        if (btnChangelogOpenGitHub != null) btnChangelogOpenGitHub.Click += delegate { try { Process.Start(new ProcessStartInfo(GitHubRepoUrl) { UseShellExecute = true }); } catch { } };

        // Footer Buttons (Standardwerte -> Abbrechen -> Speichern)
        btnResetDefaults.Click += delegate
        {
            if (MessageBox.Show(win, UiText("msg_defaults_confirm", currentUiLang), ProjectName, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                working = PluginSettings.CreateDefaults();
                SaveSettings(working);
                if (File.Exists(GetSettingsFilePath()))
                    lastKnownSettingsWriteUtc = File.GetLastWriteTimeUtc(GetSettingsFilePath());
                ApplySettingsToRuntimeGlobals(working);
                bindToUi();
                txtFooterStatus.Text = UiText("status_defaults_saved", currentUiLang);
            }
        };
        btnCancel.Click += delegate { win.Close(); };
        btnSave.Click += delegate
        {
            readFromUi();
            bool spCidOk = SaveSpotifyClientId(getSpotifyClientIdFromUi());
            bool tiCidOk = SaveTidalClientId(getTidalClientIdFromUi());
            if (SaveSettings(working) && spCidOk && tiCidOk)
            {
                if (File.Exists(GetSettingsFilePath()))
                    lastKnownSettingsWriteUtc = File.GetLastWriteTimeUtc(GetSettingsFilePath());
                applyGuiLanguage(working.Language);
                txtFooterStatus.Text = UiTextFmt("status_saved", currentUiLang, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }
            else
            {
                MessageBox.Show(win, UiText("msg_save_err", currentUiLang), ProjectName, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        // 1s Live Refresh & Bidirectional settings.json Watch
        var liveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        liveTimer.Tick += delegate
        {
            if (isWindowClosed) return;
            try
            {
                string path = GetSettingsFilePath();
                if (File.Exists(path))
                {
                    DateTime diskUtc = File.GetLastWriteTimeUtc(path);
                    if (diskUtc != lastKnownSettingsWriteUtc)
                    {
                        lastKnownSettingsWriteUtc = diskUtc;
                        working = LoadSettings(true).Clone();
                        ApplySettingsToRuntimeGlobals(working);
                        bindToUi();
                    }
                }
                refreshLiveUi();
            }
            catch { }
        };

        win.Closed += delegate
        {
            isWindowClosed = true;
            liveTimer.Stop();
        };

        bindToUi();
        selectTab(0);
        selectSubTab(0);
        refreshVarsList();
        refreshLiveUi();
        triggerAsyncUpdateCheck();
        loadChangelogAsync(working.UpdateChannel == "stable" ? "stable" : "dev", false);
        liveTimer.Start();
        return win;
    }

    // -------------------------------------------------------------------------
    // Responsives Masonry-Kachel-Panel (3 -> 2 -> 1 Spalte, 100% Height)
    // -------------------------------------------------------------------------
    private sealed class MasonryPanel : Panel
    {
        public double MinColumnWidth { get; set; }
        public int MaxColumns { get; set; }
        public double Spacing { get; set; }

        public MasonryPanel()
        {
            MinColumnWidth = 340.0;
            MaxColumns = 3;
            Spacing = 14.0;
        }

        private int GetColumnCount(double availableWidth, int visibleCount)
        {
            int maxAllowed = MaxColumns < 1 ? 1 : MaxColumns;
            if (visibleCount > 0 && visibleCount < maxAllowed)
                maxAllowed = visibleCount;
            if (double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) || availableWidth <= 0)
                return maxAllowed;
            double step = (MinColumnWidth > 1.0 ? MinColumnWidth : 340.0) + Spacing;
            int cols = (int)Math.Floor((availableWidth + Spacing) / step);
            if (cols < 1) cols = 1;
            if (cols > maxAllowed) cols = maxAllowed;
            return cols;
        }

        private static int FindShortestColumn(double[] heights)
        {
            int best = 0;
            double bestVal = heights[0];
            for (int i = 1; i < heights.Length; i++)
            {
                if (heights[i] < bestVal)
                {
                    bestVal = heights[i];
                    best = i;
                }
            }
            return best;
        }

        private static double FindMaxHeight(double[] heights)
        {
            double maxVal = 0.0;
            for (int i = 0; i < heights.Length; i++)
            {
                if (heights[i] > maxVal)
                    maxVal = heights[i];
            }
            return maxVal;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            int visibleCount = 0;
            for (int i = 0; i < InternalChildren.Count; i++)
                if (InternalChildren[i].Visibility != Visibility.Collapsed)
                    visibleCount++;

            int cols = GetColumnCount(availableSize.Width, visibleCount);
            bool infW = double.IsInfinity(availableSize.Width) || double.IsNaN(availableSize.Width);
            double colWidth = infW
                ? MinColumnWidth
                : Math.Floor((availableSize.Width - Spacing * (cols - 1)) / cols);
            if (colWidth < 120.0) colWidth = 120.0;

            double[] colHeights = new double[cols];
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (child.Visibility == Visibility.Collapsed)
                    continue;
                child.Measure(new Size(colWidth, double.PositiveInfinity));
                int shortest = FindShortestColumn(colHeights);
                if (colHeights[shortest] > 0.0)
                    colHeights[shortest] += Spacing;
                colHeights[shortest] += child.DesiredSize.Height;
            }

            double totalW = infW ? cols * colWidth + Spacing * (cols - 1) : availableSize.Width;
            return new Size(totalW, FindMaxHeight(colHeights));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int visibleCount = 0;
            for (int i = 0; i < InternalChildren.Count; i++)
                if (InternalChildren[i].Visibility != Visibility.Collapsed)
                    visibleCount++;

            int cols = GetColumnCount(finalSize.Width, visibleCount);
            double colWidth = Math.Floor((finalSize.Width - Spacing * (cols - 1)) / cols);
            if (colWidth < 120.0) colWidth = 120.0;

            var colItems = new List<UIElement>[cols];
            for (int c = 0; c < cols; c++)
                colItems[c] = new List<UIElement>();

            double[] colHeights = new double[cols];
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (child.Visibility == Visibility.Collapsed)
                    continue;
                int shortest = FindShortestColumn(colHeights);
                if (colHeights[shortest] > 0.0)
                    colHeights[shortest] += Spacing;
                colHeights[shortest] += child.DesiredSize.Height;
                colItems[shortest].Add(child);
            }

            double maxColHeight = FindMaxHeight(colHeights);
            double targetHeight = maxColHeight;
            if (!double.IsInfinity(finalSize.Height) && !double.IsNaN(finalSize.Height) && finalSize.Height > targetHeight)
                targetHeight = finalSize.Height;

            for (int c = 0; c < cols; c++)
            {
                List<UIElement> list = colItems[c];
                if (list.Count == 0)
                    continue;
                double x = c * (colWidth + Spacing);
                double y = 0.0;
                double extra = targetHeight - colHeights[c];
                if (extra < 0.0) extra = 0.0;

                for (int k = 0; k < list.Count; k++)
                {
                    UIElement child = list[k];
                    double h = child.DesiredSize.Height;
                    if (k == list.Count - 1)
                        h += extra;
                    child.Arrange(new Rect(x, y, colWidth, h));
                    y += h + Spacing;
                }
            }

            return new Size(finalSize.Width, targetHeight);
        }
    }

    private static MasonryPanel ReplaceWrapPanelWithMasonry(ScrollViewer sv, WrapPanel wp, double minColumnWidth = 340.0, int maxColumns = 3, double spacing = 14.0)
    {
        if (sv == null || wp == null)
            return null;

        var masonry = new MasonryPanel
        {
            MinColumnWidth = minColumnWidth,
            MaxColumns = maxColumns,
            Spacing = spacing,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 0, 4, 8)
        };

        var items = new List<UIElement>();
        for (int i = 0; i < wp.Children.Count; i++)
            items.Add(wp.Children[i]);
        wp.Children.Clear();

        for (int i = 0; i < items.Count; i++)
        {
            FrameworkElement fe = items[i] as FrameworkElement;
            if (fe != null)
            {
                fe.Width = double.NaN;
                fe.VerticalAlignment = VerticalAlignment.Stretch;
                fe.Margin = new Thickness(0);
            }
            masonry.Children.Add(items[i]);
        }

        sv.Content = masonry;
        return masonry;
    }
}
