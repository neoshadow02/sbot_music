# =============================================================================
# sbot_music Dual-Package Exporter (import.sb + update.sb + SHA256SUMS + README)
# Streamer.bot v1.0.7+ Schema (version: 24, mtime=0 -> U0JBRR+LCAAAAAAA)
# =============================================================================
$ErrorActionPreference = "Stop"

$RepoDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$MainCsPath = Join-Path $RepoDir "main.cs"
$ImportSbPath = Join-Path $RepoDir "import.sb"
$UpdateSbPath = Join-Path $RepoDir "update.sb"
$ShaSumsPath = Join-Path $RepoDir "SHA256SUMS"
$ReadmePath = Join-Path $RepoDir "README.md"

$MainBytes = [System.IO.File]::ReadAllBytes($MainCsPath)
$MainText = [System.Text.Encoding]::UTF8.GetString($MainBytes)
if ($MainText -match 'private\s+const\s+string\s+ScriptVersion\s*=\s*"([^"]+)"\s*;') {
    $Version = $Matches[1]
} else {
    throw "ScriptVersion not found in main.cs"
}
$ByteCodeB64 = [Convert]::ToBase64String($MainBytes)

$PortableRefs = @(
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll",
    ".\Newtonsoft.Json.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Xaml.dll"
)

# Fixed stable GUIDs
$CoreActionId    = "a1000001-5b07-4d00-9001-000000000001"
$CoreCodeSubId   = "a1000001-5b07-4d00-9002-000000000001"
$TimerSyncId     = "a1000001-5b07-4d00-9003-000000000001"

function New-CommentSubAction([string]$id, [string]$text, [string]$color, [int]$idx) {
    return [ordered]@{
        value    = $text
        color    = $color
        id       = $id
        weight   = 0.0
        type     = 1009
        parentId = $null
        enabled  = $true
        index    = $idx
    }
}

function New-ExecMethodSubAction([string]$id, [string]$method, [int]$idx) {
    return [ordered]@{
        executeCodeId        = $CoreCodeSubId
        method               = $method
        runOnUiThread        = $false
        saveResultToVariable = $false
        saveToVariable       = $null
        id                   = $id
        weight               = 0.0
        type                 = 99998
        parentId             = $null
        enabled              = $true
        index                = $idx
    }
}

function New-CommandObj([string]$id, [string]$cmd, [int]$mode, [string]$group) {
    return [ordered]@{
        id                           = $id
        name                         = $cmd
        enabled                      = $true
        include                      = $false
        mode                         = $mode
        command                      = $cmd
        regexExplicitCapture         = $false
        location                     = 0
        ignoreBotAccount             = $true
        ignoreInternal               = $true
        sources                      = 3
        persistCounter               = $false
        persistUserCounter           = $false
        caseSensitive                = $false
        globalCooldown               = 0
        userCooldown                 = 0
        group                        = $group
        grantType                    = 0
        permittedUsers               = @()
        permittedGroups              = @()
        _uiIwwMNAAL8h4D3YWTFGiJcGDYdb = $cmd
    }
}

function New-ActionObj([string]$id, [string]$name, [string]$group, $triggers, $subActions) {
    return [ordered]@{
        id                 = $id
        queue              = "00000000-0000-0000-0000-000000000000"
        enabled            = $true
        excludeFromHistory = $false
        excludeFromPending = $false
        name               = $name
        group              = $group
        alwaysRun          = $false
        randomAction       = $false
        concurrent         = $false
        triggers           = @($triggers)
        subActions         = @($subActions)
        collapsedGroups    = @()
    }
}

# Core Action
$CoreAction = New-ActionObj $CoreActionId "[Music Controller] - Core - Main Engine" "[sbot_music] Music Controller - Core" @() @(
    [ordered]@{
        name                 = "sbot_music Core Engine"
        description          = $null
        byteCode             = $ByteCodeB64
        precompile           = $true
        delayStart           = $false
        saveResultToVariable = $false
        saveToVariable       = $null
        references           = $PortableRefs
        id                   = $CoreCodeSubId
        weight               = 0.0
        type                 = 99999
        parentId             = $null
        enabled              = $true
        index                = 0
    }
)

# Commands
$CmdSr         = New-CommandObj "b1000001-5b07-4d00-9100-000000000001" "!sr" 1 "[sbot_music] Music Controller"
$CmdSkip       = New-CommandObj "b1000001-5b07-4d00-9100-000000000002" "!skip" 0 "[sbot_music] Music Controller"
$CmdVoteSkip   = New-CommandObj "b1000001-5b07-4d00-9100-000000000003" "!voteskip" 0 "[sbot_music] Music Controller"
$CmdSong       = New-CommandObj "b1000001-5b07-4d00-9100-000000000004" "!song" 0 "[sbot_music] Music Controller"
$CmdNp         = New-CommandObj "b1000001-5b07-4d00-9100-000000000005" "!np" 0 "[sbot_music] Music Controller"
$CmdQueue      = New-CommandObj "b1000001-5b07-4d00-9100-000000000006" "!queue" 0 "[sbot_music] Music Controller"
$CmdWrongSong  = New-CommandObj "b1000001-5b07-4d00-9100-000000000007" "!wrongsong" 0 "[sbot_music] Music Controller"
$CmdClearQueue = New-CommandObj "b1000001-5b07-4d00-9100-000000000008" "!clearqueue" 0 "[sbot_music] Music Controller"
$CmdPlay       = New-CommandObj "b1000001-5b07-4d00-9100-000000000009" "!play" 0 "[sbot_music] Music Controller"
$CmdPause      = New-CommandObj "b1000001-5b07-4d00-9100-000000000010" "!pause" 0 "[sbot_music] Music Controller"
$CmdUpdate     = New-CommandObj "b1000001-5b07-4d00-9100-000000000011" "!musicUpdate" 1 "[sbot_music] Music Controller - Core"
$CmdGetUpdate  = New-CommandObj "b1000001-5b07-4d00-9100-000000000012" "!musicGetUpdate" 1 "[sbot_music] Music Controller - Core"

$AllCommands = @($CmdSr, $CmdSkip, $CmdVoteSkip, $CmdSong, $CmdNp, $CmdQueue, $CmdWrongSong, $CmdClearQueue, $CmdPlay, $CmdPause, $CmdUpdate, $CmdGetUpdate)

$TimerSync = [ordered]@{
    id             = $TimerSyncId
    name           = "[Music Controller] - Timer - NowPlaying Sync"
    enabled        = $true
    repeat         = $true
    interval       = 2
    randomInterval = $false
    upperInterval  = 0
    lines          = 0
    counter        = 0
}

function New-CmdTrig([string]$trigId, [string]$cmdId) {
    return [ordered]@{ commandId = $cmdId; id = $trigId; type = 401; enabled = $true; exclusions = @() }
}

$AllActions = @(
    $CoreAction,
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000001" "[Music Controller] - Settings GUI - Open GUI" "[sbot_music] Music Controller - Settings GUI" @(
        [ordered]@{ variables = [ordered]@{}; id = "c1000001-5b07-4d00-9200-000000000001"; type = 702; enabled = $true; exclusions = @() }
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000001" "OpenSettingsGui" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000002" "[Music Controller] - Core - NowPlaying Sync" "[sbot_music] Music Controller - Core" @(
        [ordered]@{ timerId = $TimerSyncId; id = "c1000001-5b07-4d00-9200-000000000002"; type = 701; enabled = $true; exclusions = @() }
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000002" "SyncNowPlayingTick" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000003" "[Music Controller] - Core - Update Check (!musicUpdate)" "[sbot_music] Music Controller - Core" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000003" $CmdUpdate.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000003" "CheckUpdateManual" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000004" "[Music Controller] - Core - Update Download (!musicGetUpdate)" "[sbot_music] Music Controller - Core" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000004" $CmdGetUpdate.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000004" "DownloadUpdate" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000005" "[Music Controller] - Core - Startup Update Check" "[sbot_music] Music Controller - Core" @() @(
        (New-CommentSubAction "d1000001-5b07-4d00-9301-000000000005" "TRIGGER OPTIONAL: Core -> Startup (automatischer Update-Check beim Start)" "#38BDF8" 0),
        (New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000005" "CheckForUpdate" 1)
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000010" "[Music Controller] - Song Request (!sr)" "[sbot_music] Music Controller - Viewer Commands" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000010" $CmdSr.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000010" "HandleSongRequest" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000011" "[Music Controller] - Now Playing (!song / !np)" "[sbot_music] Music Controller - Viewer Commands" @(
        (New-CmdTrig "c1000001-5b07-4d00-9200-000000000011" $CmdSong.id),
        (New-CmdTrig "c1000001-5b07-4d00-9200-000000000012" $CmdNp.id)
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000011" "HandleNowPlaying" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000012" "[Music Controller] - Show Queue (!queue)" "[sbot_music] Music Controller - Viewer Commands" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000013" $CmdQueue.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000012" "HandleShowQueue" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000013" "[Music Controller] - Wrong Song (!wrongsong)" "[sbot_music] Music Controller - Viewer Commands" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000014" $CmdWrongSong.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000013" "HandleWrongSong" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000014" "[Music Controller] - Vote Skip (!voteskip)" "[sbot_music] Music Controller - Viewer Commands" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000015" $CmdVoteSkip.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000014" "HandleVoteSkip" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000020" "[Music Controller] - Skip Track (!skip)" "[sbot_music] Music Controller - Mod Commands" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000020" $CmdSkip.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000020" "HandleSkip" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000021" "[Music Controller] - Play / Pause (!play / !pause)" "[sbot_music] Music Controller - Mod Commands" @(
        (New-CmdTrig "c1000001-5b07-4d00-9200-000000000021" $CmdPlay.id),
        (New-CmdTrig "c1000001-5b07-4d00-9200-000000000022" $CmdPause.id)
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000021" "HandlePlayPause" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000022" "[Music Controller] - Clear Queue (!clearqueue)" "[sbot_music] Music Controller - Mod Commands" @(
        New-CmdTrig "c1000001-5b07-4d00-9200-000000000023" $CmdClearQueue.id
    ) @(
        New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000022" "HandleClearQueue" 0
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000030" "[Music Controller] - Reward - Song Request" "[sbot_music] Music Controller - Twitch Rewards" @() @(
        (New-CommentSubAction "d1000001-5b07-4d00-9301-000000000030" "TRIGGER ERFORDERLICH: Twitch -> Channel Reward -> Reward Redemption (Reward mit User-Texteingabe zuweisen!)" "#F59E0B" 0),
        (New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000030" "HandleSongRequest" 1)
    )),
    (New-ActionObj "a1000001-5b07-4d00-9010-000000000031" "[Music Controller] - Reward - Skip Song" "[sbot_music] Music Controller - Twitch Rewards" @() @(
        (New-CommentSubAction "d1000001-5b07-4d00-9301-000000000031" "TRIGGER ERFORDERLICH: Twitch -> Channel Reward -> Reward Redemption (Skip-Reward zuweisen!)" "#F59E0B" 0),
        (New-ExecMethodSubAction "d1000001-5b07-4d00-9300-000000000031" "HandleSkip" 1)
    ))
)

function Encode-Sb($obj) {
    $json = $obj | ConvertTo-Json -Depth 20 -Compress
    $jsonBytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    $ms = New-Object System.IO.MemoryStream
    $gz = New-Object System.IO.Compression.GZipStream($ms, [System.IO.Compression.CompressionLevel]::Optimal, $true)
    $gz.Write($jsonBytes, 0, $jsonBytes.Length)
    $gz.Dispose()
    $gzBytes = $ms.ToArray()
    $ms.Dispose()
    # Zero out GZip MTIME (bytes 4..7) & OS byte (9) for deterministic U0JBRR+LCAAAAAAA header
    $gzBytes[4] = 0; $gzBytes[5] = 0; $gzBytes[6] = 0; $gzBytes[7] = 0
    $prefix = [System.Text.Encoding]::ASCII.GetBytes("SBAE")
    $combined = New-Object byte[] ($prefix.Length + $gzBytes.Length)
    [Buffer]::BlockCopy($prefix, 0, $combined, 0, $prefix.Length)
    [Buffer]::BlockCopy($gzBytes, 0, $combined, $prefix.Length, $gzBytes.Length)
    $b64 = [Convert]::ToBase64String($combined)
    if (-not $b64.StartsWith("U0JBRR+LCAAAAAAA")) {
        throw "Unexpected SBAE header: $($b64.Substring(0, 20))"
    }
    return $b64
}

$ImportObj = [ordered]@{
    meta = [ordered]@{
        name           = "Music Controller (sbot_music)"
        author         = "NEoShadow02"
        version        = $Version
        description    = "Multi-Provider Music Controller, Queue & Now-Playing (Spotify, Tidal, YouTube Music, Amazon Music, Windows SMTC)"
        autoRunAction  = $null
        minimumVersion = $null
    }
    data = [ordered]@{
        actions          = $AllActions
        queues           = @()
        commands         = $AllCommands
        websocketServers = @()
        websocketClients = @()
        timers           = @($TimerSync)
    }
    version        = 24
    exportedFrom   = "1.0.7"
    minimumVersion = "1.0.0-alpha.1"
}

$UpdateObj = [ordered]@{
    meta = [ordered]@{
        name           = "Music Controller (sbot_music) - Update"
        author         = "NEoShadow02"
        version        = $Version
        description    = "Core Engine Update for sbot_music"
        autoRunAction  = $null
        minimumVersion = $null
    }
    data = [ordered]@{
        actions          = @($CoreAction)
        queues           = @()
        commands         = @()
        websocketServers = @()
        websocketClients = @()
        timers           = @()
    }
    version        = 24
    exportedFrom   = "1.0.7"
    minimumVersion = "1.0.0-alpha.1"
}

$ImportSb = Encode-Sb $ImportObj
$UpdateSb = Encode-Sb $UpdateObj

$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($ImportSbPath, $ImportSb, $Utf8NoBom)
[System.IO.File]::WriteAllText($UpdateSbPath, $UpdateSb, $Utf8NoBom)

$HashImport = (Get-FileHash -Path $ImportSbPath -Algorithm SHA256).Hash.ToLowerInvariant()
$HashUpdate = (Get-FileHash -Path $UpdateSbPath -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText($ShaSumsPath, "$HashImport  import.sb`n$HashUpdate  update.sb`n", $Utf8NoBom)

# Sync README.md IMPORT_SB block
if (Test-Path $ReadmePath) {
    $readme = [System.IO.File]::ReadAllText($ReadmePath, [System.Text.Encoding]::UTF8)
    $fence = '```text'
    $fenceEnd = '```'
    $updatedReadme = [regex]::Replace($readme, '(?s)(<!-- IMPORT_SB_START -->).*?(<!-- IMPORT_SB_END -->)', "`$1`n$fence`n$ImportSb`n$fenceEnd`n`$2")
    [System.IO.File]::WriteAllText($ReadmePath, $updatedReadme, $Utf8NoBom)
}

Write-Host "[OK] Built import.sb ($($ImportSb.Length) chars), update.sb ($($UpdateSb.Length) chars), SHA256SUMS, and synced README.md (v$Version)."
