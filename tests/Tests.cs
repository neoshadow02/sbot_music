using System;
using System.Collections.Generic;
using System.IO;

public class MockBroadcasterInfo
{
    public string UserId { get; set; }
    public string UserLogin { get; set; }
    public string UserName { get; set; }
}

public class MockCPH
{
    public Dictionary<string, object> Args = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, object> Globals = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    public List<string> SentMessages = new List<string>();
    public List<string> Broadcasts = new List<string>();
    public List<string> RefundedRedemptions = new List<string>();

    public bool TryGetArg<T>(string name, out T value)
    {
        if (Args.TryGetValue(name, out object obj) && obj is T typed)
        {
            value = typed;
            return true;
        }
        value = default(T);
        return false;
    }

    public T GetGlobalVar<T>(string name, bool persisted = true)
    {
        if (Globals.TryGetValue(name, out object obj))
        {
            if (obj is T typed) return typed;
            try { return (T)Convert.ChangeType(obj, typeof(T)); } catch { }
        }
        return default(T);
    }

    public void SetGlobalVar(string name, object value, bool persisted = true) { Globals[name] = value; }
    public void UnsetGlobalVar(string name, bool persisted = true) { Globals.Remove(name); }
    public void SendMessage(string msg, bool bot = true) { SentMessages.Add(msg); }
    public void WebsocketBroadcastJson(string json) { Broadcasts.Add(json); }
    public void LogInfo(string msg) { }
    public void LogWarn(string msg) { }
    public void LogError(string msg) { }
    public MockBroadcasterInfo TwitchGetBroadcaster() { return null; }
    public bool TwitchRedemptionCancel(string rewardId, string redemptionId)
    {
        RefundedRedemptions.Add(rewardId + ":" + redemptionId);
        return true;
    }
}

public class MockCPHBase
{
    public MockCPH CPH = new MockCPH();
}

public class TestableMusicBot : CPHInline
{
    private readonly string _tempDir;
    public string MockOsCulture { get; set; } = "en-US";
    public TestableMusicBot(string tempDir) { _tempDir = tempDir; }
    protected override string GetStreamerBotBaseDirectory() { return _tempDir; }
    protected override string GetOsCultureName() { return MockOsCulture; }
    public string CallDetectSystemLanguage() { return DetectSystemLanguage(); }
    public string CallResolveGuiLanguage(string lang) { return ResolveGuiLanguage(lang); }
    public string CallUiText(string key, string lang) { return UiText(key, lang); }
}

public static class Program
{
    private static int _passed = 0;
    private static int _failed = 0;

    private static void Assert(bool cond, string name)
    {
        if (cond) { _passed++; Console.WriteLine("[PASS] " + name); }
        else { _failed++; Console.WriteLine("[FAIL] " + name); }
    }

    public static int Main()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "sbot_music_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // 1. URL Parser Tests (all 4 providers + search)
            var sp = CPHInline.ParseMusicInput("https://open.spotify.com/track/4cOdK2wGLETKBW3PvgPWqT?si=12345");
            Assert(sp.Provider == "spotify" && sp.TrackId == "4cOdK2wGLETKBW3PvgPWqT", "Parse Spotify URL");

            var ti = CPHInline.ParseMusicInput("https://listen.tidal.com/track/123456789");
            Assert(ti.Provider == "tidal" && ti.TrackId == "123456789", "Parse Tidal URL");

            var yt = CPHInline.ParseMusicInput("https://music.youtube.com/watch?v=dQw4w9WgXcQ&list=RD123");
            Assert(yt.Provider == "youtube" && yt.TrackId == "dQw4w9WgXcQ", "Parse YouTube Music URL");

            var am = CPHInline.ParseMusicInput("https://music.amazon.de/albums/B08XYZ123?trackAsin=B08TRK999");
            Assert(am.Provider == "amazon" && am.TrackId == "B08TRK999" && am.OriginalUrl == "https://music.amazon.de/tracks/B08TRK999", "Parse Amazon Music URL (canonicalized)");

            var apSong = CPHInline.ParseMusicInput("https://music.apple.com/de/song/never-gonna-give-you-up/1559523359");
            Assert(apSong.Provider == "apple" && apSong.TrackId == "1559523359" && apSong.OriginalUrl == "https://music.apple.com/de/song/1559523359", "Parse Apple Music Song URL");

            var apAlbum = CPHInline.ParseMusicInput("https://music.apple.com/us/album/whenever-you-need-somebody/1559523357?i=1559523359");
            Assert(apAlbum.Provider == "apple" && apAlbum.TrackId == "1559523359" && apAlbum.OriginalUrl == "https://music.apple.com/us/album/1559523357?i=1559523359", "Parse Apple Music Album+Track URL");

            Assert(CPHInline.TryNormalizeSafePlaybackDeepLink("https://music.apple.com/de/song/never-gonna-give-you-up/1559523359", out string normAp) && normAp == "https://music.apple.com/de/song/1559523359", "Normalize safe Apple Music deep-link");
            Assert(CPHInline.ParseMusicInput("https://music.apple.evil.com/de/song/test/1559523359").Provider == "invalid", "Reject spoofed Apple Music host");

            var srch = CPHInline.ParseMusicInput("Zelda Breath of the Wild Main Theme");
            Assert(srch.Provider == "search" && srch.Query == "Zelda Breath of the Wild Main Theme", "Parse Plain Search Query");

            // 1b. Security: URL Injection & Deep-Link Hardening Tests
            var evilAmQuery = CPHInline.ParseMusicInput("https://evil.com/phishing?x=music.amazon.de/tracks/B08XYZ123");
            Assert(evilAmQuery.Provider == "invalid", "Reject Amazon Music URL embedded in untrusted host query");

            var evilAmHost = CPHInline.ParseMusicInput("https://music.amazon.evil.com/tracks/B08XYZ123");
            Assert(evilAmHost.Provider == "invalid", "Reject spoofed Amazon Music TLD host");

            var evilSpHost = CPHInline.ParseMusicInput("https://evil.com/open.spotify.com/track/4cOdK2wGLETKBW3PvgPWqT");
            Assert(evilSpHost.Provider == "invalid", "Reject Spotify path on untrusted host");

            var evilYtHost = CPHInline.ParseMusicInput("https://evil.com/music.youtube.com/watch?v=dQw4w9WgXcQ");
            Assert(evilYtHost.Provider == "invalid", "Reject YouTube path on untrusted host");

            var evilHttp = CPHInline.ParseMusicInput("http://open.spotify.com/track/4cOdK2wGLETKBW3PvgPWqT");
            Assert(evilHttp.Provider == "invalid", "Reject non-HTTPS music URL");

            var evilJs = CPHInline.ParseMusicInput("javascript:alert(1)");
            Assert(evilJs.Provider == "invalid", "Reject javascript: scheme");

            var evilFile = CPHInline.ParseMusicInput("file:///C:/Windows/System32/cmd.exe");
            Assert(evilFile.Provider == "invalid", "Reject file:// scheme");

            var evilGeneric = CPHInline.ParseMusicInput("https://evil.com/malware.exe");
            Assert(evilGeneric.Provider == "invalid", "Reject arbitrary https:// URL");

            Assert(CPHInline.TryNormalizeSafePlaybackDeepLink("spotify:track:4cOdK2wGLETKBW3PvgPWqT", out string normSp) && normSp == "spotify:track:4cOdK2wGLETKBW3PvgPWqT", "Allow canonical spotify:track URI");
            Assert(CPHInline.TryNormalizeSafePlaybackDeepLink("tidal://track/123456789", out string normTi) && normTi == "tidal://track/123456789", "Allow canonical tidal://track URI");
            Assert(CPHInline.TryNormalizeSafePlaybackDeepLink("https://music.amazon.de/albums/B08XYZ123?trackAsin=B08TRK999", out string normAm) && normAm == "https://music.amazon.de/tracks/B08TRK999", "Normalize safe Amazon Music deep-link");
            Assert(!CPHInline.TryNormalizeSafePlaybackDeepLink("https://evil.com/phishing", out _), "Block arbitrary https:// deep-link");
            Assert(!CPHInline.TryNormalizeSafePlaybackDeepLink("spotify:track:4cOdK2wGLETKBW3PvgPWqT\" --flag", out _), "Block quote/argument injection in spotify: deep-link");
            Assert(!CPHInline.TryNormalizeSafePlaybackDeepLink("tidal://track/12345;calc.exe", out _), "Block trailing payload in tidal:// deep-link");

            Assert(CPHInline.TryParseOAuthCallbackUrl("http://127.0.0.1:27182/callback?code=abc123&state=xyz789", out string cbCode, out string cbState, out string cbErr) && cbCode == "abc123" && cbState == "xyz789" && string.IsNullOrEmpty(cbErr), "Parse full OAuth manual callback URL");
            Assert(CPHInline.TryParseOAuthCallbackUrl("?code=tid_99&state=st_42#frag", out string cbCode2, out string cbState2, out _) && cbCode2 == "tid_99" && cbState2 == "st_42", "Parse query-only OAuth manual callback");
            Assert(!CPHInline.TryParseOAuthCallbackUrl("http://127.0.0.1:27182/callback", out _, out _, out _), "Reject OAuth callback without code or error");

            // 2. ISO-8601 Duration Parser
            Assert(CPHInline.ParseIso8601DurationMs("PT3M45S") == 225000, "ISO-8601 Duration PT3M45S == 225000ms");
            Assert(CPHInline.FormatDurationMs(225000) == "3:45", "FormatDurationMs 225000 == 3:45");

            // 3. Queue Rules (Limits, Duplicates, Blacklist, Explicit, Wrongsong, Vote-Skip)
            var bot = new TestableMusicBot(tempDir);
            bot.Execute();
            var cfg = new CPHInline.PluginSettings
            {
                MaxQueueSize = 2,
                MaxRequestsPerUser = 1,
                MaxTrackDurationSec = 300,
                PreventDuplicates = true,
                BlockExplicitTracks = true,
                BlacklistWordsCsv = "rickroll",
                UserCooldownSec = 0,
                GlobalCooldownSec = 0
            };

            var t1 = new CPHInline.MusicTrack { TrackId = "t1", Provider = "spotify", Title = "Hyrule Field", Artist = "Koji Kondo", DurationMs = 180000 };
            Assert(bot.TryEnqueueTrack(t1, "Link", "u1", cfg, out var e1, out int pos1, out string err1) && pos1 == 1, "Enqueue valid track #1");

            // Duplicate check
            Assert(!bot.TryEnqueueTrack(t1, "Zelda", "u2", cfg, out _, out _, out string errDup) && errDup == "MsgTrackDuplicate", "Reject duplicate track");

            // User limit check
            var t2 = new CPHInline.MusicTrack { TrackId = "t2", Provider = "spotify", Title = "Lost Woods", Artist = "Koji Kondo", DurationMs = 150000 };
            Assert(!bot.TryEnqueueTrack(t2, "Link", "u1", cfg, out _, out _, out string errLim) && errLim == "MsgUserLimitReached", "Reject exceeding per-user limit");

            // Explicit & Blacklist & TooLong checks
            var tExp = new CPHInline.MusicTrack { TrackId = "t3", Provider = "spotify", Title = "Explicit Song", Artist = "Band", DurationMs = 120000, IsExplicit = true };
            Assert(!bot.TryEnqueueTrack(tExp, "Zelda", "u2", cfg, out _, out _, out string errExp) && errExp == "MsgTrackExplicitBlocked", "Reject explicit track");

            var tBl = new CPHInline.MusicTrack { TrackId = "t4", Provider = "youtube", Title = "Ultimate Rickroll", Artist = "Rick", DurationMs = 120000 };
            Assert(!bot.TryEnqueueTrack(tBl, "Zelda", "u2", cfg, out _, out _, out string errBl) && errBl == "MsgTrackBlacklisted", "Reject blacklisted track");

            var tLong = new CPHInline.MusicTrack { TrackId = "t5", Provider = "youtube", Title = "10 Hour Loop", Artist = "Loop", DurationMs = 400000 };
            Assert(!bot.TryEnqueueTrack(tLong, "Zelda", "u2", cfg, out _, out _, out string errLong) && errLong == "MsgTrackTooLong", "Reject too-long track");

            // Enqueue #2 & check queue full
            Assert(bot.TryEnqueueTrack(t2, "Zelda", "u2", cfg, out _, out int pos2, out _) && pos2 == 2, "Enqueue valid track #2");
            var t3 = new CPHInline.MusicTrack { TrackId = "t6", Provider = "tidal", Title = "Gerudo Valley", Artist = "Koji Kondo", DurationMs = 160000 };
            Assert(!bot.TryEnqueueTrack(t3, "Ganondorf", "u3", cfg, out _, out _, out string errFull) && errFull == "MsgQueueFull", "Reject when queue full");

            // Wrongsong
            Assert(bot.RemoveUserLastRequest("Zelda", "u2", out var removed) && removed.Track.TrackId == "t2", "RemoveUserLastRequest (!wrongsong)");

            // Vote-Skip
            int v1 = bot.RegisterVoteSkip("u1", "fp1", 2, out bool alr1, out bool reach1);
            Assert(v1 == 1 && !alr1 && !reach1, "Vote-Skip 1/2");
            int v1dup = bot.RegisterVoteSkip("u1", "fp1", 2, out bool alr2, out bool reach2);
            Assert(v1dup == 1 && alr2 && !reach2, "Vote-Skip prevents double vote");
            int v2 = bot.RegisterVoteSkip("u2", "fp1", 2, out bool alr3, out bool reach3);
            Assert(v2 == 2 && !alr3 && reach3, "Vote-Skip 2/2 reaches threshold");

            // 4. RBAC Permission Matrix
            bot.CPH.Args["commandSource"] = "twitch";
            bot.CPH.Args["userId"] = "100";
            bot.CPH.Args["user"] = "Viewer";
            bot.CPH.Args["isSubscribed"] = "true";
            Assert(bot.HasRequiredPermission("subscriber", out _, out _, out _), "RBAC Subscriber allowed for subscriber");
            Assert(!bot.HasRequiredPermission("moderator", out _, out _, out _), "RBAC Subscriber denied for moderator");
            bot.CPH.Args["isModerator"] = "true";
            Assert(bot.HasRequiredPermission("moderator", out _, out _, out _), "RBAC Moderator allowed for moderator");
            Assert(!bot.HasRequiredPermission("broadcaster", out _, out _, out _), "RBAC Moderator denied for broadcaster");

            // 5. Reward Auto-Refund when Queue Disabled
            bot.ClearQueueInternal();
            bot.CPH.Args["rewardId"] = "rew-1";
            bot.CPH.Args["redemptionId"] = "red-1";
            bot.CPH.Args["rawInput"] = "";
            bot.HandleSongRequest();
            Assert(bot.CPH.RefundedRedemptions.Contains("rew-1:red-1"), "Reward auto-refunded on empty input");

            // 6. Cross-Provider Normalization, Odesli Parsing, Verified Spotify Scoring & Provider Tags
            CPHInline.NormalizeTrackForSearch("STMPD RCRDS", "Martin Garrix - Animals (Official Video)", out string normArtist1, out string normTitle1);
            Assert(normArtist1 == "Martin Garrix" && normTitle1 == "Animals", "Normalize YouTube label channel + Artist - Title (Official Video)");

            CPHInline.NormalizeTrackForSearch("Daft Punk - Topic", "Get Lucky (Official Audio) [4K]", out string normArtist2, out string normTitle2);
            Assert(normArtist2 == "Daft Punk" && normTitle2 == "Get Lucky", "Normalize YouTube Topic channel + noise tags");

            var goodCand = new CPHInline.MusicTrack { Provider = "spotify", Title = "Animals", Artist = "Martin Garrix", DurationMs = 304000 };
            var badCand = new CPHInline.MusicTrack { Provider = "spotify", Title = "B.Rex Bestie - prod. by Sick Luke (feat. Lazza)", Artist = "Emis Killa, Lazza, Sick Luke", DurationMs = 210000 };
            double goodScore = CPHInline.ScoreSpotifyCandidate(normArtist1, normTitle1, "STMPD RCRDS", 304000, goodCand);
            double badScore = CPHInline.ScoreSpotifyCandidate(normArtist1, normTitle1, "STMPD RCRDS", 304000, badCand);
            Assert(goodScore >= 0.85, "ScoreSpotifyCandidate accepts exact Martin Garrix - Animals match (score=" + goodScore.ToString("0.00") + ")");
            Assert(badScore < 0.20, "ScoreSpotifyCandidate rejects unrelated Emis Killa mismatch (score=" + badScore.ToString("0.00") + ")");

            string sampleOdesli = "{\"entityUniqueId\":\"AMAZON_SONG::B001234567\",\"linksByPlatform\":{\"spotify\":{\"entityUniqueId\":\"SPOTIFY_SONG::4A8cWgvIHTe3u3MukG7C6v\",\"url\":\"https://open.spotify.com/track/4A8cWgvIHTe3u3MukG7C6v\"}},\"entitiesByUniqueId\":{\"AMAZON_SONG::B001234567\":{\"title\":\"Animals\",\"artistName\":\"Martin Garrix\",\"thumbnailUrl\":\"https://example.com/art.jpg\"}}}";
            var odesliParsed = CPHInline.ParseOdesliResponse(sampleOdesli);
            Assert(odesliParsed != null && odesliParsed.SpotifyTrackId == "4A8cWgvIHTe3u3MukG7C6v" && odesliParsed.Title == "Animals" && odesliParsed.Artist == "Martin Garrix", "ParseOdesliResponse extracts Spotify ID and Amazon metadata");

            var taggedTrack = new CPHInline.MusicTrack { Provider = "spotify", SourceProvider = "youtube" };
            Assert(taggedTrack.GetProviderTag() == "SPOTIFY \u2190 YOUTUBE", "GetProviderTag shows cross-resolve origin [SPOTIFY <- YOUTUBE]");
            var directTrack = new CPHInline.MusicTrack { Provider = "spotify" };
            Assert(directTrack.GetProviderTag() == "SPOTIFY", "GetProviderTag shows plain [SPOTIFY] for direct links");

            // 7. Multi-Target Player (Tidal, Apple Music, Amazon Music, YouTube Music) & Deep-Link Launch Modes
            string multiOdesli = "{\"entityUniqueId\":\"YOUTUBE_VIDEO::gCYcHz2k5x0\",\"linksByPlatform\":{\"tidal\":{\"url\":\"https://listen.tidal.com/track/251380837\"},\"appleMusic\":{\"url\":\"https://music.apple.com/de/album/animals/1440857781?i=1440857786\"},\"amazonMusic\":{\"url\":\"https://music.amazon.com/albums/B00F0V0X1Y\"},\"youtubeMusic\":{\"url\":\"https://music.youtube.com/watch?v=gCYcHz2k5x0\"}},\"entitiesByUniqueId\":{\"YOUTUBE_VIDEO::gCYcHz2k5x0\":{\"title\":\"Animals\",\"artistName\":\"Martin Garrix\"}}}";
            var multiParsed = CPHInline.ParseOdesliResponse(multiOdesli);
            Assert(multiParsed != null && multiParsed.GetUrlForProvider("tidal") == "https://listen.tidal.com/track/251380837", "Odesli extracts Tidal URL");
            Assert(multiParsed != null && multiParsed.GetUrlForProvider("apple") == "https://music.apple.com/de/album/animals/1440857781?i=1440857786", "Odesli extracts Apple Music URL");
            Assert(multiParsed != null && multiParsed.GetUrlForProvider("amazon") == "https://music.amazon.com/albums/B00F0V0X1Y", "Odesli extracts Amazon Music URL");
            Assert(multiParsed != null && multiParsed.GetUrlForProvider("youtube") == "https://music.youtube.com/watch?v=gCYcHz2k5x0", "Odesli extracts YouTube Music URL");

            var tidalSettings = new CPHInline.PluginSettings { TargetPlayerMode = "tidal" };
            Assert(CPHInline.GetEffectiveTargetProvider(tidalSettings) == "tidal", "TargetPlayerMode=tidal resolves to tidal");
            var appleSettings = new CPHInline.PluginSettings { TargetPlayerMode = "apple_music" };
            Assert(CPHInline.GetEffectiveTargetProvider(appleSettings) == "apple", "TargetPlayerMode=apple_music resolves to apple");

            var tidalTrack = new CPHInline.MusicTrack { Provider = "tidal", TrackId = "251380837", ExternalUrl = "https://listen.tidal.com/track/251380837" };
            Assert(CPHInline.BuildTrackLaunchUri(tidalTrack, "app") == "tidal://track/251380837", "BuildTrackLaunchUri app mode uses tidal://");
            Assert(CPHInline.BuildTrackLaunchUri(tidalTrack, "web") == "https://listen.tidal.com/track/251380837", "BuildTrackLaunchUri web mode uses https://listen.tidal.com");

            var appleTrack = new CPHInline.MusicTrack { Provider = "apple", TrackId = "1440857786", ExternalUrl = "https://music.apple.com/de/album/animals/1440857781?i=1440857786" };
            string appleAppUri = CPHInline.BuildTrackLaunchUri(appleTrack, "app");
            Assert(appleAppUri == "music://music.apple.com/de/album/animals/1440857781?i=1440857786", "BuildTrackLaunchUri app mode uses music:// for Apple Music");
            Assert(CPHInline.TryNormalizeSafePlaybackDeepLink(appleAppUri, out _), "TryNormalizeSafePlaybackDeepLink allows music://music.apple.com/");
            Assert(!CPHInline.TryNormalizeSafePlaybackDeepLink("music://evil.example.com/payload", out _), "TryNormalizeSafePlaybackDeepLink blocks untrusted music:// host");

            // 8. Security Hardening: Cover URL & Cover Data-URI Sanitization
            Assert(CPHInline.SanitizeSafeHttpsUrl("https://cdn.example.com/art.jpg") == "https://cdn.example.com/art.jpg", "SanitizeSafeHttpsUrl allows https://");
            Assert(CPHInline.SanitizeSafeHttpsUrl("javascript:alert(1)") == "", "SanitizeSafeHttpsUrl blocks javascript:");
            Assert(CPHInline.SanitizeSafeHttpsUrl("http://insecure.example.com/art.jpg") == "", "SanitizeSafeHttpsUrl blocks http://");
            Assert(CPHInline.SanitizeSafeCoverDataUri("data:image/jpeg;base64,AAECAw==") == "data:image/jpeg;base64,AAECAw==", "SanitizeSafeCoverDataUri allows image/jpeg base64");
            Assert(CPHInline.SanitizeSafeCoverDataUri("data:image/svg+xml;base64,PHN2Zz4=") == "", "SanitizeSafeCoverDataUri blocks image/svg+xml");
            Assert(CPHInline.SanitizeSafeCoverDataUri("data:text/html;base64,PHNjcmlwdD4=") == "", "SanitizeSafeCoverDataUri blocks text/html");

            // 9. Multilingual GUI & OS Auto-Detection
            var langCases = new[]
            {
                new[] { "de-DE", "de" }, new[] { "en-US", "en" }, new[] { "es-ES", "es" },
                new[] { "fr-FR", "fr" }, new[] { "pt-BR", "pt-br" }, new[] { "tr-TR", "tr" },
                new[] { "nl-NL", "nl" }, new[] { "pl-PL", "pl" }, new[] { "ja-JP", "en" }, new[] { "", "en" }
            };
            foreach (var lc in langCases)
            {
                bot.MockOsCulture = lc[0];
                Assert(bot.CallDetectSystemLanguage() == lc[1], $"OS culture '{lc[0]}' -> '{lc[1]}'");
            }
            Assert(bot.CallResolveGuiLanguage("custom") == "en", "ResolveGuiLanguage('custom') == 'en'");
            Assert(bot.CallResolveGuiLanguage("unknown_xyz") == "en", "ResolveGuiLanguage(unknown) == 'en'");
            Assert(bot.CallUiText("btn_save", "en") == "💾 Save", "UiText('btn_save', 'en')");
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }

        Console.WriteLine("Summary: " + _passed + " passed, " + _failed + " failed.");
        return _failed == 0 ? 0 : 1;
    }
}
