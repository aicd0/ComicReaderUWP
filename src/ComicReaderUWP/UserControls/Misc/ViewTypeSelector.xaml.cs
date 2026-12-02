// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;

using ComicReaderUWP.Common.BaseUI;
using ComicReaderUWP.Common.Localization;
using ComicReaderUWP.Data.Models.Misc;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace ComicReaderUWP.UserControls.Misc;

internal sealed partial class ViewTypeSelector : BaseUserControl
{
    public delegate void ViewTypeChangedEventHandler(ViewTypeEnum viewType);
    public event ViewTypeChangedEventHandler? ViewTypeChanged;

    private static readonly List<ViewTypeEnum> _viewTypes = [
        ViewTypeEnum.Large,
        ViewTypeEnum.Medium,
    ];

    public ViewTypeEnum SelectedViewType
    {
        get => (ViewTypeEnum)GetValue(SelectedViewTypeProperty);
        set => SetValue(SelectedViewTypeProperty, value);
    }

    public static readonly DependencyProperty SelectedViewTypeProperty = DependencyProperty.Register(
        nameof(SelectedViewType),
        typeof(ViewTypeEnum),
        typeof(ViewTypeSelector),
        new PropertyMetadata(ViewTypeEnum.Medium));

    public ViewTypeSelector()
    {
        InitializeComponent();

        var flyout = new MenuFlyout
        {
            Placement = FlyoutPlacementMode.BottomEdgeAlignedRight,
        };
        flyout.Opening += (sender, args) => RebuildItems(flyout);
        MainButton.Flyout = flyout;
    }

    private void RebuildItems(MenuFlyout flyout)
    {
        flyout.Items.Clear();
        foreach (ViewTypeEnum viewType in _viewTypes)
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = ViewTypeToDisplayName(viewType),
                IsChecked = viewType == SelectedViewType,
            };
            ViewTypeEnum selected = viewType;
            item.Click += (sender, args) => ViewTypeChanged?.Invoke(selected);
            flyout.Items.Add(item);
        }
    }

    private static string ViewTypeToDisplayName(ViewTypeEnum viewType)
    {
        return viewType switch
        {
            ViewTypeEnum.Large => StringResourceProvider.Instance.ViewTypeLarge,
            ViewTypeEnum.Medium => StringResourceProvider.Instance.ViewTypeMedium,
            _ => "Unknown"
        };
    }
}
