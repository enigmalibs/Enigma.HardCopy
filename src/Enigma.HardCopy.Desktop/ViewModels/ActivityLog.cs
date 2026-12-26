using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Enigma.HardCopy.UI;

namespace Enigma.HardCopy.Desktop.ViewModels;

/// <summary>
/// What the recovery page has done so far, newest first and limited in length.
/// </summary>
/// <remarks>
/// A page of scans or a paste brings many entries at once. They go in as one change, so the list on screen is laid out once
/// and not once per code.
/// </remarks>
public sealed class ActivityLog : ObservableCollection<StatusMessage>
{
    private readonly int _capacity;

    /// <summary>Initializes a new instance of the <see cref="ActivityLog"/> class.</summary>
    /// <param name="capacity">How many entries are kept.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
    public ActivityLog(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _capacity = capacity;
    }

    /// <summary>Adds what just happened on top, and drops the oldest entries beyond the capacity.</summary>
    /// <param name="entries">The entries, in the order they happened.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries"/> is <see langword="null"/>.</exception>
    public void Prepend(IReadOnlyList<StatusMessage> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
        {
            return;
        }

        CheckReentrancy();

        List<StatusMessage> newest = [.. entries.Reverse().Take(_capacity)];
        List<StatusMessage> older = [.. Items.Take(_capacity - newest.Count)];
        bool dropsSome = older.Count < Items.Count;

        Items.Clear();
        foreach (StatusMessage entry in newest.Concat(older))
        {
            Items.Add(entry);
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));

        // An insertion keeps the reader's place in the list. One event cannot tell of an insertion and a removal, though.
        OnCollectionChanged(dropsSome
            ? new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset)
            : new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, newest, 0));
    }
}
