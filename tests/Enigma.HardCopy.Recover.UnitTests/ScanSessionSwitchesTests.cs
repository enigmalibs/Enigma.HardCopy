using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// Zoom and light: offered by a camera that has them, and never left on by a camera that stopped.
/// </summary>
public sealed class ScanSessionSwitchesTests : ScanSessionTestBase
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task WhatTheCameraHas_IsOffered_WhileItRuns(bool canZoom, bool hasLight)
    {
        _scanner.CanZoom = canZoom;
        _scanner.HasLight = hasLight;
        ScanSessionViewModel session = CreateSession();
        Assert.False(session.Switches.HasAny);

        await session.StartScanningCommand.ExecuteAsync(null);
        Assert.True(session.Switches.HasAny);
        Assert.Equal(canZoom, session.Switches.CanZoom);
        Assert.Equal(hasLight, session.Switches.HasLight);

        session.StopScanningCommand.Execute(null);
        Assert.False(session.Switches.HasAny);
    }

    [Fact]
    public async Task BothAreOff_AfterAPause()
    {
        ScanSessionViewModel session = await LitAndZoomedAsync();

        session.StopScanningCommand.Execute(null);
        AssertOff(session);

        await session.StartScanningCommand.ExecuteAsync(null);
        AssertOff(session);
    }

    // The light would otherwise burn on beside a finished recovery.
    [Fact]
    public async Task BothAreOff_OnceEveryCodeIsIn()
    {
        ScanSessionViewModel session = await LitAndZoomedAsync();
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(700));

        _scanner.Show([.. backup.Codes]);

        Assert.Equal(ScanState.Complete, session.State);
        AssertOff(session);
    }

    private async Task<ScanSessionViewModel> LitAndZoomedAsync()
    {
        _scanner.CanZoom = true;
        _scanner.HasLight = true;
        ScanSessionViewModel session = await ScanningSessionAsync();

        session.Switches.IsZoomed = true;
        session.Switches.IsLit = true;
        Assert.True(_scanner.IsZoomed);
        Assert.True(_scanner.IsLit);

        return session;
    }

    private void AssertOff(ScanSessionViewModel session)
    {
        Assert.False(session.Switches.IsZoomed);
        Assert.False(session.Switches.IsLit);
        Assert.False(_scanner.IsZoomed);
        Assert.False(_scanner.IsLit);
    }
}
