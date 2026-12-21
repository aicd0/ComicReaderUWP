// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Localization;
using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Common.Plugins;
using ComicReaderUWP.Common.Storage;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Core.Common.Algorithm;
using ComicReaderUWP.Core.Common.DebugTools;
using ComicReaderUWP.Core.Common.ErrorHandling;
using ComicReaderUWP.Core.Common.Lifecycle;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Models.Comic;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.Data.Models.TagInfo;
using ComicReaderUWP.ViewModels;

namespace ComicReaderUWP.Views.Dialogs.EditComicInfo;

internal partial class EditComicInfoDialogViewModel : INotifyPropertyChanged
{
    #region Constructor

    private const string TAG = nameof(EditComicInfoDialogViewModel);

    private const int MAX_TAG_SUGGESTIONS = 20;
    private const int TAG_SUGGESTION_REFRESH_DELAY = 200;

    private readonly List<ComicModel> _comics = [];
    private bool _tagSuggestionRefreshPending = false;
    private int _tagSuggestionRefreshId = 0;
    private bool _tagDiffMode = true;
    private bool _clearReaderSettings = false;
    private string? _coverImagePendingFilePath = null;
    private string? _backgroundImagePendingFilePath = null;
    private Dictionary<string, HashSet<string>> _commonTags = [];
    private List<TagLinkModel.LinkModel> _commonLinks = [];

    public EditComicInfoDialogViewModel()
    {
        TagSuggestions.CollectionChanged += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasTagSuggestions)));
    }

    #endregion

    #region Public API

    public event PropertyChangedEventHandler? PropertyChanged;

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
    }

    private bool _isCreationMode = false;
    public bool IsCreationMode
    {
        get => _isCreationMode;
        set
        {
            _isCreationMode = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCreationMode)));
        }
    }

    private bool _isCollectionOnlyMode = false;
    public bool IsCollectionOnlyMode
    {
        get => _isCollectionOnlyMode;
        set
        {
            _isCollectionOnlyMode = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCollectionOnlyMode)));
        }
    }

    private bool _title1Changed = false;
    public bool Title1Changed
    {
        get => _title1Changed;
        set
        {
            _title1Changed = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title1Changed)));
        }
    }

    private string _title1 = string.Empty;
    public string Title1
    {
        get => _title1;
        set
        {
            _title1 = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title1)));
        }
    }

    private bool _title2Changed = false;
    public bool Title2Changed
    {
        get => _title2Changed;
        set
        {
            _title2Changed = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title2Changed)));
        }
    }

    private string _title2 = string.Empty;
    public string Title2
    {
        get => _title2;
        set
        {
            _title2 = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title2)));
        }
    }

    private bool _descriptionChanged = false;
    public bool DescriptionChanged
    {
        get => _descriptionChanged;
        set
        {
            _descriptionChanged = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DescriptionChanged)));
        }
    }

    private string _description = string.Empty;
    public string Description
    {
        get => _description;
        set
        {
            _description = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Description)));
        }
    }

    private bool _tagsChanged = false;
    public bool TagsChanged
    {
        get => _tagsChanged;
        set
        {
            _tagsChanged = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TagsChanged)));
        }
    }

    private string _tags = string.Empty;
    public string Tags
    {
        get => _tags;
        set
        {
            _tags = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Tags)));
        }
    }

    private bool _isTagInfoBarOpen = false;
    public bool IsTagInfoBarOpen
    {
        get => _isTagInfoBarOpen;
        set
        {
            _isTagInfoBarOpen = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTagInfoBarOpen)));
        }
    }

    private bool _ratingChanged = false;
    public bool RatingChanged
    {
        get => _ratingChanged;
        set
        {
            _ratingChanged = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RatingChanged)));
        }
    }

    private string _rating = string.Empty;
    public string Rating
    {
        get => _rating;
        set
        {
            _rating = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rating)));
        }
    }

    private bool _ratingPercentageEnabled = true;
    public bool RatingPercentageEnabled
    {
        get => _ratingPercentageEnabled;
        set
        {
            _ratingPercentageEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RatingPercentageEnabled)));
        }
    }

    private bool _releaseDateValueChanged = false;
    private bool _releaseDateFormatChanged = false;
    private bool _releaseDateChanged = false;
    public bool ReleaseDateChanged
    {
        get => _releaseDateChanged;
        set
        {
            _releaseDateChanged = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReleaseDateChanged)));
        }
    }

    private DateTimeOffset? _releaseDate = null;
    public DateTimeOffset? ReleaseDate
    {
        get => _releaseDate;
        set
        {
            _releaseDate = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReleaseDate)));
        }
    }

    public ReleaseDateFormatOptionViewModel[] ReleaseDateFormatOptions { get; } =
    [
        new(ReleaseDateFormatEnum.Default),
        new(ReleaseDateFormatEnum.Short),
        new(ReleaseDateFormatEnum.Long),
        new(ReleaseDateFormatEnum.Year),
    ];

    private ReleaseDateFormatOptionViewModel? _selectedReleaseDateFormatOption;
    public ReleaseDateFormatOptionViewModel? SelectedReleaseDateFormatOption
    {
        get => _selectedReleaseDateFormatOption;
        set
        {
            if (value is null || _selectedReleaseDateFormatOption == value)
            {
                return;
            }

            _selectedReleaseDateFormatOption = value;
            _releaseDateFormatChanged = true;
            ReleaseDateChanged = true;
        }
    }

    private bool _coverImageChanged = false;
    public bool CoverImageChanged
    {
        get => _coverImageChanged;
        set
        {
            _coverImageChanged = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoverImageChanged)));
        }
    }

    private bool _backgroundImageChanged = false;
    public bool BackgroundImageChanged
    {
        get => _backgroundImageChanged;
        set
        {
            _backgroundImageChanged = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BackgroundImageChanged)));
        }
    }

    public ObservableCollection<LinkItemViewModel> Links { get; } = [];
    public ObservableCollection<TagViewModel> TagSuggestions { get; } = [];
    public bool HasTagSuggestions => TagSuggestions.Count > 0;
    public readonly MutableLiveData<bool> TagSuggestionInsertedLiveData = new();
    public ResourceUri? CoverImageUri { get; private set; }
    public ResourceUri? BackgroundImageUri { get; private set; }

    public void Initialize(IEnumerable<ComicModel> comics)
    {
        _comics.AddRange(comics);
        IsCreationMode = comics.All(x => x.IsExternal);
        IsCollectionOnlyMode = comics.All(x => x.IsCollection);
        Title = GetTitle();

        Title1 = ToStandardString(ExtractCommonValue((comic) => comic.Title1, string.Empty));
        Title2 = ToStandardString(ExtractCommonValue((comic) => comic.Title2, string.Empty));
        Description = ToStandardString(ExtractCommonValue((comic) => comic.Description, string.Empty));

        string commonRating = ExtractCommonValue(comic => comic.Rating.ToString(), string.Empty);
        Rating = commonRating == "-1" ? string.Empty : commonRating;
        SetRatingPercentageEnabled(AppSettingsModel.RatingPercentageEnabled);

        ReleaseDate = ExtractCommonValue(comic => comic.ReleaseDate is { } date ? new DateTimeOffset(date) : null, (DateTimeOffset?)null);
        string commonReleaseDateFormat = ExtractCommonValue(comic => comic.GetExt(ComicExt.RELEASE_DATE_FORMAT) ?? string.Empty, string.Empty);
        ReleaseDateFormatEnum releaseDateFormat = ReleaseDateFormatEnumExt.StringToReleaseDateFormat(commonReleaseDateFormat);
        _selectedReleaseDateFormatOption = ReleaseDateFormatOptions.First(option => option.Format == releaseDateFormat);
        UpdateReleaseDateFormatTexts();

        InitializeTags();
        CoroutineUtils.Run(RefreshTagSuggestions);
        InitializeLinks();
        InitializeImages();
    }

    public async Task Save()
    {
        // Rating
        int rating = -1;
        if (_ratingChanged)
        {
            if (string.IsNullOrEmpty(_rating))
            {
                rating = -1;
            }
            else if (float.TryParse(_rating, out float ratingFloat))
            {
                if (_ratingPercentageEnabled)
                {
                    rating = Math.Clamp((int)ratingFloat, 0, 100);
                }
                else
                {
                    rating = Math.Clamp((int)Math.Round(ratingFloat * 20F, MidpointRounding.AwayFromZero), 0, 100);
                }
            }
            else
            {
                _ratingChanged = false;
            }
        }

        // Release date
        DateTime? releaseDate = _releaseDate is { } releaseDateValue ? releaseDateValue.DateTime : null;
        string? releaseDateFormat = ReleaseDateFormatEnumExt.ReleaseDateFormatToString(
            _selectedReleaseDateFormatOption?.Format ?? ReleaseDateFormatEnum.Default);

        // Tags
        List<KeyValuePair<string, List<string>>> newTags = ParseTagString(_tags);

        // Links
        List<TagLinkModel.LinkModel> DiffLink(List<TagLinkModel.LinkModel> linksA, List<TagLinkModel.LinkModel> linksB)
        {
            List<TagLinkModel.LinkModel> diff = [];
            foreach (TagLinkModel.LinkModel link in linksA)
            {
                bool found = false;
                foreach (TagLinkModel.LinkModel other in linksB)
                {
                    if (link.Name == other.Name && link.Link == other.Link)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    diff.Add(link);
                }
            }

            return diff;
        }

        List<TagLinkModel.LinkModel> oldLinks = _commonLinks;
        List<TagLinkModel.LinkModel> newLinks = Links.ToList()
            .ConvertAll(i => new TagLinkModel.LinkModel() { Name = i.Name, Link = i.Link })
            .FindAll(i => !string.IsNullOrWhiteSpace(i.Name) && !string.IsNullOrWhiteSpace(i.Link));
        List<TagLinkModel.LinkModel> addedLinks = DiffLink(newLinks, oldLinks);
        List<TagLinkModel.LinkModel> removedLinks = DiffLink(oldLinks, newLinks);

        CoroutineUtils.Run(() => BusyStateManager.WithBusyState(async () =>
        {
            List<Task> tasks = [];
            HashSet<TagKey> addedTags = [];
            foreach (ComicModel comic in _comics)
            {
                bool needFlushExt = false;

                if (_title1Changed)
                {
                    tasks.Add(comic.SetTitle1(_title1));
                }

                if (_title2Changed)
                {
                    tasks.Add(comic.SetTitle2(_title2));
                }

                if (_descriptionChanged)
                {
                    tasks.Add(comic.SetDescription(_description));
                }

                if (_ratingChanged)
                {
                    tasks.Add(comic.SetRating(rating));
                }

                if (_releaseDateValueChanged)
                {
                    tasks.Add(comic.SetReleaseDate(releaseDate));
                }

                if (_releaseDateFormatChanged)
                {
                    comic.SetExt(ComicExt.RELEASE_DATE_FORMAT, releaseDateFormat);
                    needFlushExt = true;
                }

                if (_tagsChanged)
                {
                    Dictionary<string, HashSet<string>> comicTags = [];
                    HashSet<TagKey> previousTags = [];
                    foreach (KeyValuePair<string, ComicTagCategory> item in comic.Tags)
                    {
                        HashSet<string> tags = [.. item.Value.Tags];
                        comicTags[item.Key] = tags;
                        foreach (string tag in tags)
                        {
                            previousTags.Add(new(item.Key, tag));
                        }
                    }

                    Dictionary<string, HashSet<string>> mergedTags = MergeTags(comicTags, _commonTags, newTags, _tagDiffMode);
                    foreach (KeyValuePair<string, HashSet<string>> pair in mergedTags)
                    {
                        foreach (string tag in pair.Value)
                        {
                            TagKey key = new(pair.Key, tag);
                            if (!previousTags.Contains(key))
                            {
                                addedTags.Add(key);
                            }
                        }
                    }

                    tasks.Add(comic.SetTags(mergedTags));
                }

                if (addedLinks.Count + removedLinks.Count > 0)
                {
                    MergeLinks(comic, addedLinks, removedLinks);
                    needFlushExt = true;
                }

                if (_coverImageChanged)
                {
                    comic.SetExt(ComicExt.COVER_INDEX, null);
                    await ApplyImageChange(comic, ComicExt.COVER_IMAGE, _coverImagePendingFilePath);
                    needFlushExt = true;
                }

                if (_backgroundImageChanged)
                {
                    await ApplyImageChange(comic, ComicExt.BACKGROUND_IMAGE, _backgroundImagePendingFilePath);
                    needFlushExt = true;
                }

                if (_clearReaderSettings)
                {
                    comic.SetExt(ComicExt.READER_SETTING_PRESET_KEY, null);
                    comic.SetExt(ComicExt.CUSTOM_READER_SETTINGS, null);
                    needFlushExt = true;
                }

                if (needFlushExt)
                {
                    tasks.Add(comic.FlushExt());
                }
            }

            await Task.WhenAll(tasks);

            if (addedTags.Count > 0)
            {
                TagHistoryModel.Instance.Record(addedTags);
            }

            if (IsCreationMode)
            {
                foreach (ComicModel comic in _comics)
                {
                    await comic.Save();
                }
            }

            foreach (ComicModel comic in _comics)
            {
                foreach (PluginContext plugin in PluginManager.Instance.GetActivePlugins())
                {
                    plugin.DispatchComicEditedEvent(comic);
                }
            }
        }));
    }

    public void SetTitle1(string text)
    {
        text = ToStandardString(text);
        if (text == _title1)
        {
            return;
        }

        _title1 = text;
        Title1Changed = true;
    }

    public void SetTitle2(string text)
    {
        text = ToStandardString(text);
        if (text == _title2)
        {
            return;
        }

        _title2 = text;
        Title2Changed = true;
    }

    public void SetDescription(string text)
    {
        text = ToStandardString(text);
        if (text == _description)
        {
            return;
        }

        _description = text;
        DescriptionChanged = true;
    }

    public void SetRating(string ratingText)
    {
        float? ParseRating(string input)
        {
            input = input.Trim();
            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            if (input == ".")
            {
                return 0F;
            }

            if (input.StartsWith('.'))
            {
                input = "0" + input;
            }

            if (float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
            {
                return result;
            }

            return null;
        }

        if (string.IsNullOrEmpty(ratingText))
        {
            RatingChanged = true;
            _rating = string.Empty;
            return;
        }

        float? rating = ParseRating(ratingText);
        if (rating.HasValue)
        {
            RatingChanged = true;
            _rating = rating.Value.ToString();
        }
        else
        {
            RatingChanged = false;
        }
    }

    public void SetRatingPercentageEnabled(bool enabled)
    {
        if (_ratingPercentageEnabled == enabled)
        {
            return;
        }

        RatingPercentageEnabled = enabled;
        AppSettingsModel.RatingPercentageEnabled = enabled;

        if (!string.IsNullOrEmpty(_rating) && float.TryParse(_rating, out float ratingFloat))
        {
            if (enabled)
            {
                Rating = Math.Clamp((int)Math.Round(ratingFloat * 20F, MidpointRounding.AwayFromZero), 0, 100).ToString();
            }
            else
            {
                Rating = Math.Clamp(Math.Round(ratingFloat * 0.05F, 2, MidpointRounding.AwayFromZero), 0F, 5F).ToString("0.##");
            }
        }
    }

    public void SetReleaseDate(DateTimeOffset? releaseDate)
    {
        if (_releaseDate == releaseDate)
        {
            return;
        }

        ReleaseDate = releaseDate;
        _releaseDateValueChanged = true;
        ReleaseDateChanged = true;
        UpdateReleaseDateFormatTexts();
    }

    public void SetTags(string text)
    {
        text = ToStandardString(text);
        if (text == _tags)
        {
            return;
        }

        _tags = text;
        TagsChanged = true;
        ScheduleRefreshTagSuggestions();
    }

    public void SetTagDiffMode(bool diffMode)
    {
        _tagDiffMode = diffMode;
        TagsChanged = true;
    }

    public void SetClearReaderSettings(bool clearReaderSettings)
    {
        _clearReaderSettings = clearReaderSettings;
    }

    public void SetCoverImage(string? pendingFilePath)
    {
        _coverImagePendingFilePath = pendingFilePath;
        CoverImageChanged = true;
    }

    public void SetBackgroundImage(string? pendingFilePath)
    {
        _backgroundImagePendingFilePath = pendingFilePath;
        BackgroundImageChanged = true;
    }

    public async Task OpenMetadataFolder()
    {
        ComicModel? comic = _comics.Count > 0 ? _comics[0] : null;
        if (comic is null)
        {
            return;
        }

        string resourceId = comic.GetExt(ComicExt.RESOURCE_UUID) ?? string.Empty;
        if (string.IsNullOrEmpty(resourceId))
        {
            resourceId = ResourceManager.Acquire();
            comic.SetExt(ComicExt.RESOURCE_UUID, resourceId);
            await comic.FlushExt();
        }

        string? folderPath = await ResourceManager.CreateFolder(resourceId);
        if (folderPath is null)
        {
            return;
        }

        OperationResult err = await ThirdPartyLauncher.ShowInFileExplorer(folderPath);
        if (!err.IsSuccessful)
        {
            Logger.E(TAG, err.Message, err.Exception);
        }
    }

    #endregion

    #region Tags

    private void InitializeTags()
    {
        TagsChanged = false;
        Dictionary<string, HashSet<string>> commonTags = [];
        for (int i = 0; i < _comics.Count; i++)
        {
            ComicModel comic = _comics[i];

            Dictionary<string, HashSet<string>> comicTags = [];
            foreach (KeyValuePair<string, ComicTagCategory> item in comic.Tags)
            {
                comicTags[item.Key] = [.. item.Value.Tags];
            }

            if (i == 0)
            {
                foreach (KeyValuePair<string, HashSet<string>> pair in comicTags)
                {
                    commonTags[pair.Key] = pair.Value;
                }
            }
            else
            {
                List<string> keys = [.. commonTags.Keys];
                foreach (string key in keys)
                {
                    if (comicTags.TryGetValue(key, out HashSet<string>? tags))
                    {
                        commonTags[key].IntersectWith(tags);
                    }
                    else
                    {
                        commonTags.Remove(key);
                    }
                }
            }
        }

        _commonTags = commonTags;
        StringBuilder sb = new();
        IEnumerable<KeyValuePair<string, HashSet<string>>> orderedCommonTags = commonTags.OrderBy(x => x.Key.ToLowerInvariant());
        foreach (KeyValuePair<string, HashSet<string>> pair in orderedCommonTags)
        {
            sb.Append(pair.Key).Append(": ");
            bool first = true;
            IEnumerable<string> orderedTags = pair.Value.OrderBy(x => x.ToLowerInvariant());
            foreach (string tag in orderedTags)
            {
                if (!first)
                {
                    sb.Append(", ");
                }
                first = false;
                sb.Append(tag);
            }

            sb.Append('\n');
        }

        Tags = ToStandardString(sb.ToString());
    }

    private void InsertTagSuggestion(string category, string tag)
    {
        category = category.Trim();
        tag = tag.Trim();
        if (category.Length == 0 || tag.Length == 0)
        {
            return;
        }

        TagViewModel? suggestion = null;
        string displayText = $"{category}.{tag}";
        foreach (TagViewModel item in TagSuggestions)
        {
            if (string.Equals(item.Tag, displayText, StringComparison.OrdinalIgnoreCase))
            {
                suggestion = item;
                break;
            }
        }

        List<string> lines = _tags.Length == 0 ? [] : [.. _tags.Split('\n')];
        bool inserted = false;
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            int colonIndex = line.IndexOfAny(LocalizationUtils.Colons);
            if (colonIndex < 0 || !string.Equals(line[..colonIndex].Trim(), category, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int valueIndex = colonIndex + 1;
            if (valueIndex < line.Length && Array.IndexOf(LocalizationUtils.Colons, line[valueIndex]) >= 0)
            {
                valueIndex++;
            }

            string[] existingTags = line[valueIndex..].Split(LocalizationUtils.Commas, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (existingTags.Any(x => string.Equals(x, tag, StringComparison.OrdinalIgnoreCase)))
            {
                if (suggestion is not null)
                {
                    TagSuggestions.Remove(suggestion);
                }
                return;
            }

            string trimmedLine = line.TrimEnd();
            lines[i] = existingTags.Length == 0 ? $"{trimmedLine} {tag}" : $"{trimmedLine}, {tag}";
            inserted = true;
            break;
        }

        if (!inserted)
        {
            lines.Add($"{category}: {tag}");
        }

        Tags = ToStandardString(string.Join('\n', lines));
        TagsChanged = true;
        if (suggestion is not null)
        {
            TagSuggestions.Remove(suggestion);
        }
        TagSuggestionInsertedLiveData.Emit(true);
        ScheduleRefreshTagSuggestions();
    }

    private void ScheduleRefreshTagSuggestions()
    {
        if (_tagSuggestionRefreshPending)
        {
            return;
        }

        _tagSuggestionRefreshPending = true;
        CoroutineUtils.Run(async () =>
        {
            await Task.Delay(TAG_SUGGESTION_REFRESH_DELAY);
            _tagSuggestionRefreshPending = false;
            await RefreshTagSuggestions();
        });
    }

    private async Task RefreshTagSuggestions()
    {
        int refreshId = ++_tagSuggestionRefreshId;

        Dictionary<string, HashSet<string>> existingTags = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, List<string>> pair in ParseTagString(_tags))
        {
            if (!existingTags.TryGetValue(pair.Key, out HashSet<string>? tags))
            {
                tags = new(StringComparer.OrdinalIgnoreCase);
                existingTags[pair.Key] = tags;
            }

            foreach (string tag in pair.Value)
            {
                tags.Add(tag);
            }
        }

        List<TagViewModel> newSuggestions = [];
        await foreach (TagHistoryEntry entry in TagHistoryModel.Instance.Search(string.Empty, string.Empty))
        {
            if (refreshId != _tagSuggestionRefreshId)
            {
                return;
            }

            if (newSuggestions.Count >= MAX_TAG_SUGGESTIONS)
            {
                break;
            }

            if (existingTags.TryGetValue(entry.Category, out HashSet<string>? tags) && tags.Contains(entry.Tag))
            {
                continue;
            }

            string category = entry.Category;
            string tag = entry.Tag;
            TagViewModel suggestion = new()
            {
                Tag = $"{category}.{tag}",
            };
            suggestion.OnClicked = () => InsertTagSuggestion(category, tag);
            newSuggestions.Add(suggestion);
        }

        if (refreshId != _tagSuggestionRefreshId)
        {
            return;
        }

        DiffUtils.UpdateCollection(TagSuggestions, newSuggestions, (a, b) => string.Equals(a.Tag, b.Tag, StringComparison.OrdinalIgnoreCase), (a, b) =>
        {
            a.Tag = b.Tag;
            a.OnClicked = b.OnClicked;
        });
    }

    private static Dictionary<string, HashSet<string>> MergeTags(Dictionary<string, HashSet<string>> comicTags,
        Dictionary<string, HashSet<string>> oldTags, List<KeyValuePair<string, List<string>>> newTags, bool diffMode)
    {
        if (!diffMode)
        {
            Dictionary<string, HashSet<string>> result = [];
            foreach (KeyValuePair<string, List<string>> pair in newTags)
            {
                if (!result.TryGetValue(pair.Key, out HashSet<string>? tags))
                {
                    tags = [];
                    result[pair.Key] = tags;
                }
                foreach (string tag in pair.Value)
                {
                    tags.Add(tag);
                }
            }
            return result;
        }

        HashSet<string> oldKeys = [.. oldTags.Keys];
        HashSet<string> newKeys = [.. newTags.Select(x => x.Key)];
        {
            HashSet<string> removedKeys = [.. oldKeys];
            removedKeys.ExceptWith(newKeys);
            foreach (string key in removedKeys)
            {
                comicTags.Remove(key);
            }
        }
        {
            HashSet<string> addedKeys = [.. newKeys];
            addedKeys.ExceptWith(oldKeys);
            foreach (string key in addedKeys)
            {
                if (!comicTags.TryGetValue(key, out HashSet<string>? tags))
                {
                    tags = [];
                    comicTags[key] = tags;
                }
                foreach (KeyValuePair<string, List<string>> pair in newTags)
                {
                    if (pair.Key == key)
                    {
                        foreach (string tag in pair.Value)
                        {
                            tags.Add(tag);
                        }
                    }
                }
            }
        }
        {
            HashSet<string> existingKeys = [.. oldKeys];
            existingKeys.IntersectWith(newKeys);
            foreach (string key in existingKeys)
            {
                if (!comicTags.TryGetValue(key, out HashSet<string>? tags))
                {
                    continue;
                }
                HashSet<string> oldValues = [.. oldTags[key]];
                HashSet<string> newValues = [];
                foreach (KeyValuePair<string, List<string>> pair in newTags)
                {
                    if (pair.Key == key)
                    {
                        foreach (string tag in pair.Value)
                        {
                            newValues.Add(tag);
                        }
                    }
                }
                {
                    HashSet<string> removedValues = [.. oldValues];
                    removedValues.ExceptWith(newValues);
                    foreach (string tag in removedValues)
                    {
                        tags.Remove(tag);
                    }
                }
                {
                    HashSet<string> addedValues = [.. newValues];
                    addedValues.ExceptWith(oldValues);
                    foreach (string tag in addedValues)
                    {
                        tags.Add(tag);
                    }
                }
            }
        }
        return comicTags;
    }

    private static List<KeyValuePair<string, List<string>>> ParseTagString(string text)
    {
        List<KeyValuePair<string, List<string>>> result = [];
        string[] properties = text.Split("\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (string property in properties)
        {
            ParsePropertyResult? parseResult = ParseProperty(property);
            if (parseResult == null)
            {
                continue;
            }
            result.Add(new(parseResult.Name, parseResult.Tags));
        }
        return result;
    }

    private static ParsePropertyResult? ParseProperty(string src)
    {
        string[] pieces = src.Split(LocalizationUtils.Colons, 2);
        if (pieces.Length != 2)
        {
            return null;
        }

        string? name = ParseTag(pieces[0]);
        if (name is null)
        {
            return null;
        }

        ParsePropertyResult result = new(name);
        List<string> tags = [.. pieces[1].Split(LocalizationUtils.Commas, StringSplitOptions.RemoveEmptyEntries)];
        foreach (string tag in tags)
        {
            string? item = ParseTag(tag);
            if (item is null)
            {
                continue;
            }
            result.Tags.Add(item);
        }

        return result;
    }

    private static string? ParseTag(string text)
    {
        text = text.Trim();
        return text.Length == 0 ? null : text;
    }

    #endregion

    #region Links

    private void InitializeLinks()
    {
        List<TagLinkModel.LinkModel> commonLinks = [];
        for (int i = 0; i < _comics.Count; i++)
        {
            ComicModel comic = _comics[i];
            string? linkJson = comic.GetExt(ComicExt.LINKS);
            var linkModel = TagLinkModel.Parse(linkJson);
            List<TagLinkModel.LinkModel> comicLinks = [];
            if (linkModel is not null)
            {
                comicLinks.AddRange(linkModel.Links);
            }

            if (i == 0)
            {
                commonLinks = comicLinks;
            }
            else
            {
                for (int j = commonLinks.Count - 1; j >= 0; j--)
                {
                    TagLinkModel.LinkModel link = commonLinks[j];
                    bool found = false;
                    for (int k = 0; k < comicLinks.Count; k++)
                    {
                        TagLinkModel.LinkModel comicLink = comicLinks[k];
                        if (link.Name == comicLink.Name && link.Link == comicLink.Link)
                        {
                            found = true;
                            comicLinks.RemoveAt(k);
                            break;
                        }
                    }

                    if (!found)
                    {
                        commonLinks.RemoveAt(j);
                    }
                }

                if (commonLinks.Count == 0)
                {
                    break;
                }
            }
        }

        _commonLinks = commonLinks;

        foreach (TagLinkModel.LinkModel link in commonLinks)
        {
            Links.Add(new()
            {
                IsPlaceholder = false,
                Name = link.Name,
                Link = link.Link,
            });
        }

        Links.Add(new()
        {
            IsPlaceholder = true,
        });
    }

    private static void MergeLinks(ComicModel comic, List<TagLinkModel.LinkModel> addedLinks, List<TagLinkModel.LinkModel> removedLinks)
    {
        string? linkJson = comic.GetExt(ComicExt.LINKS);
        var linkModel = TagLinkModel.Parse(linkJson);
        List<TagLinkModel.LinkModel> comicLinks = [];
        if (linkModel is not null)
        {
            comicLinks.AddRange(linkModel.Links);
        }

        foreach (TagLinkModel.LinkModel link in removedLinks)
        {
            for (int i = comicLinks.Count - 1; i >= 0; i--)
            {
                TagLinkModel.LinkModel comicLink = comicLinks[i];
                if (link.Name == comicLink.Name && link.Link == comicLink.Link)
                {
                    comicLinks.RemoveAt(i);
                    break;
                }
            }
        }

        foreach (TagLinkModel.LinkModel link in addedLinks)
        {
            bool found = false;
            foreach (TagLinkModel.LinkModel comicLink in comicLinks)
            {
                if (link.Name == comicLink.Name && link.Link == comicLink.Link)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                comicLinks.Add(link);
            }
        }

        var newLinkModel = new TagLinkModel()
        {
            Links = comicLinks,
        };
        string newLinkJson = newLinkModel.Serialize();
        if (newLinkJson != linkJson)
        {
            comic.SetExt(ComicExt.LINKS, newLinkJson);
        }
    }

    #endregion

    #region Images

    private void InitializeImages()
    {
        CoverImageUri = ParseImageUri(ComicExt.COVER_IMAGE);
        BackgroundImageUri = ParseImageUri(ComicExt.BACKGROUND_IMAGE);
    }

    private ResourceUri? ParseImageUri(string extKey)
    {
        string commonValue = ExtractCommonValue((comic) => comic.GetExt(extKey) ?? string.Empty, string.Empty);
        bool divergent = _comics.Any((comic) => (comic.GetExt(extKey) ?? string.Empty) != commonValue);
        if (divergent || !ResourceUri.TryParse(commonValue, out ResourceUri? value))
        {
            return null;
        }

        return value;
    }

    private static async Task ApplyImageChange(ComicModel comic, string extKey, string? pendingFilePath)
    {
        string? oldUri = comic.GetExt(extKey);
        if (ResourceUri.TryParse(oldUri, out ResourceUri? resourceUri))
        {
            await resourceUri.Release();
        }

        if (pendingFilePath is null)
        {
            comic.SetExt(extKey, null);
            return;
        }

        string resourceId = comic.GetExt(ComicExt.RESOURCE_UUID) ?? string.Empty;
        if (string.IsNullOrEmpty(resourceId))
        {
            resourceId = ResourceManager.Acquire();
        }

        string? fileName = await ResourceManager.ImportFile(resourceId, pendingFilePath);
        if (fileName is null)
        {
            return;
        }

        comic.SetExt(ComicExt.RESOURCE_UUID, resourceId);
        comic.SetExt(extKey, ResourceUri.CreateResourceFile(resourceId, fileName).ToString());
    }

    #endregion

    #region Misc

    private string GetTitle()
    {
        if (!IsCollectionOnlyMode)
        {
            return StringResourceProvider.Instance.ComicInfo;
        }

        if (IsCreationMode)
        {
            return StringResourceProvider.Instance.NewCollection;
        }

        return StringResourceProvider.Instance.CollectionInformation;
    }

    private T ExtractCommonValue<T>(Func<ComicModel, T> extractor, T defaultValue)
    {
        T lastValue = defaultValue;
        for (int i = 0; i < _comics.Count; i++)
        {
            ComicModel comic = _comics[i];
            if (i == 0)
            {
                lastValue = extractor(comic);
            }
            else if (!EqualityComparer<T>.Default.Equals(lastValue, extractor(comic)))
            {
                lastValue = defaultValue;
                break;
            }
        }

        return lastValue;
    }

    private void UpdateReleaseDateFormatTexts()
    {
        DateTime date = _releaseDate?.DateTime ?? DateTime.UnixEpoch;
        foreach (ReleaseDateFormatOptionViewModel option in ReleaseDateFormatOptions)
        {
            option.Text = option.Format == ReleaseDateFormatEnum.Default
                ? StringResourceProvider.Instance.Default
                : ReleaseDateFormatEnumExt.Format(date, option.Format);
        }
    }

    private static string ToStandardString(string text)
    {
        return text.Trim().Replace('\r', '\n');
    }

    private class ParsePropertyResult(string name)
    {
        public string Name = name;
        public List<string> Tags = [];
    };

    #endregion
}
