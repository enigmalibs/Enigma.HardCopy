namespace Enigma.HardCopy.Desktop.ViewModels;

/// <summary>
/// One entry of a selector on the settings page: a value and the words offering it.
/// </summary>
/// <typeparam name="T">What is chosen.</typeparam>
/// <param name="Value">The value this option selects.</param>
/// <param name="Label">The words shown in the selector.</param>
public sealed record SettingOption<T>(T Value, string Label)
{
    /// <inheritdoc/>
    public override string ToString() => Label;
}
