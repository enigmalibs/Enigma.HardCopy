using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Runtime;
using AndroidX.AppCompat.App;
using AndroidX.Camera.Core;
using AndroidX.Camera.Core.ResolutionSelector;
using AndroidX.Camera.Lifecycle;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using Avalonia.Android;
using Avalonia.Threading;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Camera;
using Enigma.HardCopy.Recover.Services;
using Google.Common.Util.Concurrent;
using Java.Lang;
using Java.Nio;
using Java.Util.Concurrent;
using Microsoft.Extensions.Logging;
using Exception = System.Exception;
using Size = Android.Util.Size;

namespace Enigma.HardCopy.Recover.Android;

/// <summary>
/// The <see cref="ICameraScanner"/> of an Android phone: CameraX frames, decoded in this process by Core.
/// </summary>
/// <remarks>
/// <para>
/// <b>One use case, frames only.</b> CameraX delivers each frame to an analyzer on a dedicated thread, and nothing
/// else is bound — no native preview surface. That thread hands the frame to a <see cref="CameraFrameHandler"/>, which reads
/// its codes and raises <see cref="FrameAvailable"/> for the preview: a frame that arrives while an earlier one is being read
/// is shown but not read.
/// </para>
/// <para>
/// <b>Nothing leaves the process, and nothing is written.</b> Decoding is ZXing behind Core's
/// <see cref="ImageDecoder"/> — no Play Services, no barcode SDK — and frames live in reused memory buffers only.
/// </para>
/// <para>
/// <b>A running camera follows the activity.</b> CameraX lets go of it when the activity it is bound to is destroyed, which
/// Android does whenever the font size, the language or the like changes. The camera is then bound to the activity that comes
/// next. When that fails, or the camera itself does, the scan ends with <see cref="CameraLost"/>.
/// </para>
/// <para>
/// The camera is bound to the activity's lifecycle, so it pauses by itself when the app goes to the background and
/// resumes when it returns, with the zoom and the light it had. <see cref="CodesScanned"/> is raised on the UI thread, as
/// the interface promises.
/// </para>
/// </remarks>
internal sealed class CameraXScanner : ICameraScanner
{
    /// <summary>Identifies this scanner's permission request among the activity's results.</summary>
    private const int CameraPermissionRequestCode = 0x4543;

    /// <summary>
    /// The analysis resolution asked for. A dense code needs the pixels — a default-density symbol has over a hundred
    /// modules a side — and 1080p is what every current phone delivers to an analyzer without strain.
    /// </summary>
    private static readonly Size _analysisResolution = new(1920, 1080);

    /// <summary>
    /// The closer view. The sensor of a current phone has at least twice the pixels a side that the analysis resolution takes
    /// from it. Up to there a zoom crops the sensor, and the pixels it gains are real.
    /// </summary>
    private const float ZoomRatio = 2f;

    private const float NoZoomRatio = 1f;

    /// <summary>
    /// How long a camera may be away: taken by another app, or restarting. CameraX opens it again by itself, usually at once;
    /// beyond this, the user has to know that nothing is being scanned.
    /// </summary>
    private static readonly TimeSpan _longestAbsence = TimeSpan.FromSeconds(5);

    private readonly ActivityTracker _activities;
    private readonly ILogger<CameraXScanner> _logger;
    private readonly CameraFrameHandler _frames;
    private readonly IExecutorService _analysisThread = Executors.NewSingleThreadExecutor()
        ?? throw new InvalidOperationException("No executor could be created for the camera frames.");

    private ProcessCameraProvider? _provider;
    private ICamera? _camera;
    private AppCompatActivity? _boundTo;
    private StateObserver? _states;
    private bool _running;
    private bool _isZoomed;
    private bool _isLit;

    // Reused across frames, by the analysis thread alone.
    private byte[] _y = [];
    private byte[] _u = [];
    private byte[] _v = [];

    /// <summary>Initializes a new instance of the <see cref="CameraXScanner"/> class.</summary>
    /// <param name="activities">Knows the activity the camera binds to and asks permission through.</param>
    /// <param name="loggers">
    /// Makes this class's logger, which records why a camera could not start, and those of the classes that take its frames.
    /// None is told a code's text.
    /// </param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public CameraXScanner(ActivityTracker activities, ILoggerFactory loggers)
    {
        ArgumentNullException.ThrowIfNull(activities);
        ArgumentNullException.ThrowIfNull(loggers);

        _activities = activities;
        _logger = loggers.CreateLogger<CameraXScanner>();
        _frames = new CameraFrameHandler(
            codes => CodesScanned?.Invoke(this, new CodesScannedEventArgs(codes)),
            frame => FrameAvailable?.Invoke(this, new CameraFrameEventArgs(frame)),
            loggers);

        // Both live as long as the process, so the subscription never needs undoing.
        _activities.Resumed += OnActivityResumed;
    }

    /// <inheritdoc/>
    public event EventHandler<CodesScannedEventArgs>? CodesScanned;

    /// <inheritdoc/>
    public event EventHandler<CameraFrameEventArgs>? FrameAvailable;

    /// <inheritdoc/>
    public event EventHandler? CameraLost;

    /// <inheritdoc/>
    public bool CanZoom { get; private set; }

    /// <inheritdoc/>
    public bool HasLight { get; private set; }

    /// <inheritdoc/>
    public async Task<CameraStartResult> StartAsync(CancellationToken cancellationToken = default)
    {
        if (_running)
        {
            return CameraStartResult.Started;
        }

        try
        {
            if (_activities.Current is not { } activity
                || activity.PackageManager?.HasSystemFeature(PackageManager.FeatureCameraAny) != true)
            {
                return CameraStartResult.Unavailable;
            }

            if (!await EnsurePermissionAsync(activity, cancellationToken))
            {
                return CameraStartResult.PermissionDenied;
            }

            ProcessCameraProvider provider = _provider ??= await GetProviderAsync(activity, cancellationToken);

            // Read again: another activity may have taken this one's place while the answers were awaited.
            if (_activities.Current is not { } current || !TryBind(provider, current))
            {
                return CameraStartResult.Unavailable;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A camera in use by another app, a device policy, a driver failure: all mean "no camera" to the user.
            // Not only Java's exceptions: the binding and this class throw .NET ones for the same reasons.
            _logger.LogError(ex, "The camera could not be started.");
            return CameraStartResult.Unavailable;
        }

        _frames.Start();
        _running = true;

        return CameraStartResult.Started;
    }

    /// <inheritdoc/>
    public void SetZoom(bool isOn)
    {
        _isZoomed = isOn;
        if (CanZoom)
        {
            Follow(_camera?.CameraControl?.SetZoomRatio(isOn ? ZoomRatio : NoZoomRatio), "zoom");
        }
    }

    /// <inheritdoc/>
    public void SetLight(bool isOn)
    {
        _isLit = isOn;
        if (HasLight)
        {
            Follow(_camera?.CameraControl?.EnableTorch(isOn), "light");
        }
    }

    /// <inheritdoc/>
    public void Stop()
    {
        // First, so that no code goes out while the frames are being unbound.
        _frames.Stop();
        if (!_running)
        {
            return;
        }

        _running = false;
        _isZoomed = false;
        _isLit = false;
        Attach(null, null);
        _provider?.UnbindAll();
    }

    /// <summary>Binds a running camera to the activity that took the place of the one it was bound to.</summary>
    private void OnActivityResumed(AppCompatActivity activity)
    {
        if (!_running || ReferenceEquals(activity, _boundTo))
        {
            return;
        }

        try
        {
            if (_provider is { } provider && TryBind(provider, activity))
            {
                // The user still sees the switches where they left them.
                SetZoom(_isZoomed);
                SetLight(_isLit);
                return;
            }
        }
        catch (Exception ex)
        {
            // Every type, as in StartAsync. Escaping from here, it would end the process.
            _logger.LogError(ex, "The camera could not be started again for a new activity.");
        }

        Lose();
    }

    private void Lose()
    {
        Stop();
        CameraLost?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Binds the camera to an activity, in place of whatever it was bound to.</summary>
    /// <returns><see langword="true"/> unless the device has no camera to bind.</returns>
    private bool TryBind(ProcessCameraProvider provider, AppCompatActivity activity)
    {
        if (ChooseCamera(provider) is not { } camera)
        {
            return false;
        }

        provider.UnbindAll();
        Attach(provider.BindToLifecycle(activity, camera, CreateAnalysis()), activity);

        return true;
    }

    /// <summary>Takes over the camera that was bound, or none: learns what it can do, and listens for its end.</summary>
    private void Attach(ICamera? camera, AppCompatActivity? activity)
    {
        if (_states is not null)
        {
            _camera?.CameraInfo?.CameraState?.RemoveObserver(_states);
            _states = null;
        }

        _camera = camera;
        _boundTo = activity;
        if (activity is not null && camera?.CameraInfo?.CameraState is { } states)
        {
            _states = new StateObserver(states.Value, OnCameraState);
            states.Observe(activity, _states);
        }

        CanZoom = camera?.CameraInfo?.ZoomState?.Value?.JavaCast<IZoomState>() is { } zoom && zoom.MaxZoomRatio >= ZoomRatio;
        HasLight = camera?.CameraInfo?.HasFlashUnit is true;
    }

    /// <summary>Logs a request the camera did not carry out. The user sees that for themselves, and can switch again.</summary>
    private void Follow(IListenableFuture? request, string what)
    {
        if (request is null || _activities.Current is not { } activity)
        {
            return;
        }

        request.AddListener(
            new Runnable(() =>
            {
                try
                {
                    request.Get();
                }
                catch (Java.Lang.Exception ex)
                {
                    // Also how CameraX says that a newer request replaced this one, or that the camera closed meanwhile.
                    _logger.LogDebug(ex, "The camera did not carry out a request for its {What}.", what);
                }
            }),
            ContextCompat.GetMainExecutor(activity));
    }

    private void OnCameraState(CameraState state)
    {
        if (state.Error is { } error && Equals(error.Type, CameraState.ErrorType.Critical))
        {
            _logger.LogError("The camera failed with CameraX's error {Code}.", error.Code);
            Lose();
        }
        else if (IsAway(state))
        {
            StateObserver? waiting = _states;
            DispatcherTimer.RunOnce(
                () =>
                {
                    // Another scan, or another activity, has its own observer.
                    if (_running
                        && ReferenceEquals(_states, waiting)
                        && IsAway(_camera?.CameraInfo?.CameraState?.Value?.JavaCast<CameraState>()))
                    {
                        _logger.LogWarning("The camera has been away for {Seconds} seconds.", _longestAbsence.TotalSeconds);
                        Lose();
                    }
                },
                _longestAbsence);
        }
    }

    /// <summary>Tells whether CameraX waits for a camera that somebody else has, or that is gone.</summary>
    private static bool IsAway(CameraState? state) => Equals(state?.GetType(), CameraState.Type.PendingOpen);

    /// <summary>
    /// The one use case bound: frames to the analyzer, at the analysis resolution or the nearest the camera offers,
    /// always the newest — a frame not analysed in time is dropped rather than queued.
    /// </summary>
    /// <remarks>
    /// The builders mutate themselves and return themselves, so their return values are not chained: the binding
    /// declares them nullable, and the builder in hand is the same object anyway.
    /// </remarks>
    private ImageAnalysis CreateAnalysis()
    {
        ResolutionSelector.Builder resolution = new();
        resolution.SetResolutionStrategy(new ResolutionStrategy(
            _analysisResolution,
            ResolutionStrategy.FallbackRuleClosestHigherThenLower));

        ImageAnalysis.Builder analysis = new();
        analysis.SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest);
        analysis.SetResolutionSelector(resolution.Build());

        ImageAnalysis useCase = analysis.Build()
            ?? throw new InvalidOperationException("CameraX built no analysis use case.");
        useCase.SetAnalyzer(_analysisThread, new FrameAnalyzer(this));

        return useCase;
    }

    /// <summary>Runs on the analysis thread, once per frame.</summary>
    /// <param name="image">The frame. Always closed before this returns, or CameraX delivers no further frame.</param>
    private void Analyze(IImageProxy image)
    {
        try
        {
            IImageProxyPlaneProxy[] planes = image.GetPlanes()
                ?? throw new InvalidOperationException("The camera delivered a frame without planes.");
            int width = image.Width;
            int height = image.Height;

            int lumaLength = CopyPlane(planes[0], ref _y);
            _frames.Take(
                _y,
                lumaLength,
                width,
                height,
                planes[0].RowStride,
                () =>
                {
                    CopyPlane(planes[1], ref _u);
                    CopyPlane(planes[2], ref _v);

                    return new YuvFrame(
                        _y,
                        planes[0].RowStride,
                        _u,
                        _v,
                        planes[1].RowStride,
                        planes[1].PixelStride,
                        width,
                        height,
                        image.ImageInfo?.RotationDegrees ?? 0);
                });
        }
        catch (Exception ex)
        {
            // This runs on a Java thread: an exception escaping here would end the process. One bad frame is not worth
            // that — the next one is a few milliseconds away.
            _frames.ReportLostFrame(ex);
        }
        finally
        {
            image.Close();
        }
    }

    /// <summary>Copies one plane out of the camera's direct buffer into a reused managed array.</summary>
    /// <returns>The number of bytes copied.</returns>
    private static int CopyPlane(IImageProxyPlaneProxy plane, ref byte[] target)
    {
        ByteBuffer buffer = plane.Buffer
            ?? throw new InvalidOperationException("The camera delivered a plane without a buffer.");
        int length = buffer.Remaining();
        if (target.Length < length)
        {
            target = new byte[length];
        }

        IntPtr address = buffer.GetDirectBufferAddress();
        Marshal.Copy(address + buffer.Position(), target, 0, length);

        return length;
    }

    private static CameraSelector? ChooseCamera(ProcessCameraProvider provider)
    {
        // A tablet or a kiosk device may have only a front camera; a code held up to it still scans.
        foreach (CameraSelector? camera in (CameraSelector?[])[CameraSelector.DefaultBackCamera, CameraSelector.DefaultFrontCamera])
        {
            if (camera is not null && provider.HasCamera(camera))
            {
                return camera;
            }
        }

        return null;
    }

    private static Task<ProcessCameraProvider> GetProviderAsync(Context context, CancellationToken cancellationToken)
    {
        IListenableFuture future = ProcessCameraProvider.GetInstance(context);
        TaskCompletionSource<ProcessCameraProvider> provider = new(TaskCreationOptions.RunContinuationsAsynchronously);

        future.AddListener(
            new Runnable(() =>
            {
                try
                {
                    if (future.Get().JavaCast<ProcessCameraProvider>() is { } instance)
                    {
                        provider.TrySetResult(instance);
                    }
                    else
                    {
                        provider.TrySetException(new InvalidOperationException("CameraX returned no camera provider."));
                    }
                }
                catch (Java.Lang.Exception ex)
                {
                    provider.TrySetException(ex);
                }
            }),
            ContextCompat.GetMainExecutor(context));

        // CameraX keeps the provider either way, so a caller that stops waiting loses nothing: the next one gets it at once.
        return provider.Task.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// Asks for the camera permission when it has not been granted yet, and waits for the user's answer.
    /// </summary>
    /// <returns><see langword="true"/> if the camera may be used.</returns>
    /// <exception cref="OperationCanceledException">
    /// The request was called off, or the activity that made it is gone, and the answer with it.
    /// </exception>
    private async Task<bool> EnsurePermissionAsync(AppCompatActivity activity, CancellationToken cancellationToken)
    {
        if (ContextCompat.CheckSelfPermission(activity, Manifest.Permission.Camera) == Permission.Granted)
        {
            return true;
        }

        if (activity is not IActivityResultHandler results)
        {
            return false;
        }

        TaskCompletionSource<bool> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
            if (requestCode == CameraPermissionRequestCode)
            {
                answer.TrySetResult(grantResults.Length > 0 && grantResults[0] == Permission.Granted);
            }
        }

        void OnDestroyed(Activity destroyed)
        {
            if (ReferenceEquals(destroyed, activity))
            {
                answer.TrySetCanceled(CancellationToken.None);
            }
        }

        results.RequestPermissionsResult += OnResult;
        _activities.Destroyed += OnDestroyed;
        try
        {
            ActivityCompat.RequestPermissions(activity, [Manifest.Permission.Camera], CameraPermissionRequestCode);

            using (cancellationToken.Register(() => answer.TrySetCanceled(cancellationToken)))
            {
                return await answer.Task;
            }
        }
        finally
        {
            results.RequestPermissionsResult -= OnResult;
            _activities.Destroyed -= OnDestroyed;
        }
    }

    /// <summary>
    /// Told by CameraX of every state the camera passes through; it hands on those that belong to this scan.
    /// </summary>
    private sealed class StateObserver : Java.Lang.Object, IObserver
    {
        private readonly Java.Lang.Object? _past;
        private readonly Action<CameraState> _changed;

        /// <param name="past">
        /// The state the camera was left in. It is reported first, and may be the failure that ended the last scan.
        /// </param>
        /// <param name="changed">Takes every state after it.</param>
        public StateObserver(Java.Lang.Object? past, Action<CameraState> changed)
        {
            _past = past;
            _changed = changed;
        }

        public void OnChanged(Java.Lang.Object? value)
        {
            if (!ReferenceEquals(value, _past) && value.JavaCast<CameraState>() is { } state)
            {
                _changed(state);
            }
        }
    }

    /// <summary>The Java-side analyzer CameraX calls; it only forwards to the scanner.</summary>
    private sealed class FrameAnalyzer : Java.Lang.Object, ImageAnalysis.IAnalyzer
    {
        private readonly CameraXScanner _scanner;

        public FrameAnalyzer(CameraXScanner scanner)
        {
            _scanner = scanner;
        }

        public void Analyze(IImageProxy? image)
        {
            if (image is not null)
            {
                _scanner.Analyze(image);
            }
        }
    }
}
