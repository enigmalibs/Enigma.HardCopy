using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.HardCopy.UI.Services;

/// <summary>Gives the control library's dialog what it lacks: a way to be taken down from code by whoever showed it.</summary>
public static class ContentDialogExtensions
{
    extension(IContentDialogService dialogs)
    {
        /// <summary>Shows a dialog until the user answers, or until it is cancelled.</summary>
        /// <remarks>
        /// While another dialog is on screen this one waits for its turn. Cancelled by then, it is never shown, and the
        /// caller hears of it when that turn comes.
        /// </remarks>
        /// <param name="configure">Fills the dialog in.</param>
        /// <param name="cancellationToken">A token that keeps the dialog from being shown, or closes it when it is open.</param>
        /// <returns>How the user left the dialog.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
        public async Task<DialogResult> ShowAsync(Action<ContentDialog> configure, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(configure);
            cancellationToken.ThrowIfCancellationRequested();

            // Read and written on the UI thread only. Every dialog shares one host, so a cancellation closes what is on it
            // only while that is this dialog: not the one it waits for, and not the next one.
            bool isOpen = false;

            void Configure(ContentDialog dialog)
            {
                cancellationToken.ThrowIfCancellationRequested();
                isOpen = true;
                configure(dialog);
            }

            void Hide()
            {
                if (isOpen)
                {
                    dialogs.HideAsync().Forget();
                }
            }

            using CancellationTokenRegistration registration
                = cancellationToken.Register(() => Dispatcher.UIThread.Post(Hide));
            try
            {
                DialogResult result = await dialogs.ShowAsync(Configure);
                cancellationToken.ThrowIfCancellationRequested();

                return result;
            }
            finally
            {
                isOpen = false;
            }
        }
    }
}
