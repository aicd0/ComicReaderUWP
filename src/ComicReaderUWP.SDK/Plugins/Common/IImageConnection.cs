// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace ComicReaderUWP.SDK.Plugins.Common;

public interface IImageConnection : IDisposable
{
    string? Fingerprint { get; }

    Task<Stream?> OpenImageStream();
}
