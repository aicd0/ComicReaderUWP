// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.ComponentModel;

using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.Data.Models.TagInfo;

namespace ComicReaderUWP.Views.Dialogs.EditTag;

internal partial class EditTagDialogViewModel : INotifyPropertyChanged
{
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

    private string _tagCategoryName = string.Empty;
    public string TagCategoryName
    {
        get => _tagCategoryName;
        set
        {
            _tagCategoryName = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TagCategoryName)));
        }
    }

    private string _tagName = string.Empty;
    public string TagName
    {
        get => _tagName;
        set
        {
            _tagName = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TagName)));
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

    private bool _saveEnabled = false;
    public bool SaveEnabled
    {
        get => _saveEnabled;
        set
        {
            _saveEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SaveEnabled)));
        }
    }

    private bool _overwriteWarning = false;
    public bool OverwriteWarning
    {
        get => _overwriteWarning;
        set
        {
            _overwriteWarning = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OverwriteWarning)));
        }
    }

    private LinksModel _links = new();
    public LinksModel Links
    {
        get => _links;
        set
        {
            _links = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Links)));
        }
    }

    private string _oldTagCategoryName = string.Empty;
    private string _oldTagName = string.Empty;
    private bool _isNameValid = false;
    private TagInfoModel? _tagInfoModel;

    private bool IsSameTag =>
        _tagCategoryName == _oldTagCategoryName && _tagName == _oldTagName;

    public void Initialize(string tagCategory, string tag)
    {
        _oldTagCategoryName = tagCategory;
        _oldTagName = tag;
        Title = tag;
        TagCategoryName = tagCategory;
        TagName = tag;
        UpdateSaveButtonStates();

        CoroutineUtils.Run(async () =>
        {
            TagInfoModel tagInfoModel = await TagInfoModel.GetOrCreate(tagCategory, tag);
            _tagInfoModel = tagInfoModel;

            Description = tagInfoModel.GetExt(TagInfoExt.DESCRIPTION) ?? string.Empty;
            UpdateLinks(tagInfoModel.GetExt(TagInfoExt.LINKS) ?? string.Empty);
        });
    }

    public void UpdateTagCategoryName(string name)
    {
        name = name.Trim();
        if (name == _tagCategoryName)
        {
            return;
        }

        _tagCategoryName = name;
        UpdateSaveButtonStates();
    }

    public void UpdateTagName(string name)
    {
        name = name.Trim();
        if (name == _tagName)
        {
            return;
        }

        _tagName = name;
        UpdateSaveButtonStates();
    }

    public void UpdateDescription(string description)
    {
        _description = description;
    }

    public void Save()
    {
        if (!_isNameValid)
        {
            return;
        }

        CoroutineUtils.Run(() => BusyStateManager.WithBusyState(async () =>
        {
            if (!IsSameTag)
            {
                await TagInfoModel.Rename(_oldTagCategoryName, _oldTagName, _tagCategoryName, _tagName);
            }

            if (_tagInfoModel != null)
            {
                _tagInfoModel.SetExt(TagInfoExt.DESCRIPTION, _description);
                _tagInfoModel.SetExt(TagInfoExt.LINKS, Links.Serialize());
                await _tagInfoModel.FlushExt();
            }
        }));
    }

    private void UpdateSaveButtonStates()
    {
        _isNameValid = !string.IsNullOrEmpty(_tagCategoryName) && !string.IsNullOrEmpty(_tagName);
        SaveEnabled = _isNameValid;

        CoroutineUtils.Run(async () =>
        {
            OverwriteWarning = !IsSameTag && await TagInfoModel.Get(_tagCategoryName, _tagName) != null;
        });
    }

    private void UpdateLinks(string json)
    {
        Links = LinksModel.Parse(json);
    }
}
