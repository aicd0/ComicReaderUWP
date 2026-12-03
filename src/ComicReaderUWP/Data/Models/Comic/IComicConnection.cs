// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;

using ComicReaderUWP.Core.Imaging;

namespace ComicReaderUWP.Data.Models.Comic;

internal interface IComicConnection : IDisposable
{
    int ImageCount { get; }

    string GetImageName(int index);

    IImageSource? GetImage(int index);
}
