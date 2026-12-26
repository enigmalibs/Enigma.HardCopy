using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// Avalonia without a screen, for the tests that create controls: one platform and one UI thread per test process.
/// </summary>
/// <typeparam name="TApplication">The application whose styles and resources the controls resolve.</typeparam>
/// <remarks>
/// <para>
/// Avalonia is set up once per process, and a control belongs to the thread that did it. Each test project therefore
/// registers this as an <i>assembly</i> fixture: it is created before the first test runs, so that no test can touch the
/// dispatcher first and turn its own thread into the UI thread.
/// </para>
/// <para>
/// The work runs on the UI thread with the dispatcher pumped until it is done, never blocked: application code awaits
/// there, and its continuations need that very thread.
/// </para>
/// <para>
/// <b>A binding error fails the test it happens in.</b> Avalonia only logs one, and the page then shows nothing where a
/// value belongs.
/// </para>
/// </remarks>
public sealed class HeadlessAvaloniaFixture<TApplication> : IDisposable
    where TApplication : Application, new()
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    private readonly BlockingCollection<Action> _work = [];
    private readonly BindingErrorSink _bindingErrors = new();
    private readonly Thread _uiThread;

    /// <summary>Initializes the platform, and fails when it does not come up.</summary>
    public HeadlessAvaloniaFixture()
    {
        TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _uiThread = new Thread(() => RunUiThread(ready))
        {
            IsBackground = true,
            Name = "Headless Avalonia",
        };
        _uiThread.Start();

        // Blocking is safe: nothing but the thread just started is waited for, and it never comes back to this one.
        ready.Task.GetAwaiter().GetResult();
    }

    /// <summary>Runs a test's work on the UI thread.</summary>
    /// <param name="work">The work.</param>
    /// <returns>A task that ends as the work did.</returns>
    public Task RunAsync(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);

        return RunAsync(() =>
        {
            work();

            return Task.CompletedTask;
        });
    }

    /// <summary>Runs a test's work on the UI thread, with everything it awaits.</summary>
    /// <param name="work">The work.</param>
    /// <returns>A task that ends as the work did, or fails when the work does not end.</returns>
    public Task RunAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        // The test's own context goes along: xunit keeps its cancellation token there.
        ExecutionContext? context = ExecutionContext.Capture();
        TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _work.Add(() =>
        {
            try
            {
                _bindingErrors.Clear();
                if (context is null)
                {
                    Pump(work);
                }
                else
                {
                    ExecutionContext.Run(context, _ => Pump(work), null);
                }

                _bindingErrors.ThrowIfAny();
                completion.SetResult();
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });

        return completion.Task;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // A background thread: one that is stuck does not keep the process alive.
        _work.CompleteAdding();
        if (_uiThread.Join(_timeout))
        {
            _work.Dispose();
        }
    }

    /// <summary>
    /// Runs the work, with the dispatcher and the render timer, until it ends — animations and layout only move on a tick.
    /// </summary>
    private static void Pump(Func<Task> work)
    {
        Task task = Dispatcher.UIThread.InvokeAsync(work);
        DateTime deadline = DateTime.UtcNow + _timeout;
        while (!task.IsCompleted)
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"The work on the UI thread did not end within {_timeout.TotalSeconds} s.");
            }

            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(1);
        }

        // Ended, so this only hands on its exception.
        task.GetAwaiter().GetResult();
    }

    private void RunUiThread(TaskCompletionSource ready)
    {
        try
        {
            AppBuilder.Configure<TApplication>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();
            Logger.Sink = _bindingErrors;
        }
        catch (Exception ex)
        {
            ready.SetException(ex);

            return;
        }

        ready.SetResult();
        foreach (Action work in _work.GetConsumingEnumerable())
        {
            work();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
