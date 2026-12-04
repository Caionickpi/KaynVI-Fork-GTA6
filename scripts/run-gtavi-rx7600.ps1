param(
    [string]$Exe = 'C:\GTA6-SSD-Hot\game_scarlett_master.exe',
    [string]$SsdOverlay = 'C:\GTA6-SSD-Hot',
    [string]$ColdBase = 'F:\GTA VI\Build\GTA6.Xbox.v1.0.2.1-CYBERLEEK',
    [ValidateSet('series-s', 'series-x')][string]$Console = 'series-s',
    [ValidateSet('performance', 'balanced', 'quality')][string]$Preset = 'performance',
    [ValidateSet('', '1280x720', '1664x936', '1920x1080')][string]$Output = '',
    [ValidateSet('diag', 'release')][string]$Build = 'release',
    [switch]$Cap30,
    [switch]$SkipWarm,
    [switch]$Safe
)

$repo = 'c:\Users\Admin\Downloads\GTA VI\VIctory-Belobug-AMD'
$victory = Join-Path $repo "target\$Build\victory.exe"
$staged  = Join-Path $repo "target\$Build\victory.next.exe"
if (Test-Path $staged) {
    Move-Item -Force $staged $victory
}
if (-not (Test-Path $victory)) { Write-Error "Binario nao encontrado: $victory"; exit 1 }
if (-not (Test-Path $Exe)) { Write-Error "Executavel do jogo nao encontrado: $Exe"; exit 1 }

# Selecao automatica de resolucao de saida pelo Preset (com Upscaler 6 nativo da RAGE = 2/3 interno):
# - performance (padrao): 1280x720 saida (854x480 interno + sharpen) -> maximo FPS
# - balanced:             1664x936 saida (1109x624 interno) -> equilibrio nitidez/FPS
# - quality:              1920x1080 saida (1280x720 interno) -> maior nitidez
if (-not $Output) {
    $Output = switch ($Preset) {
        'performance' { '1280x720' }
        'balanced'    { '1664x936' }
        'quality'     { '1920x1080' }
    }
}
$parts = $Output -split 'x'
$outW = $parts[0]
$outH = $parts[1]

# Reaplica otimizacoes no settings.xml antes de abrir
$settingsXml = 'C:\Users\Admin\AppData\Local\victory\data\7952987A\storage\settings\settings.xml'
if (Test-Path $settingsXml) {
    Set-ItemProperty -Path $settingsXml -Name IsReadOnly -Value $false -ErrorAction SilentlyContinue
    [xml]$xml = Get-Content -LiteralPath $settingsXml -Raw
    $adv = $xml.rage__fwSystemSettingsCollection.advancedGraphics
    if ($adv) {
        $adv.rtDynamicShadows.value        = 'false'
        $adv.rtLODLightShadows.value       = 'false'
        $adv.motionBlur.value              = 'false'
        $adv.motionBlurLimit.value         = '0.000000'
        $adv.motionBlurScale.value         = '0.000000'
        $adv.shadowParticleShadows.value   = 'false'
        $adv.shadowLongShadows.value       = 'false'
        $adv.shadowAlphaTintedShadows.value= 'false'
        $adv.ssroSampleCount.value         = '1'
        $adv.waterReflectionResX.value     = '256'
        $adv.waterReflectionResY.value     = '128'
        $adv.waterReflectionSSR.value      = 'false'
        $adv.grassLod.value                = if ($Preset -eq 'performance') { '0.250000' } else { '0.400000' }
        $adv.lodScale.value                = if ($Preset -eq 'performance') { '0.750000' } else { '0.850000' }
        $adv.smallCullThreshold.value      = '1.000000'
        $adv.decorationResolutionShift.value = '1'
        $adv.lensFlaresScreenResDivExponent.value = '3'
        $adv.maxTexUpgradesPerFrame.value  = '16'
        $adv.fsrSharpen.value              = if ($Preset -eq 'performance') { '0.450000' } else { '0.250000' }
        $adv.sharpenEnabled.value          = 'true'
        $adv.sharpenIntensity.value        = '1.000000'
        $adv.manualMipBias.value           = '0.000000'
    }
    $vid = $xml.rage__fwSystemSettingsCollection.video
    if ($vid) {
        $vid.uiResolution.width.value         = '1920'
        $vid.uiResolution.height.value        = '1080'
        $vid.resolutionFullscreen.width.value = $outW
        $vid.resolutionFullscreen.height.value= $outH
        $vid.tripleBuffered.value             = 'true'
        $vid.vSync.value                      = '0'
        $vid.frameRateLimit.value             = if ($Cap30) { '30' } else { '60' }
    }
    $audio = $xml.rage__fwSystemSettingsCollection.audio
    if ($audio -and $audio.lowFrequencySoundUpdate) {
        $audio.lowFrequencySoundUpdate.value  = 'true'
    }
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($settingsXml, $xml.OuterXml, $utf8NoBom)
}

$targetsRoomMb = switch ($Output) {
    '1280x720'  { '1200' }
    '1664x936'  { '1360' }
    '1920x1080' { '1536' }
}

$settings = @{
    # Base Belobug — ATENCAO: VICTORY_TITLE_PRIORITIES='1' (NUNCA '0' em 6 nucleos, senao o streaming pager fica em IDLE e trava 1-4.8s!)
    VICTORY_TEXTURE_NO_WAIT          = '1'
    VICTORY_RELAY                    = '2'
    VICTORY_WIDE_BACK                = '1'
    VICTORY_CARD_REHASH_RUNS         = '1'
    VICTORY_JOIN_COPIES              = '1'
    VICTORY_INDIRECT_WINDOW          = '1'
    VICTORY_RELAY_COPY               = '1'
    VICTORY_CARD_STEPS               = '2'
    VICTORY_INDIRECT_BATCH           = '2'
    VICTORY_MAP_THREADS              = '1'
    VICTORY_TITLE_PRIORITIES         = '1'
    VICTORY_CARD_AWAKE               = '1'
    VICTORY_SHOW_AFTER               = '1'

    # Pass 6 Anti-Crash + GDDR6 Small Buffers + Streaming (RX 7600 8 GB):
    # - VICTORY_BURY_LAG=128 (~3 frames completos de 43 submissoes): corrige o crash 0x887A0001 (INVALID_CALL) ao impedir reset/drop precoce!
    # - VICTORY_CARD_BUFFERS_MIN_KB=64 (era 512): move os 346 buffers quentes de 64-405 KB da RAGE da RAM DDR4 p/ a VRAM GDDR6!
    # - VICTORY_JOIN_BARRIERS=1 + VICTORY_SYNC_FINE=1: funde ~2500 barreiras D3D12/frame e paraleliza sync do descriptor heap em blocos finos!
    VICTORY_OUTPUT                   = $Output
    VICTORY_UPSCALER                 = '6'
    VICTORY_LEVELS_ON_DEMAND         = '0'
    VICTORY_BURY_LAG                 = '128'
    VICTORY_JOIN_BARRIERS            = '1'
    VICTORY_SYNC_FINE                = '1'
    VICTORY_TEXTURE_ROOM_PERCENT     = '92'
    VICTORY_TEXTURE_LOOK_MS          = '750'
    VICTORY_TEXTURE_STAGE_MB         = '256'
    VICTORY_CARD_ROOM_FOR_TARGETS_MB = $targetsRoomMb
    VICTORY_CARD_BUFFERS_MIN_KB      = '64'
    VICTORY_CARD_BUFFERS_MB          = '832'
    VICTORY_WINDOWS_BAR_MB           = '0'
    VICTORY_KEEP_FREED               = '0'
    VICTORY_RESIDENCY                = '1'
    VICTORY_RESIDENCY_LIMITED        = '1'
    VICTORY_D3D12_BACKGROUND         = '0'

    # Pass 6 Anti-Stutter RAM (24 GB DDR4): desliga WINDOW_TAILS sobrepostos (economiza 2.1 GB de janelas duplicadas)
    VICTORY_WINDOW_KB                = '4096'
    VICTORY_WINDOW_TAILS             = '0'
    VICTORY_WINDOW_BUDGET_MB         = '1024'
    VICTORY_SNAPSHOT_POOL            = '32'
    VICTORY_LATE_WAIT_LISTS          = '128'

    # Pass 6 Zen 3 CPU (Ryzen 5 5600 6c/12t): 6 thin threads (1 por nucleo fisico, sem afogar victory-submit!) + log enxuto sem overhead PowerShell
    VICTORY_LANE_CORE                = '0'
    VICTORY_GUARD_HOT                = '120'
    VICTORY_GUARD_REST               = '6000'
    VICTORY_THIN_THREADS             = '6'
    VICTORY_LAND_THREADS             = '2'
    VICTORY_LAND_SKIP                = '1'
    VICTORY_PIPELINE_WORKERS         = '2'
    VICTORY_PIPELINE_WAIT_MS         = '25'
    VICTORY_PIPELINE_BOOK            = '1'
    RUST_LOG                         = 'warn,victory_gpu::host=info,victory_hle::modules::dstorage=info'

    # Pass 5 Hybrid SSD+HDD DirectStorage: 8 workers (4 ate no HD p/ audio.rpf nao travar levels.rpf + 2 dedicados so p/ SSD!)
    VICTORY_DSTORAGE_WORKERS         = '8'
    VICTORY_DSTORAGE_HDD_WORKERS     = '4'
    VICTORY_DSTORAGE_STAGING_MB      = '256'

    # Iluminacao, KBM e Patches Nativos (1, 2, 5, 6, 7)
    VICTORY_AMBIENT                  = '1.0'
    VICTORY_D3D12_DRED               = 'light'
    VICTORY_PORT_CONSTANTS           = '1'
    VICTORY_PORT_DESCRIPTORS         = '1'
    VICTORY_PORT_CBV                 = '1'
    VICTORY_PORT_GUARD               = '1'
    VICTORY_PORT_JOURNAL             = '1'
    VICTORY_KBM_GTA                  = '1'
}

if (Test-Path $SsdOverlay) {
    $settings.VICTORY_GAME_OVERLAY_DIR = $SsdOverlay
}
if (Test-Path $ColdBase) {
    $settings.VICTORY_GAME_COLD_DIR = $ColdBase
}

if (-not $Cap30) {
    $settings.VICTORY_FRAME_INTERVAL_MS = '16.667'
}

if ($Safe) {
    $settings.VICTORY_UNDER_WIDE = '0'
    $settings.VICTORY_LAND_ECHO  = '0'
} else {
    $settings.VICTORY_THIN         = '1'
    $settings.VICTORY_JOIN_PARTS   = '8'
    $settings.VICTORY_UPLOAD_AHEAD = '1'
}

$paths = 'VICTORY_CONFIG', 'VICTORY_GAME_DIR', 'VICTORY_CACHE_DIR', 'VICTORY_DATA_DIR', 'VICTORY_FIDELITYFX_DIR'
$inherited = @(Get-ChildItem Env:VICTORY_* | Where-Object { $_.Name -notin $paths })
foreach ($entry in $inherited) { Remove-Item "Env:$($entry.Name)" }
foreach ($k in $settings.Keys) { Set-Item "Env:$k" $settings[$k] }

Push-Location $repo
try {
    if (-not $SkipWarm) {
        Write-Host "[VIctory] Pre-compilando quaisquer novos pipelines descobertos na ultima sessao..."
        & $victory warm --used
    }
    $ovState = if (Test-Path $SsdOverlay) { "ATIVO ($SsdOverlay)" } else { "OFF" }
    Write-Host "[VIctory] Iniciando GTA VI (Pass 6 Anti-Crash + Zen3 AVX2 + 64KB GDDR6) | Preset=$Preset ($Output) | SSD=$ovState"
    & $victory run $Exe --execute --console $Console
} finally {
    Pop-Location
}
