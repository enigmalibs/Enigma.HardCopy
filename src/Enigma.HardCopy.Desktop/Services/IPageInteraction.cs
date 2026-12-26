using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.Desktop.Services;

/// <summary>
/// The <see cref="IUserInteraction"/> of a page that also puts long operations behind the modal card.
/// </summary>
public interface IPageInteraction : IUserInteraction
{
    /// <summary>Runs an operation behind the card, and takes the card down however the operation ends.</summary>
    /// <param name="title">What is being done — one line, already localized.</param>
    /// <param name="work">
    /// The operation. It starts once the card is up, so that <see cref="ReportStage"/> has one to write on.
    /// </param>
    /// <param name="cancelCommand">
    /// The command that abandons the operation, or <see langword="null"/> when it cannot be abandoned.
    /// </param>
    /// <param name="cancellationToken">
    /// A token that keeps the operation from starting. Once it runs, it is stopped by the token it was given itself.
    /// </param>
    /// <returns>A task that completes, or fails, as <paramref name="work"/> did, once the card is gone.</returns>
    Task RunBehindCardAsync(
        string title,
        Func<Task> work,
        ICommand? cancelCommand = null,
        CancellationToken cancellationToken = default);

    /// <summary>Writes the stage the running operation has reached onto the card. A no-op when there is none.</summary>
    /// <param name="stage">The stage, already localized.</param>
    void ReportStage(string stage);
}
