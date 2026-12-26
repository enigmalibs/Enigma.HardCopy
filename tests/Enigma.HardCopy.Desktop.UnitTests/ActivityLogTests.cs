using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>The recovery page's list of what happened.</summary>
public sealed class ActivityLogTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private const int Capacity = 5;

    private readonly ActivityLog _log = new(Capacity);
    private readonly List<NotifyCollectionChangedAction> _changes = [];

    [Fact]
    public void SeveralEntries_AreOneInsertion_NewestFirst()
    {
        _log.Prepend(Entries(1, 1));
        _log.CollectionChanged += (_, e) => _changes.Add(e.Action);

        _log.Prepend(Entries(2, 3));

        Assert.Equal(["4", "3", "2", "1"], _log.Select(entry => entry.Text));
        Assert.Equal([NotifyCollectionChangedAction.Add], _changes);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(12)]
    public void BeyondTheCapacity_TheOldestGo_InOneChangeToo(int added)
    {
        _log.Prepend(Entries(1, 4));
        _log.CollectionChanged += (_, e) => _changes.Add(e.Action);

        _log.Prepend(Entries(5, added));

        Assert.Equal(
            Enumerable.Range(5 + added - Capacity, Capacity).Reverse().Select(number => $"{number}"),
            _log.Select(entry => entry.Text));
        Assert.Equal([NotifyCollectionChangedAction.Reset], _changes);
    }

    [Fact]
    public void NoEntries_AreNoChange()
    {
        _log.CollectionChanged += (_, e) => _changes.Add(e.Action);

        _log.Prepend([]);

        Assert.Empty(_changes);
    }

    // The list on screen has to understand both kinds of change.
    [Fact]
    public async Task TheListOnScreen_Follows()
        => await ui.RunAsync(async () =>
        {
            ListBox list = new()
            {
                ItemsSource = _log,
                ItemTemplate = new FuncDataTemplate<StatusMessage>((entry, _) => new TextBlock { Text = entry?.Text }),
            };
            Window window = await list.ShowAsync(300, 600);

            foreach (int[] batch in (int[][])[[1, 1], [2, 3], [5, 3]])
            {
                _log.Prepend(Entries(batch[0], batch[1]));
                await window.SettleAsync();

                Assert.Equal(
                    _log.Select(entry => entry.Text),
                    _log.Select((_, index) => list.ContainerFromIndex(index))
                        .OrderBy(row => row?.Bounds.Y)
                        .Select(row => ((row as ContentControl)?.Content as StatusMessage)?.Text));
            }

            window.Close();
        });

    [Fact]
    public void ACapacityOfNothing_IsRefused() => Assert.Throws<ArgumentOutOfRangeException>(() => new ActivityLog(0));

    private static StatusMessage[] Entries(int first, int count)
        => [.. Enumerable.Range(first, count).Select(number => StatusMessage.Information($"{number}"))];
}
