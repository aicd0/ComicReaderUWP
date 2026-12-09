// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;

namespace ComicReaderUWP.Common.Misc;

internal sealed class ActiveTabTracker
{
    // Can only be accessed on UI thread
    private readonly List<Tuple<int, string>> _tabs = [];

    public Tuple<int, string>? Last => _tabs.Count == 0 ? null : _tabs[_tabs.Count - 1];

    public void Add(int windowId, string tabId)
    {
        if (_tabs.Count > 0)
        {
            Tuple<int, string> last = _tabs[_tabs.Count - 1];
            if (last.Item1 == windowId && last.Item2 == tabId)
            {
                return;
            }
        }

        Remove(windowId, tabId);
        _tabs.Add(new(windowId, tabId));
    }

    public void Remove(int windowId, string tabId)
    {
        for (int i = _tabs.Count - 1; i >= 0; i--)
        {
            Tuple<int, string> tab = _tabs[i];
            if (tab.Item1 == windowId && tab.Item2 == tabId)
            {
                _tabs.RemoveAt(i);
            }
        }
    }
}

internal static class ActiveTabTrackers
{
    public static ActiveTabTracker Reader { get; } = new();
    public static ActiveTabTracker Collection { get; } = new();
}
