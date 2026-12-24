// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.ObjectModel;
using System.ComponentModel;

using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.ViewModels;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ComicReaderUWP.UserControls.Misc;

internal sealed partial class EditLinksView : UserControl
{
    public static readonly DependencyProperty LinksProperty = DependencyProperty.Register(
        nameof(Links),
        typeof(LinksModel),
        typeof(EditLinksView),
        new PropertyMetadata(null, OnLinksChanged));

    public LinksModel? Links
    {
        get => (LinksModel?)GetValue(LinksProperty);
        set => SetValue(LinksProperty, value);
    }

    private ObservableCollection<LinkItemViewModel> Items { get; } = [];

    public EditLinksView()
    {
        InitializeComponent();
    }

    private static void OnLinksChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((EditLinksView)d).LoadLinks((LinksModel?)e.NewValue);
    }

    private void LoadLinks(LinksModel? links)
    {
        foreach (LinkItemViewModel item in Items)
        {
            item.PropertyChanged -= Item_PropertyChanged;
        }

        Items.Clear();

        if (links != null)
        {
            foreach (LinksModel.LinkModel link in links.Links)
            {
                var item = new LinkItemViewModel
                {
                    IsPlaceholder = false,
                    Name = link.Name,
                    Link = link.Link,
                };
                item.PropertyChanged += Item_PropertyChanged;
                Items.Add(item);
            }
        }

        Items.Add(new()
        {
            IsPlaceholder = true,
        });
    }

    private void UpdateModel()
    {
        LinksModel? links = Links;
        if (links == null)
        {
            return;
        }

        links.Links.Clear();
        foreach (LinkItemViewModel item in Items)
        {
            if (item.IsPlaceholder || string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Link))
            {
                continue;
            }

            links.Links.Add(new()
            {
                Name = item.Name,
                Link = item.Link,
            });
        }
    }

    private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateModel();
    }

    private void RemoveLinkButton_Click(object sender, RoutedEventArgs e)
    {
        var item = (LinkItemViewModel)((Button)sender).DataContext;
        RemoveLink(item);
    }

    private void AddLinkButton_Click(object sender, RoutedEventArgs e)
    {
        AddLink();
    }

    private void AddLink()
    {
        int index = Items.Count;
        if (index > 0 && Items[index - 1].IsPlaceholder)
        {
            index--;
        }

        var item = new LinkItemViewModel
        {
            IsPlaceholder = false,
            Name = string.Empty,
            Link = string.Empty,
        };
        item.PropertyChanged += Item_PropertyChanged;
        Items.Insert(index, item);
    }

    private void RemoveLink(LinkItemViewModel item)
    {
        item.PropertyChanged -= Item_PropertyChanged;
        Items.Remove(item);
        UpdateModel();
    }
}
