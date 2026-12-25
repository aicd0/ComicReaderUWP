// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Actions;
using ComicReaderUWP.Common.Localization;
using ComicReaderUWP.Core.Common.Lifecycle;
using ComicReaderUWP.Core.Common.Threading;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Models.Comic;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.Data.Models.Playback;
using ComicReaderUWP.ViewModels;

namespace ComicReaderUWP.Views.Pages.Sidebar.ComicInfo;

internal partial class ComicInfoPageViewModel : INotifyPropertyChanged
{
    private const int MAX_TAG_SUGGESTIONS = 9;

    public event PropertyChangedEventHandler? PropertyChanged;

    private ActionHandler _actionHandler = ActionHandler.Dummy;
    private readonly List<(ComicModel Model, string Title)> _targetSnapshots = [];
    private ComicModel? _rootComic;
    private ComicModel? _selectedComic;
    private IReadOnlyList<string> _imageDescriptions = [];
    private List<ComicModel> _containingCollections = [];
    private int _tagSuggestionRequestId = 0;

    private bool _isEmpty = true;
    public bool IsEmpty
    {
        get => _isEmpty;
        set
        {
            if (_isEmpty == value)
            {
                return;
            }

            _isEmpty = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
        }
    }

    private bool _isTargetSelectorVisible = false;
    public bool IsTargetSelectorVisible
    {
        get => _isTargetSelectorVisible;
        private set
        {
            if (_isTargetSelectorVisible == value)
            {
                return;
            }

            _isTargetSelectorVisible = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTargetSelectorVisible)));
        }
    }

    private int _selectedTargetIndex = -1;
    public int SelectedTargetIndex
    {
        get => _selectedTargetIndex;
        private set
        {
            if (_selectedTargetIndex == value)
            {
                return;
            }

            _selectedTargetIndex = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedTargetIndex)));
        }
    }

    private bool _isComic = false;
    public bool IsComic
    {
        get => _isComic;
        private set
        {
            if (_isComic == value)
            {
                return;
            }

            _isComic = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsComic)));
        }
    }

    private bool _isEditable;
    public bool IsEditable
    {
        get => _isEditable;
        set
        {
            _isEditable = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEditable)));
        }
    }

    private string _comicTitle1 = string.Empty;
    public string ComicTitle1
    {
        get => _comicTitle1;
        set
        {
            if (_comicTitle1 == value)
            {
                return;
            }

            _comicTitle1 = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ComicTitle1)));
        }
    }

    private string _comicTitle2 = string.Empty;
    public string ComicTitle2
    {
        get => _comicTitle2;
        set
        {
            if (_comicTitle2 == value)
            {
                return;
            }

            _comicTitle2 = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ComicTitle2)));
        }
    }

    private string _releaseDateText = string.Empty;
    public string ReleaseDateText
    {
        get => _releaseDateText;
        set
        {
            if (_releaseDateText == value)
            {
                return;
            }

            _releaseDateText = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReleaseDateText)));
        }
    }

    private double _rating;
    public double Rating
    {
        get => _rating;
        set
        {
            if (_rating == value)
            {
                return;
            }

            _rating = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rating)));
        }
    }

    private string _comicDir = string.Empty;
    public string ComicDir
    {
        get => _comicDir;
        set
        {
            if (_comicDir == value)
            {
                return;
            }

            _comicDir = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ComicDir)));
        }
    }

    private string? _coverImageUri = null;
    public string? CoverImageUri
    {
        get => _coverImageUri;
        private set
        {
            if (_coverImageUri == value)
            {
                return;
            }

            _coverImageUri = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoverImageUri)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCoverImageVisible)));
        }
    }

    private bool _hasAnyTags = false;
    public bool HasAnyTags
    {
        get => _hasAnyTags;
        set
        {
            if (_hasAnyTags == value)
            {
                return;
            }

            _hasAnyTags = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasAnyTags)));
        }
    }

    public ComicModel? Comic => _selectedComic;
    public PlaylistModel Playlist { get; set; } = PlaylistModel.CreateEmpty();
    public PlaybackModel? Playback { get; set; }
    public bool IsCoverImageVisible => !string.IsNullOrEmpty(CoverImageUri);
    public ObservableCollection<ComicModel> Targets { get; } = [];
    public ObservableCollection<TagCollectionViewModel> ComicTags { get; } = [];
    public ObservableCollection<string> TagSuggestions { get; } = [];
    public ObservableCollection<string> ImageDescriptions { get; } = [];

    public readonly MutableLiveData<string> ComicDescriptionLiveData = new();
    public readonly MutableLiveData<bool> IsExternalComicLiveData = new(true);
    public readonly MutableLiveData<CompletionStatusEnum> CompletionStatusLiveData = new();

    public void Initialize(ActionHandler actionHandler)
    {
        _actionHandler = actionHandler;
    }

    public void SetComic(ComicModel? comic)
    {
        if (_rootComic == comic)
        {
            return;
        }

        _rootComic = comic;
        _containingCollections = [];
        SyncTargets();
        RefreshTargets();
    }

    public void SetImageDescriptions(IReadOnlyList<string> imageDescriptions)
    {
        _imageDescriptions = imageDescriptions;
        UpdateImageDescriptions();
    }

    public void OnComicUpdated(IEnumerable<long> ids)
    {
        HashSet<long> updatedIds = [.. ids];
        if (!Targets.Any(x => updatedIds.Contains(x.Id)))
        {
            return;
        }

        SyncTargets();

        if (_selectedComic is { } selected && updatedIds.Contains(selected.Id))
        {
            LoadComicInfo();
        }
    }

    public void RefreshTargets()
    {
        ComicModel? root = _rootComic;
        if (root is null || root.Id < 0)
        {
            return;
        }

        CoroutineUtils.Run(async () =>
        {
            IReadOnlySet<long> collectionIds = await CollectionModel.GetCollectionIdsContainingAll((List<long>)[root.Id]);
            List<ComicModel> collections = await ComicModel.BatchFromId(collectionIds);
            collections.Sort((a, b) =>
            {
                int result = string.Compare(a.Title, b.Title, ignoreCase: true);
                return result != 0 ? result : a.Id.CompareTo(b.Id);
            });
            await MainThreadUtils.RunInMainThread(() =>
            {
                if (_rootComic != root)
                {
                    return;
                }

                _containingCollections = collections;
                SyncTargets();
            });
        });
    }

    public void SetSelectedTargetIndex(int index)
    {
        if (index < 0 || index >= Targets.Count || index == _selectedTargetIndex)
        {
            return;
        }

        SetSelectedTarget(Targets[index]);
    }

    public bool AddNewTags(string command)
    {
        ComicModel? comic = _selectedComic;
        if (comic is null || string.IsNullOrWhiteSpace(command))
        {
            return false;
        }

        command = command.ReplaceLineEndings(string.Empty);
        string key = string.Empty;
        string value = command;
        bool overwriteMode = false;
        for (int i = 0; i < command.Length; i++)
        {
            char c = command[i];
            if (LocalizationUtils.Commas.Contains(c))
            {
                break;
            }
            else if (LocalizationUtils.Colons.Contains(c))
            {
                key = command[..i];
                overwriteMode = i + 1 < command.Length && LocalizationUtils.Colons.Contains(command[i + 1]);
                value = command[(overwriteMode ? i + 2 : i + 1)..];
                break;
            }
        }

        key = key.Trim();
        if (string.IsNullOrEmpty(key))
        {
            key = StringResourceProvider.Instance.Default;
        }

        string[] values = value.Split(LocalizationUtils.Commas, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Dictionary<string, HashSet<string>> tags = comic.TagsCopy;
        tags.TryGetValue(key, out HashSet<string>? existingCategoryTags);
        HashSet<string>? previousCategoryTags = existingCategoryTags is null ? null : [.. existingCategoryTags];
        if (existingCategoryTags is null)
        {
            existingCategoryTags = [];
            tags.Add(key, existingCategoryTags);
        }

        if (overwriteMode)
        {
            existingCategoryTags.Clear();
        }

        foreach (string tag in values)
        {
            existingCategoryTags.Add(tag);
        }

        HashSet<TagKey> addedTags = [];
        foreach (string tag in values)
        {
            if (previousCategoryTags is null || !previousCategoryTags.Contains(tag))
            {
                addedTags.Add(new(key, tag));
            }
        }

        CoroutineUtils.Run(async () =>
        {
            await comic.SetTags(tags);
            if (addedTags.Count > 0)
            {
                TagHistoryModel.Instance.Record(addedTags);
            }
        });
        return true;
    }

    public void UpdateTagSuggestions(string text)
    {
        int requestId = ++_tagSuggestionRequestId;
        CoroutineUtils.Run(async () =>
        {
            List<string> suggestions = await SearchTagHistory(text);
            if (requestId != _tagSuggestionRequestId)
            {
                return;
            }

            TagSuggestions.Clear();
            foreach (string suggestion in suggestions)
            {
                TagSuggestions.Add(suggestion);
            }
        });
    }

    public void Reload()
    {
        LoadComicInfo();
    }

    private void SyncTargets()
    {
        List<ComicModel> desiredTargets = [];
        if (_rootComic is { } root)
        {
            desiredTargets.Add(root);
            desiredTargets.AddRange(_containingCollections);
        }

        if (TargetsMatch(desiredTargets))
        {
            return;
        }

        ComicModel? selected = _selectedComic;
        if (selected is null || !desiredTargets.Contains(selected))
        {
            selected = desiredTargets.Count > 0 ? desiredTargets[0] : null;
        }

        _targetSnapshots.Clear();
        Targets.Clear();
        foreach (ComicModel target in desiredTargets)
        {
            Targets.Add(target);
            _targetSnapshots.Add((target, target.Title));
        }

        IsTargetSelectorVisible = Targets.Count > 1;

        // Target items were replaced, so the selector binding must be reapplied even if the selection is unchanged.
        SelectedTargetIndex = -1;
        SetSelectedTarget(selected);
    }

    private bool TargetsMatch(List<ComicModel> desiredTargets)
    {
        if (desiredTargets.Count != _targetSnapshots.Count)
        {
            return false;
        }

        for (int i = 0; i < desiredTargets.Count; i++)
        {
            ComicModel target = desiredTargets[i];
            (ComicModel model, string title) = _targetSnapshots[i];
            if (target != model || target.Title != title)
            {
                return false;
            }
        }

        return true;
    }

    private void SetSelectedTarget(ComicModel? target)
    {
        int index = target is null ? -1 : Targets.IndexOf(target);
        if (index < 0)
        {
            target = Targets.Count > 0 ? Targets[0] : null;
            index = target is null ? -1 : 0;
        }

        if (_selectedComic == target && _selectedTargetIndex == index)
        {
            return;
        }

        bool selectionChanged = _selectedComic != target;
        _selectedComic = target;
        SelectedTargetIndex = index;
        if (selectionChanged)
        {
            LoadComicInfo();
        }
    }

    private void LoadComicInfo()
    {
        ComicModel? comic = _selectedComic;
        if (comic == null)
        {
            IsEmpty = true;
            return;
        }

        IsEmpty = false;
        IsExternalComicLiveData.Emit(comic.IsExternal);

        if (comic.Title1.Length == 0)
        {
            ComicTitle1 = comic.Title;
            ComicTitle2 = string.Empty;
        }
        else
        {
            ComicTitle1 = comic.Title1;
            ComicTitle2 = comic.Title2;
        }

        ReleaseDateText = comic.ReleaseDate is { } releaseDate ?
            ReleaseDateFormatEnumExt.Format(
                releaseDate,
                ReleaseDateFormatEnumExt.StringToReleaseDateFormat(comic.GetExt(ComicExt.RELEASE_DATE_FORMAT))) :
            string.Empty;

        ComicDescriptionLiveData.Emit(comic.Description);

        ComicDir = comic.Location;
        IsComic = !comic.IsCollection;
        CoverImageUri = ComicExt.GetCoverImageUri(comic);
        UpdateImageDescriptions();
        IsEditable = comic.IsEditable;

        TagCollectionViewModel.Update(ComicTags, comic, _actionHandler);
        HasAnyTags = ComicTags.Count > 0;
        CompletionStatusLiveData.Emit(comic.CompletionStatus);

        if (!comic.IsExternal)
        {
            int rating = comic.Rating;
            Rating = rating >= 0 ? rating * 0.05F : -1.0;
        }
    }

    private async Task<List<string>> SearchTagHistory(string text)
    {
        text = text.Trim();
        if (text.IndexOfAny(LocalizationUtils.Commas) >= 0)
        {
            return [];
        }

        string categoryPrefix = string.Empty;
        string separator = ": ";
        string query = text;

        int colonIndex = text.IndexOfAny(LocalizationUtils.Colons);
        if (colonIndex >= 0)
        {
            categoryPrefix = text[..colonIndex].Trim();
            bool overwrite = colonIndex + 1 < text.Length && Array.IndexOf(LocalizationUtils.Colons, text[colonIndex + 1]) >= 0;
            int separatorLength = overwrite ? 2 : 1;
            separator = text.Substring(colonIndex, separatorLength) + " ";
            query = text[(colonIndex + separatorLength)..].Trim();
        }

        List<string> suggestions = [];
        await foreach (TagHistoryEntry entry in TagHistoryModel.Instance.Search(categoryPrefix, query))
        {
            suggestions.Add($"{entry.Category}{separator}{entry.Tag}");
            if (suggestions.Count >= MAX_TAG_SUGGESTIONS)
            {
                break;
            }
        }

        return suggestions;
    }

    private void UpdateImageDescriptions()
    {
        IReadOnlyList<string> imageDescriptions = _selectedComic == _rootComic ? _imageDescriptions : [];
        if (ImageDescriptions.SequenceEqual(imageDescriptions))
        {
            return;
        }

        ImageDescriptions.Clear();
        foreach (string imageDescription in imageDescriptions)
        {
            ImageDescriptions.Add(imageDescription);
        }
    }
}
