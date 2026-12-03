// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.SDK.Plugins.Common;

namespace ComicReaderUWP.SDK.Plugins.Comic;

public interface IComicConnection : IDisposable
{
    int ImageCount { get; }

    string GetImageName(int index);

    IImageSource? GetImage(int index);
}
