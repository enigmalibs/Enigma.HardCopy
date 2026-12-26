using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Recover.Camera;
using Enigma.HardCopy.Recover.Services;

namespace Enigma.HardCopy.Recover.UnitTests.TestDoubles;

/// <summary>
/// A camera that starts with whatever result the test chose, and "sees" whatever codes the test shows it.
/// </summary>
internal sealed class FakeCameraScanner : ICameraScanner
{
    /// <inheritdoc/>
    public event EventHandler<CodesScannedEventArgs>? CodesScanned;

    /// <inheritdoc/>
    /// <remarks>The session never looks at frames — the preview does — so none are produced.</remarks>
    public event EventHandler<CameraFrameEventArgs>? FrameAvailable
    {
        add { }
        remove { }
    }

    /// <summary>Gets or sets what the next <see cref="StartAsync"/> reports.</summary>
    internal CameraStartResult NextStartResult { get; set; } = CameraStartResult.Started;

    /// <summary>Gets or sets what the next <see cref="StartAsync"/> throws instead of reporting anything.</summary>
    internal Exception? StartFailure { get; set; }

    /// <summary>Gets or sets a start that has not answered yet — a permission dialog on screen, say.</summary>
    internal TaskCompletionSource<CameraStartResult>? Pending { get; set; }

    /// <summary>Gets a value indicating whether the camera is running.</summary>
    internal bool IsRunning { get; private set; }

    /// <summary>Gets how many times the camera was asked to start.</summary>
    internal int StartCount { get; private set; }

    /// <summary>Gets how many times the camera was asked to stop.</summary>
    internal int StopCount { get; private set; }

    /// <inheritdoc/>
    public Task<CameraStartResult> StartAsync(CancellationToken cancellationToken = default)
    {
        StartCount++;
        if (Pending is not null)
        {
            return Pending.Task.WaitAsync(cancellationToken);
        }

        if (StartFailure is not null)
        {
            return Task.FromException<CameraStartResult>(StartFailure);
        }

        IsRunning = NextStartResult is CameraStartResult.Started;

        return Task.FromResult(NextStartResult);
    }

    /// <inheritdoc/>
    public void Stop()
    {
        StopCount++;
        IsRunning = false;
    }

    /// <summary>Reports one frame holding <paramref name="codes"/>, whether or not the camera is running.</summary>
    /// <param name="codes">The texts read from the frame.</param>
    internal void Show(params string[] codes) => CodesScanned?.Invoke(this, new CodesScannedEventArgs(codes));
}
