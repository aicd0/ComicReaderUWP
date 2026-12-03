// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using ComicReaderUWP.Common.BaseUI;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Models.Misc;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ComicReaderUWP.UserControls.Misc;

internal sealed partial class SearchNavigationBar : BaseUserControl
{
    private const int MAX_HISTORY_SUGGESTIONS = 9;
    private const int SUGGESTION_UPDATE_DELAY_MILLISECONDS = 200;

    private readonly SearchHistoryModel _searchHistory = SearchHistoryModel.Get("Search");

    private bool _hasFocus = false;
    private bool _suggestionUpdateScheduled = false;
    private long _lastSuggestionUpdateTick = 0;

    public SearchNavigationBar()
    {
        InitializeComponent();
    }

    public delegate void SearchTextChangedEventHandler(string text);
    public event SearchTextChangedEventHandler? SearchTextChange;

    public delegate void SearchTextSubmittedEventHandler(string text);
    public event SearchTextSubmittedEventHandler? SearchTextSubmitted;

    public void SetSearchBox(string keywords)
    {
        if (SearchBox.Text == keywords)
        {
            return;
        }

        SearchBox.Text = keywords;
        UpdateUI();
    }

    private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        _hasFocus = true;
        UpdateUI();
        RequestSuggestionUpdate();
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        _hasFocus = false;
        UpdateUI();
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        UpdateUI();

        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            RequestSuggestionUpdate();
        }

        SearchTextChange?.Invoke(sender.Text);
    }

    private void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        string text = args.QueryText.Trim();
        if (text.Length > 0)
        {
            _searchHistory.Save(text);
        }

        sender.IsSuggestionListOpen = false;
        SearchTextSubmitted?.Invoke(args.QueryText);
    }

    private void RequestSuggestionUpdate()
    {
        if (_suggestionUpdateScheduled)
        {
            return;
        }

        long elapsed = Environment.TickCount64 - _lastSuggestionUpdateTick;
        int remaining = SUGGESTION_UPDATE_DELAY_MILLISECONDS - (int)elapsed;
        if (remaining <= 0)
        {
            UpdateSuggestions();
            return;
        }

        _suggestionUpdateScheduled = true;
        CoroutineUtils.Run(async () =>
        {
            await Task.Delay(remaining);
            _suggestionUpdateScheduled = false;
            UpdateSuggestions();
        });
    }

    private void UpdateSuggestions()
    {
        _lastSuggestionUpdateTick = Environment.TickCount64;

        string text = SearchBox.Text.Trim();
        string[] keywords = text.Length == 0 ? [] : text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<string> suggestions = [];
        foreach (string suggestion in _searchHistory.Search(keywords))
        {
            if (string.Equals(suggestion, text, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            suggestions.Add(suggestion);
            if (suggestions.Count >= MAX_HISTORY_SUGGESTIONS)
            {
                break;
            }
        }

        SearchBox.ItemsSource = suggestions;
    }

    private void UpdateUI()
    {
        bool isEmpty = string.IsNullOrEmpty(SearchBox.Text);
        SearchGlyph.Visibility = isEmpty && !_hasFocus ? Visibility.Visible : Visibility.Collapsed;
    }
}
