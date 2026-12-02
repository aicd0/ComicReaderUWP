// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;

using ComicReaderUWP.Core.Common.Lifecycle;
using ComicReaderUWP.Core.Common.Lifecycle.Utils;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Models.Misc;

using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using Windows.System;
using Windows.UI.Core;

namespace ComicReaderUWP.Common.HotKey;

internal static class KeyboardShortcutManager
{
    private static readonly MutableLiveData<bool> sShortcutsChangedLiveData = new();
    public static ILiveData<bool> ShortcutsChangedLiveData => sShortcutsChangedLiveData;

    private static List<KeyboardShortcutModel>? sCachedShortcuts;

    static KeyboardShortcutManager()
    {
        AppSettingsModel.KeyboardShortcutsChangedLiveData.Observe(AlwaysActiveLifecycleOwner.Instance, _ =>
        {
            sCachedShortcuts = null;
            sShortcutsChangedLiveData.Emit(true);
        });
    }

    public static IReadOnlyList<KeyboardShortcutModel> GetShortcuts()
    {
        return GetCachedShortcuts();
    }

    public static KeyboardShortcutModel? GetInvokedShortcut(VirtualKey key, XamlRoot? xamlRoot)
    {
        VirtualKeyModifiers modifiers = GetCurrentModifiers();
        if ((modifiers == VirtualKeyModifiers.None || modifiers == VirtualKeyModifiers.Shift) && IsTextInputFocused(xamlRoot))
        {
            return null;
        }

        foreach (KeyboardShortcutModel shortcut in GetCachedShortcuts())
        {
            if (shortcut.Key == key && shortcut.Modifiers == modifiers)
            {
                return shortcut;
            }
        }

        foreach (KeyboardShortcutModel shortcut in KeyboardShortcutActions.InternalShortcuts)
        {
            if (shortcut.Key == key && shortcut.Modifiers == modifiers)
            {
                return shortcut;
            }
        }

        return null;
    }

    public static string GetShortcutDisplayText(string action)
    {
        List<string> keys = [];
        foreach (KeyboardShortcutModel shortcut in GetShortcuts(action))
        {
            keys.Add(shortcut.ToString());
        }

        return string.Join(", ", keys);
    }

    public static void Add(KeyboardShortcutModel shortcut)
    {
        List<KeyboardShortcutModel> shortcuts = [.. GetCachedShortcuts()];
        shortcuts.Add(shortcut);
        AppSettingsModel.KeyboardShortcuts = shortcuts;
    }

    public static void Update(KeyboardShortcutModel original, KeyboardShortcutModel updated)
    {
        List<KeyboardShortcutModel> shortcuts = [.. GetCachedShortcuts()];
        for (int i = 0; i < shortcuts.Count; i++)
        {
            if (shortcuts[i].Action == original.Action && shortcuts[i].HasSameKeys(original))
            {
                shortcuts[i] = updated;
                break;
            }
        }

        AppSettingsModel.KeyboardShortcuts = shortcuts;
    }

    public static void Remove(KeyboardShortcutModel shortcut)
    {
        List<KeyboardShortcutModel> shortcuts = [.. GetCachedShortcuts()];
        for (int i = shortcuts.Count - 1; i >= 0; i--)
        {
            if (shortcuts[i].Action == shortcut.Action && shortcuts[i].HasSameKeys(shortcut))
            {
                shortcuts.RemoveAt(i);
                break;
            }
        }

        AppSettingsModel.KeyboardShortcuts = shortcuts;
    }

    public static void Reset()
    {
        AppSettingsModel.KeyboardShortcuts = [.. KeyboardShortcutActions.DefaultShortcuts];
    }

    public static VirtualKeyModifiers GetCurrentModifiers()
    {
        VirtualKeyModifiers modifiers = VirtualKeyModifiers.None;

        if (IsKeyDown(VirtualKey.Control))
        {
            modifiers |= VirtualKeyModifiers.Control;
        }

        if (IsKeyDown(VirtualKey.Shift))
        {
            modifiers |= VirtualKeyModifiers.Shift;
        }

        if (IsKeyDown(VirtualKey.Menu))
        {
            modifiers |= VirtualKeyModifiers.Menu;
        }

        if (IsKeyDown(VirtualKey.LeftWindows) || IsKeyDown(VirtualKey.RightWindows))
        {
            modifiers |= VirtualKeyModifiers.Windows;
        }

        return modifiers;
    }

    public static bool IsReserved(VirtualKey key, VirtualKeyModifiers modifiers)
    {
        foreach (KeyboardShortcutModel shortcut in KeyboardShortcutActions.InternalShortcuts)
        {
            if (shortcut.Key == key && shortcut.Modifiers == modifiers)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsDuplicate(KeyboardShortcutModel candidate, KeyboardShortcutModel? original)
    {
        string candidateScope = GetScope(candidate.Action);
        foreach (KeyboardShortcutModel shortcut in GetCachedShortcuts())
        {
            if (original is not null && shortcut.Action == original.Action && shortcut.HasSameKeys(original))
            {
                continue;
            }

            if (!shortcut.HasSameKeys(candidate))
            {
                continue;
            }

            if (AreScopesRelated(candidateScope, GetScope(shortcut.Action)))
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyList<KeyboardShortcutModel> GetShortcuts(string action)
    {
        List<KeyboardShortcutModel> shortcuts = [];
        foreach (KeyboardShortcutModel shortcut in GetCachedShortcuts())
        {
            if (shortcut.Action == action)
            {
                shortcuts.Add(shortcut);
            }
        }

        foreach (KeyboardShortcutModel shortcut in KeyboardShortcutActions.InternalShortcuts)
        {
            if (shortcut.Action == action)
            {
                shortcuts.Add(shortcut);
            }
        }

        return shortcuts;
    }

    private static List<KeyboardShortcutModel> GetCachedShortcuts()
    {
        return sCachedShortcuts ??= AppSettingsModel.KeyboardShortcuts;
    }

    private static string GetScope(string action)
    {
        return KeyboardShortcutActions.Get(action)?.Scope ?? KeyboardShortcutActions.RootScope;
    }

    private static bool AreScopesRelated(string scopeA, string scopeB)
    {
        return scopeA == scopeB || scopeA.StartsWith(scopeB + "/", StringComparison.Ordinal) || scopeB.StartsWith(scopeA + "/", StringComparison.Ordinal);
    }

    private static bool IsTextInputFocused(XamlRoot? xamlRoot)
    {
        if (xamlRoot is null)
        {
            return false;
        }

        object? focusedElement = FocusManager.GetFocusedElement(xamlRoot);
        return focusedElement is TextBox or RichEditBox or PasswordBox or AutoSuggestBox;
    }

    private static bool IsKeyDown(VirtualKey key)
    {
        CoreVirtualKeyStates state = InputKeyboardSource.GetKeyStateForCurrentThread(key);
        return state.HasFlag(CoreVirtualKeyStates.Down);
    }
}
