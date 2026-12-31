using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// Ties the scripts that build the release APK of HardCopy Recover (<c>packaging/android/android-signed-apk.sh</c>, its
/// PowerShell twin and that one's <c>.bat</c>) to the project they build, and pins what the twins must both do.
/// </summary>
/// <remarks>
/// Nothing in the solution's build reads these scripts. A renamed project, or a change made to one twin only, would
/// otherwise surface on the day of a release, and a clean that no longer spares the signing key would destroy it.
/// </remarks>
public sealed class AndroidPackagingTests
{
    private const string ProjectName = "Enigma.HardCopy.Recover.Android";

    private static string[] Shell { get; } = File.ReadAllLines(Script("android-signed-apk.sh"));

    private static string[] PowerShell { get; } = File.ReadAllLines(Script("android-signed-apk.ps1"));

    private static string BatchFile { get; } = File.ReadAllText(Script("android-signed-apk.bat"));

    [Fact]
    public void BothScripts_BuildTheAndroidHead()
    {
        Assert.True(File.Exists(RepositoryRoot.Combine($"src/{ProjectName}/{ProjectName}.csproj")));

        Assert.Contains($"readonly PROJECT_DIR=\"$ROOT/src/{ProjectName}\"", Shell);
        Assert.Contains(Shell, line => line.Contains($"dotnet publish \"$PROJECT_DIR/{ProjectName}.csproj\" -c Release", StringComparison.Ordinal));

        Assert.Contains($"$projectDir = Join-Path $root 'src\\{ProjectName}'", PowerShell);
        Assert.Contains($"$project = Join-Path $projectDir '{ProjectName}.csproj'", PowerShell);
        Assert.Contains(PowerShell, line => line.Contains("& dotnet publish $project -c Release", StringComparison.Ordinal));
    }

    /// <summary>
    /// The clean deletes ignored files, and a keystore is one: a lost signing key cannot be replaced, and no later APK
    /// could update the installed app. <c>artifacts/</c> holds the packages of earlier builds.
    /// </summary>
    [Fact]
    public void TheClean_KeepsTheSigningKeysAndTheArtifacts()
    {
        const string Exclusions = "clean -dxf -e '*.keystore' -e '*.jks' -e '/artifacts/'";

        Assert.Contains($"git -C \"$ROOT\" {Exclusions}", Shell);
        Assert.Contains($"    & git -C $root {Exclusions}", PowerShell);
    }

    /// <summary>
    /// An APK signed with the debug key has a name of its own: it must neither pass for a release nor replace one.
    /// </summary>
    [Fact]
    public void TheApk_IsNamedAfterItsVersionAndTheDebugKey_InArtifacts()
    {
        Assert.Contains("readonly ARTIFACTS=\"$ROOT/artifacts\"", Shell);
        Assert.Contains("apk=\"$ARTIFACTS/Enigma.HardCopy.Recover-$version$suffix.apk\"", Shell);
        Assert.Contains("[[ \"$debug_key\" != true ]] || suffix=\"-debug-key\"", Shell);

        Assert.Contains("$artifacts = Join-Path $root 'artifacts'", PowerShell);
        Assert.Contains("$apk = Join-Path $artifacts \"Enigma.HardCopy.Recover-$version$suffix.apk\"", PowerShell);
        Assert.Contains("$suffix = if ($DebugKey) { '-debug-key' } else { '' }", PowerShell);
    }

    /// <summary>
    /// Without these properties the Android build signs with the SDK's debug key and says nothing. The password goes
    /// in as an <c>env:</c> reference, so it is neither on a command line nor in the build's log.
    /// </summary>
    /// <param name="property">The MSBuild property, as both scripts pass it.</param>
    [Theory]
    [InlineData("-p:AndroidKeyStore=true")]
    [InlineData("-p:AndroidSigningStorePass=env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD")]
    [InlineData("-p:AndroidSigningKeyPass=env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD")]
    public void BothScripts_SignWithTheReleaseKey(string property)
    {
        Assert.Contains(property, Shell.Select(line => line.Trim()));
        Assert.Contains($"'{property}'", PowerShell.Select(line => line.Trim()));
    }

    /// <summary>Windows PowerShell 5.1 reads a script without a byte-order mark in the ANSI code page.</summary>
    [Fact]
    public void ThePowerShellScript_IsAscii()
        => Assert.DoesNotContain(File.ReadAllBytes(Script("android-signed-apk.ps1")), value => value > 0x7F);

    [Fact]
    public void TheBatchFile_RunsTheScriptBesideIt_WithItsArguments_PastTheExecutionPolicy()
    {
        Assert.Contains("powershell -NoProfile -ExecutionPolicy Bypass -File \"%~dp0android-signed-apk.ps1\" %*", BatchFile, StringComparison.Ordinal);
        Assert.Contains("exit /b %ERRORLEVEL%", BatchFile, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>cmd.exe</c> reads a batch file line by line and an LF-only one can misparse; <c>.gitattributes</c> keeps
    /// <c>*.bat</c> CRLF, and this catches a file that slipped past it.
    /// </summary>
    [Fact]
    public void TheBatchFile_HasWindowsLineEndings()
        => Assert.DoesNotContain("\n", BatchFile.Replace("\r\n", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);

    private static string Script(string name) => RepositoryRoot.Combine($"packaging/android/{name}");
}
