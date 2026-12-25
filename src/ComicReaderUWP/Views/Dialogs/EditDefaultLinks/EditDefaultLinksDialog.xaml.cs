// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.Common.BaseUI;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Core.Common.Utils;

using Microsoft.UI.Xaml;

namespace ComicReaderUWP.Views.Dialogs.EditDefaultLinks;

internal sealed partial class EditDefaultLinksDialog : BaseContentDialog
{
    public EditDefaultLinksDialogViewModel ViewModel { get; } = new();

    public EditDefaultLinksDialog()
    {
        InitializeComponent();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.Save();
        Hide();
    }

    private void LinksTipButton_Click(object sender, RoutedEventArgs e)
    {
        CoroutineUtils.Run(() => ThirdPartyLauncher.OpenDocument("LinkExpression.html"));
    }
}
