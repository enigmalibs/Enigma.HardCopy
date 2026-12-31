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
    /// <remarks>The preview looks at frames and the session never does, so only <see cref="Deliver"/> raises it.</remarks>
    public event EventHandler<CameraFrameEventArgs>? FrameAvailable;

    /// <inheritdoc/>
    public event EventHandler? CameraLost;

    /// <summary>Gets a value indicating whether anybody looks at the frames.</summary>
    internal bool HasViewer => FrameAvailable is not null;

    /// <summary>Gets or sets what the next <see cref="StartAsync"/> reports.</summary>
    internal CameraStartResult NextStartResult { get; set; } = CameraStartResult.Started;

    /// <summary>Gets or sets what the next <see cref="StartAsync"/> throws instead of reporting anything.</summary>
    internal Exception? StartFailure { get; set; }

    /// <summary>Gets or sets a start that has not answered yet — a permission dialog on screen, say.</summary>
    internal TaskCompletionSource<CameraStartResult>? Pending { get; set; }

    /// <inheritdoc/>
    public bool CanZoom { get; set; }

    /// <inheritdoc/>
    public bool HasLight { get; set; }

    /// <summary>Gets a value indicating whether the closer view was asked for.</summary>
    internal bool IsZoomed { get; private set; }

    /// <summary>Gets a value indicating whether the light was asked for.</summary>
    internal bool IsLit { get; private set; }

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
    public void SetZoom(bool isOn) => IsZoomed = isOn;

    /// <inheritdoc/>
    public void SetLight(bool isOn) => IsLit = isOn;

    /// <inheritdoc/>
    public void Stop()
    {
        StopCount++;
        IsRunning = false;
    }

    /// <summary>Fails while running, as a camera does that the system takes away for good.</summary>
    internal void Fail()
    {
        IsRunning = false;
        CameraLost?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Hands out one frame's picture, whether or not the camera is running.</summary>
    /// <param name="frame">The frame.</param>
    internal void Deliver(YuvFrame frame) => FrameAvailable?.Invoke(this, new CameraFrameEventArgs(frame));

    /// <summary>Reports one frame holding <paramref name="codes"/>, whether or not the camera is running.</summary>
    /// <param name="codes">The texts read from the frame.</param>
    internal void Show(params string[] codes) => CodesScanned?.Invoke(this, new CodesScannedEventArgs(codes));
}
