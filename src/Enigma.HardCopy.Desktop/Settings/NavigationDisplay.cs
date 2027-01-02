namespace Enigma.HardCopy.Desktop.Settings;

/// <summary>
/// How the navigation bar draws its entries. Where there is no title, the tooltip of the icon says it.
/// </summary>
public enum NavigationDisplay
{
    /// <summary>A small icon alone. The default.</summary>
    SmallIcon = 0,

    /// <summary>A small icon with the title beside it.</summary>
    SmallIconAndTitle = 1,

    /// <summary>A large icon alone.</summary>
    LargeIcon = 2,

    /// <summary>A large icon with the title below it.</summary>
    LargeIconAndTitle = 3,
}
