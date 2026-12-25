// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.Data.Models.Misc;

namespace ComicReaderUWP.Views.Dialogs.EditDefaultLinks;

internal partial class EditDefaultLinksDialogViewModel
{
    public LinksModel Links { get; }

    public EditDefaultLinksDialogViewModel()
    {
        Links = LinksModel.FromJsonModel(AppSettingsModel.DefaultLinks.ToJsonModel());
    }

    public void Save()
    {
        AppSettingsModel.DefaultLinks = Links;
    }
}
