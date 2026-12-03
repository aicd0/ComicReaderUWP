// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.IO;
using System.Threading.Tasks;

using ComicReaderUWP.Core.Imaging;

namespace ComicReaderUWP.Data.Models.Comic;

internal sealed partial class PluginImageSource(IImageSource source) : SDK.Plugins.Common.IImageSource
{
    public async Task<SDK.Plugins.Common.IImageConnection?> Open()
    {
        IImageConnection? image = await source.Open();
        return image is null ? null : new PluginImageConnection(image);
    }

    private sealed partial class PluginImageConnection(IImageConnection image) : SDK.Plugins.Common.IImageConnection
    {
        public string? Fingerprint => image.Fingerprint;

        public Task<Stream?> OpenImageStream()
        {
            return image.OpenImageStream();
        }

        public void Dispose()
        {
            image.Dispose();
        }
    }
}
