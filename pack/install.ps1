[CmdletBinding()]
param(
    [string]$GameDir = "",
    [switch]$Uninstall
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$ConfigFileName = "Desktop Survivors 98.runtimeconfig.json"
$BackupSuffix = ".mod98.bak"
$HookRelativePath = "BepInEx\core\BepInEx.NET.CoreCLR.dll"
$DefaultSteamDir = "C:\Program Files (x86)\Steam\steamapps\common\Desktop Survivors 98"

function Resolve-GameDir([string]$Requested) {
    $candidates = @()
    if (-not [string]::IsNullOrWhiteSpace($Requested)) {
        $candidates += $Requested
    } else {
        $candidates += $PSScriptRoot
        if ($env:DS98_GAME_DIR) { $candidates += $env:DS98_GAME_DIR }
        $candidates += $DefaultSteamDir
    }

    foreach ($dir in $candidates) {
        if (-not [string]::IsNullOrWhiteSpace($dir) -and (Test-Path -LiteralPath (Join-Path $dir $ConfigFileName))) {
            return (Resolve-Path -LiteralPath $dir).Path
        }
    }

    throw "Could not find '$ConfigFileName'. Extract the Mod98 zip into your Desktop Survivors 98 folder next to DS98.exe, or pass -GameDir <path>."
}

function Write-Utf8NoBom([string]$Path, [string]$Text) {
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, $Text, $encoding)
}

function Ensure-ObjectProperty($Object, [string]$Name, $DefaultValue) {
    if ($null -eq $Object.PSObject.Properties[$Name]) {
        $Object | Add-Member -MemberType NoteProperty -Name $Name -Value $DefaultValue
    }
    return $Object.$Name
}

function Split-StartupHooks([string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) {
        return @()
    }
    return @($Value.Split(';') | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne "" })
}

function Is-BepInExHook([string]$Entry) {
    return $Entry -match '(^|[\\/])BepInEx\.NET\.CoreCLR(\.dll)?$'
}

try {
    $resolvedDir = Resolve-GameDir $GameDir
    $configPath = Join-Path $resolvedDir $ConfigFileName
    $backupPath = $configPath + $BackupSuffix
    $hookPath = Join-Path $resolvedDir $HookRelativePath

    if ($Uninstall) {
        if (Test-Path -LiteralPath $backupPath) {
            Copy-Item -LiteralPath $backupPath -Destination $configPath -Force
            Remove-Item -LiteralPath $backupPath -Force
            Write-Host "Restored $ConfigFileName from backup."
        } else {
            $raw = [System.IO.File]::ReadAllText($configPath)
            $json = $raw | ConvertFrom-Json
            $props = $json.runtimeOptions.configProperties
            if ($null -ne $props -and $null -ne $props.PSObject.Properties["STARTUP_HOOKS"]) {
                $remaining = @(Split-StartupHooks ([string]$props.STARTUP_HOOKS) | Where-Object { -not (Is-BepInExHook $_) })
                if ($remaining.Count -gt 0) {
                    $props.STARTUP_HOOKS = ($remaining -join ";")
                } else {
                    $props.PSObject.Properties.Remove("STARTUP_HOOKS")
                }
                $updated = ($json | ConvertTo-Json -Depth 10) + "`r`n"
                $null = $updated | ConvertFrom-Json
                Write-Utf8NoBom $configPath $updated
                Write-Host "Removed Mod98 startup hook from $ConfigFileName."
            } else {
                Write-Host "Mod98 startup hook is not present in $ConfigFileName."
            }
        }

        Write-Host "Uninstall complete. You can also delete the 'BepInEx' folder to remove all mods and logs."
        exit 0
    }

    if (-not (Test-Path -LiteralPath $hookPath)) {
        throw "Missing '$HookRelativePath' in '$resolvedDir'. Extract the full Mod98 archive into the game folder first."
    }

    $rawJson = [System.IO.File]::ReadAllText($configPath)
    $config = $rawJson | ConvertFrom-Json
    $runtimeOptions = Ensure-ObjectProperty $config "runtimeOptions" ([PSCustomObject]@{})
    $configProps = Ensure-ObjectProperty $runtimeOptions "configProperties" ([PSCustomObject]@{})

    $existingRaw = if ($null -ne $configProps.PSObject.Properties["STARTUP_HOOKS"]) { [string]$configProps.STARTUP_HOOKS } else { "" }
    $existingEntries = @(Split-StartupHooks $existingRaw)
    $hasExistingBepInEx = @($existingEntries | Where-Object { Is-BepInExHook $_ }).Count -gt 0

    if (-not (Test-Path -LiteralPath $backupPath) -and -not $hasExistingBepInEx) {
        Copy-Item -LiteralPath $configPath -Destination $backupPath
        Write-Host "Backed up original config to $(Split-Path -Leaf $backupPath)."
    }

    $otherEntries = @($existingEntries | Where-Object { -not (Is-BepInExHook $_) })
    $newHooks = (@($hookPath) + $otherEntries) -join ";"

    if ($null -eq $configProps.PSObject.Properties["STARTUP_HOOKS"]) {
        $configProps | Add-Member -MemberType NoteProperty -Name "STARTUP_HOOKS" -Value $newHooks
    } else {
        $configProps.STARTUP_HOOKS = $newHooks
    }

    $serialized = ($config | ConvertTo-Json -Depth 10) + "`r`n"
    $null = $serialized | ConvertFrom-Json

    $tempPath = $configPath + ".mod98.tmp"
    Write-Utf8NoBom $tempPath $serialized
    Move-Item -LiteralPath $tempPath -Destination $configPath -Force

    Write-Host "Installed Mod98 hook in: $configPath"
    Write-Host "Hook target: $hookPath"
    Write-Host "Start Desktop Survivors 98 from Steam and check BepInEx\LogOutput.log."
    exit 0
}
catch {
    Write-Error $_.Exception.Message
    exit 1
}
