// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Archive;
using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Core.Common.DebugTools;
using ComicReaderUWP.Core.Common.ErrorHandling;
using ComicReaderUWP.Core.Common.Threading;
using ComicReaderUWP.Core.Imaging;
using ComicReaderUWP.Data.Tables;

namespace ComicReaderUWP.Data.Models.Comic;

internal partial class ArchiveComicHandle : ComicHandle
{
    private const string TAG = nameof(ArchiveComicHandle);

    public static ComicHandle FromExternal(string path)
    {
        return new ArchiveComicHandle()
        {
            Location = path,
            Title1 = Path.GetFileNameWithoutExtension(path),
        };
    }

    public override bool IsEditable => !IsExternal;

    public override string FileSystemPath => ArchiveManager.SplitPath(Location).Item1;

    protected override ComicType Type => ComicType.Archive;

    public override IReadOnlyList<string> GetFolderViewPath()
    {
        string[] pieces = Location.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (pieces.Length == 0)
        {
            return pieces;
        }

        return pieces[..^1];
    }

    public override async Task<OperationResult<BaseComicConnection>> OpenComicConnection()
    {
        IReadOnlyList<string> entries = await ReloadImages();
        if (entries.Count == 0)
        {
            return OperationResultExt<BaseComicConnection>.Failure(TAG, $"No images found at '{Location}'.");
        }

        string archivePath = ArchiveManager.SplitPath(Location).Item1;
        return OperationResultExt<BaseComicConnection>.Success(new ArchiveComicConnection(archivePath, entries));
    }

    private async Task<IReadOnlyList<string>> ReloadImages()
    {
        var entries = new List<string>();

        if (IsExternal)
        {
            string basePath = ArchiveManager.SplitPath(Location).Item1 + ArchiveManager.ARCHIVE_SEP;
            await TaskDispatcher.DefaultThreadPool.Submit(() =>
            {
                foreach (ComicScanner.ItemInfo itemInfo in ComicScanner.Search(Location, ComicScanner.PathType.Archive))
                {
                    if (itemInfo.Type != ComicScanner.ItemType.File)
                    {
                        continue;
                    }

                    if (itemInfo.Path.Length <= basePath.Length)
                    {
                        Logger.F(TAG, $"Full path '{itemInfo.Path}' is shorter than base path '{basePath}'");
                        continue;
                    }

                    string filename = StringUtils.ItemNameFromPath(itemInfo.Path);
                    string extension = StringUtils.ExtensionFromFilename(filename);
                    if (AppInfoProvider.IsSupportedImageExtension(extension))
                    {
                        entries.Add(itemInfo.Path[basePath.Length..]);
                    }
                }
            });
        }
        else
        {
            (string archivePath, string subPath) = ArchiveManager.SplitPath(Location);
            IEnumerable<string> subFiles = [];

            await TaskDispatcher.DefaultThreadPool.Submit(() =>
            {
                try
                {
                    subFiles = ArchiveManager.ListFileEntries(archivePath, subPath);
                }
                catch (ArchiveIOException)
                {
                }
            });

            foreach (string subFile in subFiles)
            {
                string extension = StringUtils.ExtensionFromFilename(subFile);
                if (!AppInfoProvider.IsSupportedImageExtension(extension))
                {
                    continue;
                }

                if (subPath.Length == 0)
                {
                    entries.Add(subFile);
                }
                else
                {
                    entries.Add(subPath + "\\" + subFile);
                }
            }
        }

        return (string[])[.. entries.OrderBy(x => StringUtils.SmartFileNameKeySelector(x), StringUtils.SmartFileNameComparer)];
    }

    private partial class ArchiveComicConnection(string archivePath, IReadOnlyList<string> entries) : BaseComicConnection
    {
        private readonly string _archivePath = archivePath;
        private readonly IReadOnlyList<string> _entries = entries;

        public override int ImageCount => _entries.Count;

        public override string GetImageName(int index)
        {
            if (index < 0 || index >= _entries.Count)
            {
                Logger.F(TAG, "GetImageName");
                return string.Empty;
            }

            string path = _entries[index];
            int spliterIndex = path.IndexOf('\\');

            if (spliterIndex < 0)
            {
                return path;
            }
            else
            {
                return path[(spliterIndex + 1)..];
            }
        }

        public override IImageSource? GetImage(int index)
        {
            if (index < 0 || index >= _entries.Count)
            {
                return null;
            }

            return new ImageSource(this, index);
        }

        private sealed partial class ImageSource(ArchiveComicConnection owner, int index) : IImageSource
        {
            public string Uri => owner._archivePath + ArchiveManager.ARCHIVE_SEP + owner._entries[index];

            public ImageLoaderSchedulerGroup PreferredSchedulerGroup => ImageLoaderSchedulerGroup.FromPath(Uri);

            public ImageCacheValidationMode CacheValidationMode => ImageCacheValidationMode.Synchronized;

            public Task<IImageConnection?> Open()
            {
                IDisposable? lease = owner.Ref();
                if (lease is null)
                {
                    return Task.FromResult<IImageConnection?>(null);
                }

                return Task.FromResult<IImageConnection?>(new ImageConnection(owner, index, Uri, lease));
            }

            private sealed partial class ImageConnection(ArchiveComicConnection owner, int index, string cacheKey, IDisposable lease) : IImageConnection
            {
                public string Path => string.Empty;

                public string CacheKey => cacheKey;

                public string? Fingerprint => owner.GetFileSignature(owner._archivePath);

                public bool IsVector => false;

                public Task<Stream?> OpenImageStream()
                {
                    string path = owner._entries[index];

                    try
                    {
                        return Task.FromResult<Stream?>(ArchiveManager.OpenEntry(owner._archivePath, path));
                    }
                    catch (ArchiveIOException)
                    {
                        Logger.I(TAG, $"Failed to access entry :{path}");
                    }

                    return Task.FromResult<Stream?>(null);
                }

                public IVectorImageService? OpenVectorService()
                {
                    return null;
                }

                public void Dispose()
                {
                    lease.Dispose();
                }
            }
        }
    }
}
