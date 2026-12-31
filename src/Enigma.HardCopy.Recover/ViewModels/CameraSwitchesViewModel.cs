using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.HardCopy.Recover.Services;

namespace Enigma.HardCopy.Recover.ViewModels;

/// <summary>
/// The switches beside the camera preview: a closer view, and the light. Each is offered only by a camera that has it, and
/// both are off whenever the camera starts.
/// </summary>
public sealed class CameraSwitchesViewModel : ObservableObject
{
    private readonly ICameraScanner _scanner;

    /// <summary>Initializes a new instance of the <see cref="CameraSwitchesViewModel"/> class.</summary>
    /// <param name="scanner">The camera.</param>
    /// <exception cref="ArgumentNullException"><paramref name="scanner"/> is <see langword="null"/>.</exception>
    public CameraSwitchesViewModel(ICameraScanner scanner)
    {
        ArgumentNullException.ThrowIfNull(scanner);

        _scanner = scanner;
    }

    /// <summary>Gets a value indicating whether the running camera has a closer view.</summary>
    public bool CanZoom
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasAny));
            }
        }
    }

    /// <summary>Gets a value indicating whether the running camera has a light.</summary>
    public bool HasLight
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasAny));
            }
        }
    }

    /// <summary>Gets a value indicating whether there is any switch to show.</summary>
    public bool HasAny => CanZoom || HasLight;

    /// <summary>Gets or sets a value indicating whether the camera shows the closer view.</summary>
    public bool IsZoomed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                _scanner.SetZoom(value);
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether the camera's light is on.</summary>
    public bool IsLit
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                _scanner.SetLight(value);
            }
        }
    }

    /// <summary>Offers what the camera has, once it runs.</summary>
    internal void Offer()
    {
        CanZoom = _scanner.CanZoom;
        HasLight = _scanner.HasLight;
    }

    /// <summary>Switches everything off and offers nothing, before the camera stops.</summary>
    internal void Withdraw()
    {
        IsZoomed = false;
        IsLit = false;
        CanZoom = false;
        HasLight = false;
    }
}
