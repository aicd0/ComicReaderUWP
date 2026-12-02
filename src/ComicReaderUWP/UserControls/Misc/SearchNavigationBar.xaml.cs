// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;

using ComicReaderUWP.Common.BaseUI;
using ComicReaderUWP.Data.Models.Misc;

using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ComicReaderUWP.UserControls.Misc;

internal sealed partial class SearchNavigationBar : BaseUserControl
{
    private const int MAX_HISTORY_SUGGESTIONS = 9;
    private const int SUGGESTION_UPDATE_DELAY_MILLISECONDS = 200;

    private readonly SearchHistoryModel _searchHistory = SearchHistoryModel.Get("Search");
    private readonly DispatcherQueueTimer _suggestionTimer;

    private bool _hasFocus = false;

    public SearchNavigationBar()
    {
        InitializeComponent();

        _suggestionTimer = DispatcherQueue.CreateTimer();
        _suggestionTimer.Interval = TimeSpan.FromMilliseconds(SUGGESTION_UPDATE_DELAY_MILLISECONDS);
        _suggestionTimer.IsRepeating = false;
        _suggestionTimer.Tick += SuggestionTimer_Tick;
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
        UpdateSuggestions(SearchBox.Text);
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
            _suggestionTimer.Stop();
            _suggestionTimer.Start();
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

    private void SuggestionTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        UpdateSuggestions(SearchBox.Text);
    }

    private void UpdateSuggestions(string text)
    {
        text = text.Trim();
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
