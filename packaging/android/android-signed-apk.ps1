<#
.SYNOPSIS
    Wipes the working tree back to what git tracks, then builds the release APK of HardCopy Recover, the
    Android recovery app, signed with the release key (or, with -DebugKey, with the SDK's debug key), in
    artifacts\.

.DESCRIPTION
    Produces artifacts\Enigma.HardCopy.Recover-X.Y.Z.apk, signed with the release key, or, with -DebugKey,
    artifacts\Enigma.HardCopy.Recover-X.Y.Z-debug-key.apk. X.Y.Z is the <Version> in Directory.Build.props.

    Why the clean: a signing that fails leaves an unsigned "-Signed.apk" behind, which the next build
    takes as up to date, and `dotnet clean` does not remove the publish folder. `git clean -dxf` deletes
    every ignored and untracked file (bin/, obj/, .vs/, TestResults/, ...), so the release is built from
    the sources alone. Keystores (*.keystore, *.jks) are never deleted, and artifacts\ is kept, but for
    the APK about to be built. Untracked files that are not ignored may be work in progress: the script
    lists them and stops, unless -Force is given.

    Why the release key: Android only accepts an update signed with the key the installed app was signed
    with, so every release is signed with the one release key (docs/android.md, "Create the release key"),
    never with the SDK's debug key. Without the keystore the script stops before anything is deleted.

    -DebugKey signs with the SDK's debug key instead, as a plain `dotnet build -c Release` does: no
    keystore and no password, and the HARDCOPY_ANDROID_* variables are ignored. That APK is for your own
    phone, never for a release. The debug key is this machine's own, created by the SDK on first use
    (%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore): only a build signed with it can update an
    app installed from one. The app stores nothing, so uninstalling it first is the way out.

    The PowerShell twin of android-signed-apk.sh: same checks, same order, same APK. Runs on Windows
    PowerShell 5.1 and PowerShell 7. Requires git, the .NET SDK pinned in global.json, the .NET android
    workload, an Android SDK and a JDK (docs/android.md, "Prerequisites"). Close the IDEs that have the
    repository open first.

    Environment:
      HARDCOPY_ANDROID_KEYSTORE           the release keystore
                                          (default: $HOME\keystores\hardcopy-recover.keystore)
      HARDCOPY_ANDROID_KEY_ALIAS          the key's alias in it (default: hardcopy-recover)
      HARDCOPY_ANDROID_KEYSTORE_PASSWORD  its password, which is also the key's; asked for, without echo,
                                          when unset

.PARAMETER Force
    Also delete the untracked files that are not ignored.

.PARAMETER DebugKey
    Sign with the SDK's debug key instead of the release key: no keystore, no password. For your own
    phone, never for a release.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File packaging\android\android-signed-apk.ps1

    Asks for the keystore password, wipes the tree and builds the signed APK.

.EXAMPLE
    $env:HARDCOPY_ANDROID_KEYSTORE = 'D:\keys\hardcopy-recover.keystore'
    .\packaging\android\android-signed-apk.ps1 -Force

    Uses another keystore, and deletes the untracked files too.

.EXAMPLE
    .\packaging\android\android-signed-apk.ps1 -DebugKey

    Wipes the tree and builds the APK signed with the SDK's debug key, for your own phone.
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [switch] $Force,
    [switch] $DebugKey
)

$ErrorActionPreference = 'Stop'

$defaultKeystore = Join-Path $HOME 'keystores\hardcopy-recover.keystore'
$defaultKeyAlias = 'hardcopy-recover'

$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$projectDir = Join-Path $root 'src\Enigma.HardCopy.Recover.Android'
$project = Join-Path $projectDir 'Enigma.HardCopy.Recover.Android.csproj'
$publishDir = Join-Path $projectDir 'bin\Release\net10.0-android\publish'
$artifacts = Join-Path $root 'artifacts'

# Everything is checked before anything is deleted: a refusal leaves the tree as it was.

foreach ($tool in 'git', 'dotnet') {
    if (-not (Get-Command -Name $tool -CommandType Application -ErrorAction SilentlyContinue)) {
        throw "$tool is not on PATH."
    }
}

# git clean must wipe this repository from its root: not a parent repository, not a copy without .git.
# (git's own "fatal: not a git repository" goes to the console: Windows PowerShell 5.1 turns a redirected
# native error line into a terminating error, so it is not silenced.)
$prefix = & git -C $root rev-parse --show-prefix
if ($LASTEXITCODE -ne 0) { throw "$root is not a git work tree." }
if (-not [string]::IsNullOrEmpty($prefix)) { throw "$root is not the root of its git work tree." }

$props = [xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)
$versionNode = $props.SelectSingleNode('/Project/PropertyGroup/Version')
if ($null -eq $versionNode -or $versionNode.InnerText -notmatch '^\d+\.\d+\.\d+$') {
    throw 'Directory.Build.props has no <Version> of the form X.Y.Z.'
}
$version = $versionNode.InnerText

# The debug key's APK has a name of its own: it must neither pass for a release nor replace one.
$suffix = if ($DebugKey) { '-debug-key' } else { '' }
$apk = Join-Path $artifacts "Enigma.HardCopy.Recover-$version$suffix.apk"

if (-not $DebugKey) {
    $keystore = $env:HARDCOPY_ANDROID_KEYSTORE
    if ([string]::IsNullOrEmpty($keystore)) { $keystore = $defaultKeystore }
    $keyAlias = $env:HARDCOPY_ANDROID_KEY_ALIAS
    if ([string]::IsNullOrEmpty($keyAlias)) { $keyAlias = $defaultKeyAlias }

    if (-not (Test-Path -LiteralPath $keystore -PathType Leaf)) {
        throw (@(
            "No release keystore at '$keystore', so nothing was deleted or built."
            'Set HARDCOPY_ANDROID_KEYSTORE to the keystore (and HARDCOPY_ANDROID_KEY_ALIAS if its alias is not'
            """$defaultKeyAlias""). Creating the key is a one-time step: docs/android.md, 'Create the release key'."
            "For your own phone, -DebugKey signs with the SDK's debug key instead, with no keystore."
        ) -join [Environment]::NewLine)
    }

    # MSBuild would resolve a relative path against the project directory, not against the caller's.
    $keystore = (Resolve-Path -LiteralPath $keystore).ProviderPath
}

$untracked = @(& git -C $root ls-files --others --exclude-standard)
if ($LASTEXITCODE -ne 0) { throw 'git ls-files failed.' }
if ($untracked.Count -gt 0 -and -not $Force) {
    throw (@(
        'These untracked files are not ignored, and git clean would delete them:'
        $untracked | ForEach-Object { "    $_" }
        'Commit, stash or move them, or re-run with -Force to delete them.'
    ) -join [Environment]::NewLine)
}

$passwordSetHere = $false
# dotnet picks its SDK from the global.json above the current directory, not above the project: from
# anywhere else, the SDK pinned in global.json would be ignored.
Push-Location -LiteralPath $root
try {
    if (-not $DebugKey -and [string]::IsNullOrEmpty($env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD)) {
        try {
            $secure = Read-Host -Prompt 'Keystore password' -AsSecureString
        }
        catch {
            throw 'HARDCOPY_ANDROID_KEYSTORE_PASSWORD is not set, and there is no terminal to ask for it.'
        }
        $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
        try {
            $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
        }
        finally {
            [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
        }
        if ([string]::IsNullOrEmpty($password)) { throw 'The keystore password is empty.' }

        # The Android build reads the password from the environment (the env: references below), so it
        # appears neither on a command line, nor in the process list, nor in the build log. Removed again
        # in the finally block: a script run from a prompt shares that session's environment.
        $env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD = $password
        $passwordSetHere = $true
        $password = $null
    }

    $what = if ($DebugKey) { "APK signed with the SDK's debug key" } else { 'signed release APK' }
    Write-Host "HardCopy Recover ${version}: $what"
    Write-Host ''

    # Build servers left running by earlier builds can hold files under bin/ and obj/, which git clean
    # then cannot delete. They start again on demand.
    Write-Host '==> Stopping the .NET build servers'
    & dotnet build-server shutdown | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Warning 'Could not stop the .NET build servers.' }

    Write-Host '==> Cleaning the working tree (git clean -dxf, keystores and artifacts\ kept)'
    & git -C $root clean -dxf -e '*.keystore' -e '*.jks' -e '/artifacts/'
    if ($LASTEXITCODE -ne 0) { throw 'git clean failed.' }
    # An earlier build of the same version goes, or it would pass for this one if this one fails.
    if (Test-Path -LiteralPath $apk) { Remove-Item -LiteralPath $apk -Force }

    # Without these properties the Android build signs with the SDK's debug key.
    $signing = @()
    if (-not $DebugKey) {
        $signing = @(
            '-p:AndroidKeyStore=true'
            "-p:AndroidSigningKeyStore=$keystore"
            "-p:AndroidSigningKeyAlias=$keyAlias"
            '-p:AndroidSigningStorePass=env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD'
            '-p:AndroidSigningKeyPass=env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD'
        )
    }

    Write-Host "==> Publishing the $what"
    # AndroidPackageFormat: a Release build makes an .aab as well unless told that the .apk is enough.
    & dotnet publish $project -c Release -f net10.0-android '-p:AndroidPackageFormat=apk' @signing
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet publish failed. A signing failure shows only as MSB6006 ("java" exited with code 2): see docs/android.md, "Troubleshooting".'
    }

    # The build leaves the unsigned package beside the signed one; only the signed one can be installed.
    $signed = @()
    if (Test-Path -LiteralPath $publishDir -PathType Container) {
        $signed = @(Get-ChildItem -LiteralPath $publishDir -Filter '*-Signed.apk' -File)
    }
    if ($signed.Count -ne 1) {
        throw "Expected exactly one *-Signed.apk in $publishDir, found $($signed.Count)."
    }

    New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
    Copy-Item -LiteralPath $signed[0].FullName -Destination $apk

    $size = '{0:N0} MB' -f ($signed[0].Length / 1MB)
    Write-Host ''
    Write-Host "    $apk ($size)"
    Write-Host ''
    if ($DebugKey) {
        Write-Host "Done. Signed with the SDK's debug key: for your own phone, never for a release. To install it:"
        Write-Host "    adb install -r `"$apk`""
    }
    else {
        Write-Host 'Done. Check the signature before it goes anywhere (docs/android.md, "Check it before publishing"):'
        Write-Host "    apksigner verify --verbose --print-certs `"$apk`""
    }
}
finally {
    if ($passwordSetHere) {
        Remove-Item -Path Env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD -ErrorAction SilentlyContinue
    }
    Pop-Location
}
