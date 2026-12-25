// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.ComponentModel;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Core.Database.SqlHelpers;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.Data.Models.TagInfo;
using ComicReaderUWP.Data.Tables;

namespace ComicReaderUWP.Views.Dialogs.EditTagCategory;

internal partial class EditTagCateogoryDialogViewModel : INotifyPropertyChanged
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

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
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

    private string _oldName = string.Empty;
    private bool _isNameValid = false;
    private TagCategoryInfoModel? _tagCategoryInfoModel;

    private bool IsSameCategory =>
        _oldName == _name;

    public void Initialize(string tagCategory)
    {
        _oldName = tagCategory;
        Title = tagCategory;
        Name = tagCategory;
        UpdateSaveButtonStates();

        CoroutineUtils.Run(async () =>
        {
            TagCategoryInfoModel tagCategoryInfoModel = await TagCategoryInfoModel.GetOrCreate(tagCategory);
            _tagCategoryInfoModel = tagCategoryInfoModel;

            UpdateLinks(tagCategoryInfoModel.GetExt(TagCategoryInfoExt.LINKS) ?? string.Empty);
        });
    }

    public void UpdateName(string name)
    {
        name = name.Trim();
        if (name == _name)
        {
            return;
        }

        _name = name;
        UpdateSaveButtonStates();
    }

    public void Save()
    {
        if (!_isNameValid)
        {
            return;
        }

        CoroutineUtils.Run(() => BusyStateManager.WithBusyState(async () =>
        {
            if (!IsSameCategory)
            {
                await TagCategoryInfoModel.Rename(_oldName, _name);
            }

            if (_tagCategoryInfoModel != null)
            {
                _tagCategoryInfoModel.SetExt(TagCategoryInfoExt.LINKS, Links.Serialize());
                await _tagCategoryInfoModel.FlushExt();
            }
        }));
    }

    private void UpdateSaveButtonStates()
    {
        _isNameValid = !string.IsNullOrEmpty(_name);
        SaveEnabled = _isNameValid;

        CoroutineUtils.Run(async () =>
        {
            OverwriteWarning = !IsSameCategory && await MayOverwriteExistingEntries(_name);
        });
    }

    private async Task<bool> MayOverwriteExistingEntries(string tagCategory)
    {
        return await TagInfoDatabase.Enqueue(() =>
        {
            SelectCommand command = SelectCommand.Create(TagInfoTable.Instance)
                .AppendCondition(TagInfoTable.ColumnTagCategory, tagCategory);
            command.PutQueryString(TagInfoTable.ColumnName);
            using SelectCommand.IReader reader = command.Execute();
            while (reader.Read())
            {
                return true;
            }

            return false;
        });
    }

    private void UpdateLinks(string json)
    {
        Links = LinksModel.Parse(json);
    }
}
