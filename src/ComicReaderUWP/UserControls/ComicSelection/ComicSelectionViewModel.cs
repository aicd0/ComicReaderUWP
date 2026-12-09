// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Constants;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Database;
using ComicReaderUWP.Data.Models.Comic;
using ComicReaderUWP.Data.Models.Favorite;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.ViewModels;

using Microsoft.UI.Xaml.Controls;

namespace ComicReaderUWP.UserControls.ComicSelection;

internal sealed partial class ComicSelectionViewModel : INotifyPropertyChanged
{
    private readonly Func<int> _totalItemCountProvider;
    private readonly List<ComicItemViewModel> _selectedItems = [];
    private readonly List<ComicModel> _selectedComics = [];
    private int _selectionResolutionVersion = 0;
    private Task _selectionResolutionTask = Task.CompletedTask;

    public ComicSelectionViewModel(Func<int> totalItemCountProvider)
    {
        _totalItemCountProvider = totalItemCountProvider;
        _isIncludeCollectionComics = AppDB.MainRegistry.CreateKey(RegistryNames.STATE)
            .GetValueOrDefault(RegistryNames.StateKey.SELECTION_INCLUDE_COLLECTION_COMICS, false);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isSelectMode = false;
    public bool IsSelectMode
    {
        get => _isSelectMode;
        set
        {
            _isSelectMode = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelectMode)));
        }
    }

    private ListViewSelectionMode _comicItemSelectionMode = ListViewSelectionMode.None;
    public ListViewSelectionMode ComicItemSelectionMode
    {
        get => _comicItemSelectionMode;
        set
        {
            _comicItemSelectionMode = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ComicItemSelectionMode)));
        }
    }

    private bool _isIncludeCollectionComics;
    public bool IsIncludeCollectionComics
    {
        get => _isIncludeCollectionComics;
        set
        {
            _isIncludeCollectionComics = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsIncludeCollectionComics)));
        }
    }

    private bool _isAnyComicSelected = false;
    public bool IsAnyComicSelected
    {
        get => _isAnyComicSelected;
        set
        {
            _isAnyComicSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsAnyComicSelected)));
        }
    }

    private bool _isCommandBarSelectAllToggled = false;
    public bool IsCommandBarSelectAllToggled
    {
        get => _isCommandBarSelectAllToggled;
        set
        {
            _isCommandBarSelectAllToggled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCommandBarSelectAllToggled)));
        }
    }

    private bool _isCommandBarFavoriteEnabled = false;
    public bool IsCommandBarFavoriteEnabled
    {
        get => _isCommandBarFavoriteEnabled;
        set
        {
            _isCommandBarFavoriteEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCommandBarFavoriteEnabled)));
        }
    }

    private bool _isCommandBarUnFavoriteEnabled = false;
    public bool IsCommandBarUnFavoriteEnabled
    {
        get => _isCommandBarUnFavoriteEnabled;
        set
        {
            _isCommandBarUnFavoriteEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCommandBarUnFavoriteEnabled)));
        }
    }

    private bool _isCommandBarHideEnabled = false;
    public bool IsCommandBarHideEnabled
    {
        get => _isCommandBarHideEnabled;
        set
        {
            _isCommandBarHideEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCommandBarHideEnabled)));
        }
    }

    private bool _isCommandBarUnHideEnabled = false;
    public bool IsCommandBarUnHideEnabled
    {
        get => _isCommandBarUnHideEnabled;
        set
        {
            _isCommandBarUnHideEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCommandBarUnHideEnabled)));
        }
    }

    public async Task<IReadOnlyList<ComicModel>> GetSelectedComics()
    {
        await _selectionResolutionTask;
        return (List<ComicModel>)[.. _selectedComics];
    }

    public void SetSelectMode(bool enabled)
    {
        if (IsSelectMode == enabled)
        {
            return;
        }

        IsSelectMode = enabled;
        ComicItemSelectionMode = enabled ? ListViewSelectionMode.Multiple : ListViewSelectionMode.None;
        _selectedItems.Clear();
        ResolveSelection();
    }

    public void SetIncludeCollectionComics(bool enabled)
    {
        if (IsIncludeCollectionComics == enabled)
        {
            return;
        }

        IsIncludeCollectionComics = enabled;
        AppDB.MainRegistry.CreateKey(RegistryNames.STATE)
            .Set(RegistryNames.StateKey.SELECTION_INCLUDE_COLLECTION_COMICS, enabled);
        ResolveSelection();
    }

    public void SetSelection(IEnumerable<ComicItemViewModel> selectedItems)
    {
        _selectedItems.Clear();
        _selectedItems.AddRange(selectedItems);
        ResolveSelection();
    }

    public void UpdateCommandBarButtonStates()
    {
        IEnumerable<ComicModel> selectedComics = _selectedComics.Distinct();
        bool allSelected = _selectedItems.DistinctBy(x => x.Comic).Count() == _totalItemCountProvider();
        bool anySelected = false;
        bool favoriteEnabled = false;
        bool unfavoriteEnabled = false;
        bool hideEnabled = false;
        bool unhideEnabled = false;

        IReadOnlySet<long>? favoriteIds = null;
        foreach (ComicModel comic in selectedComics)
        {
            favoriteIds ??= FavoriteModel.Instance.GetAllComicIds();
            anySelected = true;

            if (favoriteIds.Contains(comic.Id))
            {
                unfavoriteEnabled = true;
            }
            else
            {
                favoriteEnabled = true;
            }

            if (comic.IsHidden)
            {
                unhideEnabled = true;
            }
            else
            {
                hideEnabled = true;
            }
        }

        IsAnyComicSelected = anySelected;
        IsCommandBarSelectAllToggled = allSelected;
        IsCommandBarFavoriteEnabled = favoriteEnabled;
        IsCommandBarUnFavoriteEnabled = unfavoriteEnabled;
        IsCommandBarHideEnabled = hideEnabled;
        IsCommandBarUnHideEnabled = unhideEnabled;
    }

    private void ResolveSelection()
    {
        int version = ++_selectionResolutionVersion;
        List<ComicModel> direct = [.. _selectedItems.Select(x => x.Comic)];
        _selectedComics.Clear();
        _selectedComics.AddRange(direct);

        if (IsIncludeCollectionComics && IsSelectMode)
        {
            Task resolution = ResolveSelectionCore(direct, version);
            _selectionResolutionTask = resolution;
            CoroutineUtils.Run(() => resolution);
        }
        else
        {
            _selectionResolutionTask = Task.CompletedTask;
        }

        UpdateCommandBarButtonStates();
    }

    private async Task ResolveSelectionCore(List<ComicModel> direct, int version)
    {
        List<long> collectionIds = [.. direct
            .Where(x => x.IsCollection)
            .Select(x => x.Id)];
        if (collectionIds.Count == 0)
        {
            return;
        }

        List<long> memberIds = await CollectionModel.GetMemberComicIds(collectionIds);
        List<ComicModel> members = await ComicModel.BatchFromId(memberIds);

        if (version != _selectionResolutionVersion)
        {
            return;
        }

        HashSet<long> seen = [.. direct.Select(x => x.Id)];
        _selectedComics.Clear();
        _selectedComics.AddRange(direct);
        _selectedComics.AddRange(members.Where(x => !x.IsCollection && seen.Add(x.Id)));
        UpdateCommandBarButtonStates();
    }
}
