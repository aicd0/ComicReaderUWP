// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;

using ComicReaderUWP.Common.BaseUI;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Models.Comic;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.Views.Dialogs.EditDefaultLinks;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ComicReaderUWP.Views.Pages.Settings;

internal sealed partial class GeneralSettingsView : BaseUserControl
{
    public GeneralSettingsViewModel ViewModel { get; } = new();

    public GeneralSettingsView()
    {
        InitializeComponent();
    }

    public void Initialize(SettingsSharedViewModel shared)
    {
        ViewModel.Initialize(shared);
    }

    private void CloseLastTabBehaviorBehaviorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        int index = ((ComboBox)sender).SelectedIndex;
        List<GeneralSettingsViewModel.CloseLastTabBehaviorEntry> behaviors = ViewModel.CloseLastTabBehaviors;
        if (index < 0 || index >= behaviors.Count)
        {
            return;
        }

        AppSettingsModel.CloseLastTabBehaviorEnum behavior = behaviors[index].Behavior;
        if (AppSettingsModel.CloseLastTabBehavior != behavior)
        {
            AppSettingsModel.CloseLastTabBehavior = behavior;
        }
    }

    private void OpenComicDefaultBehaviorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        int index = ((ComboBox)sender).SelectedIndex;
        List<GeneralSettingsViewModel.OpenItemBehaviorEntry> behaviors = ViewModel.OpenComicDefaultBehaviors;
        if (index < 0 || index >= behaviors.Count)
        {
            return;
        }

        AppSettingsModel.OpenItemBehaviorEnum behavior = behaviors[index].Behavior;
        if (AppSettingsModel.OpenComicDefaultBehavior != behavior)
        {
            AppSettingsModel.OpenComicDefaultBehavior = behavior;
        }
    }

    private void OpenCollectionDefaultBehaviorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        int index = ((ComboBox)sender).SelectedIndex;
        List<GeneralSettingsViewModel.OpenItemBehaviorEntry> behaviors = ViewModel.OpenCollectionDefaultBehaviors;
        if (index < 0 || index >= behaviors.Count)
        {
            return;
        }

        AppSettingsModel.OpenItemBehaviorEnum behavior = behaviors[index].Behavior;
        if (AppSettingsModel.OpenCollectionDefaultBehavior != behavior)
        {
            AppSettingsModel.OpenCollectionDefaultBehavior = behavior;
        }
    }

    private void DefaultReleaseDateFormatComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        int index = ((ComboBox)sender).SelectedIndex;
        List<GeneralSettingsViewModel.ReleaseDateFormatEntry> formats = ViewModel.DefaultReleaseDateFormats;
        if (index < 0 || index >= formats.Count)
        {
            return;
        }

        ReleaseDateFormatEnum format = formats[index].Format;
        if (AppSettingsModel.DefaultReleaseDateFormat != format)
        {
            AppSettingsModel.DefaultReleaseDateFormat = format;
        }
    }

    private void EditDefaultLinksButton_Click(object sender, RoutedEventArgs e)
    {
        CoroutineUtils.Run(async () =>
        {
            var dialog = new EditDefaultLinksDialog();
            await dialog.ShowAsync(ViewModel.Shared.WindowId);
        });
    }

    private void SaveBrowsingHistoryCheckBox_Click(object sender, RoutedEventArgs e)
    {
        bool? isChecked = ((CheckBox)sender).IsChecked;
        if (isChecked.HasValue)
        {
            AppSettingsModel.SaveBrowsingHistory = isChecked.Value;
        }
    }

    private void EnableCompressedFileCacheCheckBox_Click(object sender, RoutedEventArgs e)
    {
        bool? isChecked = ((CheckBox)sender).IsChecked;
        if (isChecked.HasValue)
        {
            AppSettingsModel.EnableCompressedFileCache = isChecked.Value;
        }
    }

    private void ImageMemoryCacheCapacityNumberBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (double.IsNaN(args.NewValue))
        {
            return;
        }

        int value = Math.Clamp((int)args.NewValue, 0, 4096);
        ViewModel.SetImageMemoryCacheCapacity(value);
    }

    private void ClearAllHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        CoroutineUtils.Run(() => ComicHistoryItemModel.ClearAsync());
        ViewModel.IsClearHistoryEnabled = false;
    }
}
