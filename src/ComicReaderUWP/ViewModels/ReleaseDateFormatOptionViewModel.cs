// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.ComponentModel;

using ComicReaderUWP.Common.BaseUI;
using ComicReaderUWP.Data.Models.Comic;

namespace ComicReaderUWP.ViewModels;

internal partial class ReleaseDateFormatOptionViewModel(ReleaseDateFormatEnum format) : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public ReleaseDateFormatEnum Format { get; } = format;

    private string _text = string.Empty;
    public string Text
    {
        get => _text;
        set
        {
            _text = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));
        }
    }
}
