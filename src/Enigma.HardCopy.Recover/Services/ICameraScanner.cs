using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Recover.Camera;

namespace Enigma.HardCopy.Recover.Services;

/// <summary>
/// The phone's camera, reduced to what a recovery needs from it: start, stop, and the codes it sees.
/// </summary>
/// <remarks>
/// <para>
/// The platform head implements this; the shared project only consumes it, so the whole scanning flow is tested
/// against a fake that raises <see cref="CodesScanned"/> on demand.
/// </para>
/// <para>
/// The same code is reported again on every frame in which it is in view — many times a second. Telling a repeat
/// from a new code is the consumer's job, because only the consumer knows what it has already done with each one.
/// </para>
/// </remarks>
public interface ICameraScanner
{
    /// <summary>
    /// Occurs when one or more QR codes were read from a camera frame. Always raised on the UI thread, so a handler
    /// may touch bound state directly.
    /// </summary>
    event EventHandler<CodesScannedEventArgs>? CodesScanned;

    /// <summary>
    /// Occurs for every frame the camera delivers, for the live preview. Raised on a camera thread, many times a
    /// second: a handler must be quick, must not touch the UI directly, and must not keep the frame's buffers.
    /// </summary>
    event EventHandler<CameraFrameEventArgs>? FrameAvailable;

    /// <summary>
    /// Occurs when a running camera has stopped by itself and will not come back: it failed, or the system took it away for
    /// good. Raised on the UI thread, once the scanner is stopped. <see cref="StartAsync"/> may be tried again.
    /// </summary>
    event EventHandler? CameraLost;

    /// <summary>
    /// Gets a value indicating whether the running camera can show the paper twice as large; <see langword="false"/> while
    /// none runs.
    /// </summary>
    bool CanZoom { get; }

    /// <summary>
    /// Gets a value indicating whether the running camera has a light; <see langword="false"/> while none runs.
    /// </summary>
    bool HasLight { get; }

    /// <summary>
    /// Starts the camera, asking the user for the permission first when it has not been granted.
    /// </summary>
    /// <param name="cancellationToken">A token to stop waiting for the camera.</param>
    /// <returns>
    /// Whether the camera started, and if not, why. Expected failures — a refused permission, a missing or broken
    /// camera — are reported here rather than thrown.
    /// </returns>
    /// <remarks>
    /// Starting a camera that is already running changes nothing and reports <see cref="CameraStartResult.Started"/>.
    /// Zoom and light are off after every start.
    /// </remarks>
    Task<CameraStartResult> StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows the paper twice as large, or at its normal size again. Does nothing when <see cref="CanZoom"/> is
    /// <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// A dense code needs more pixels than a phone gives it at the distance its camera focuses at. Going closer blurs the
    /// picture; this does not, and it takes effect in the frames that are read as well as in the preview.
    /// </remarks>
    /// <param name="isOn">Whether to show the closer view.</param>
    void SetZoom(bool isOn);

    /// <summary>
    /// Switches the camera's light on or off. Does nothing when <see cref="HasLight"/> is <see langword="false"/>.
    /// </summary>
    /// <param name="isOn">Whether the light is to be on.</param>
    void SetLight(bool isOn);

    /// <summary>
    /// Stops the camera. No code is reported after this returns. Stopping a camera that is not running does nothing.
    /// </summary>
    void Stop();
}
