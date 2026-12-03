// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Core.Common.DebugTools;
using ComicReaderUWP.Core.Common.ErrorHandling;
using ComicReaderUWP.Core.Common.Threading;
using ComicReaderUWP.Core.Database.SqlHelpers;
using ComicReaderUWP.Core.Imaging;
using ComicReaderUWP.Data.Tables;

namespace ComicReaderUWP.Data.Models.Comic;

internal partial class FolderComicHandle : ComicHandle
{
    private const string TAG = nameof(FolderComicHandle);

    public static ComicHandle FromExternal(string directory)
    {
        return new FolderComicHandle()
        {
            Location = directory,
            Title1 = Path.GetFileName(directory),
        };
    }

    public override bool IsEditable => !IsExternal;

    protected override ComicType Type => ComicType.Folder;

    public override IReadOnlyList<string> GetFolderViewPath()
    {
        string[] pieces = Location.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (pieces.Length == 0)
        {
            return pieces;
        }

        return pieces[..^1];
    }

    protected override Task<bool> MoveToLocationInternal(string newLocation)
    {
        return TaskDispatcher.LongRunningThreadPool.SubmitAsync(async () =>
        {
            string sourceDir = Location;
            string targetDir = newLocation;
            if (string.IsNullOrWhiteSpace(sourceDir) || string.IsNullOrWhiteSpace(targetDir))
            {
                return false;
            }

            if (!Directory.Exists(sourceDir))
            {
                return false;
            }

            if (Directory.Exists(targetDir) || File.Exists(targetDir))
            {
                return false;
            }

            List<long> affectingComicIds = [];
            await Enqueue(() =>
            {
                SelectCommand command = SelectCommand.Create(ComicTable.Instance)
                    .AppendCondition(new LikeCondition(ComicTable.ColumnLocation, sourceDir + "%"))
                    .AppendCondition(CreateComicOnlyCondition());
                IReaderToken<long> comicIdToken = command.PutQueryInt64(ComicTable.ColumnId);
                using SelectCommand.IReader reader = command.Execute();
                while (reader.Read())
                {
                    affectingComicIds.Add(comicIdToken.GetValue());
                }

                return true;
            });

            List<ComicModel> affectingComics = await ComicModel.BatchFromId(affectingComicIds);

            string? targetParent = Path.GetDirectoryName(targetDir);
            if (!string.IsNullOrEmpty(targetParent) && !Directory.Exists(targetParent))
            {
                try
                {
                    Directory.CreateDirectory(targetParent);
                }
                catch (Exception ex)
                {
                    Logger.E($"Unable to create target parent directory '{targetParent}'", ex);
                    return false;
                }
            }

            try
            {
                Directory.Move(sourceDir, targetDir);
            }
            catch (Exception ex)
            {
                Logger.E($"Unable to move directory", ex);
                return false;
            }

            foreach (ComicModel comic in affectingComics)
            {
                string comicFolder = comic.Location;
                if (string.IsNullOrWhiteSpace(comicFolder))
                {
                    continue;
                }

                if (!StringUtils.FolderContain(sourceDir, comic.Location))
                {
                    continue;
                }

                string relativePath = Path.GetRelativePath(sourceDir, comic.Location);
                string newComicPath = relativePath == "." ? targetDir : Path.Combine(targetDir, relativePath);
                await comic.SetLocation(newComicPath);
            }

            return true;
        });
    }

    public override async Task<OperationResult<BaseComicConnection>> OpenComicConnection()
    {
        OperationResult<IReadOnlyList<string>> imageFilesErr = await ReloadImages();
        if (!imageFilesErr.IsSuccessful)
        {
            return OperationResultExt<BaseComicConnection>.Failure(imageFilesErr);
        }

        IReadOnlyList<string> imageFiles = imageFilesErr.Result;
        if (imageFiles.Count == 0)
        {
            return OperationResultExt<BaseComicConnection>.Failure(TAG, $"No images found at '{Location}'.");
        }

        return OperationResultExt<BaseComicConnection>.Success(new FolderComicConnection(imageFiles));
    }

    private async Task<OperationResult<IReadOnlyList<string>>> ReloadImages()
    {
        IEnumerable<string> files;
        try
        {
            files = Directory.GetFiles(Location);
        }
        catch (Exception ex)
        {
            return OperationResultExt<IReadOnlyList<string>>.Failure(TAG, $"Cannot access '{Location}'.", ex);
        }

        IReadOnlyList<string> images = (string[])[.. files
            .Where(file =>
            {
                string extension = Path.GetExtension(file);
                return AppInfoProvider.IsSupportedImageExtension(extension);
            })
            .OrderBy(file => StringUtils.SmartFileNameKeySelector(Path.GetFileNameWithoutExtension(file)), StringUtils.SmartFileNameComparer)];
        return OperationResultExt<IReadOnlyList<string>>.Success(images);
    }

    private partial class FolderComicConnection(IEnumerable<string> imageFiles) : BaseComicConnection
    {
        private readonly IReadOnlyList<string> _imageFiles = (string[])[.. imageFiles];

        public override int ImageCount => _imageFiles.Count;

        public override string GetImageName(int index)
        {
            if (index < 0 || index >= _imageFiles.Count)
            {
                Logger.F(TAG, $"[{nameof(GetImageName)}] Index out of range: {index}");
                return string.Empty;
            }

            string imageFile = _imageFiles[index];
            return Path.GetFileName(imageFile);
        }

        public override IImageSource? GetImage(int index)
        {
            if (index < 0 || index >= _imageFiles.Count)
            {
                return null;
            }

            return new ImageSource(this, index);
        }

        private sealed class ImageSource(FolderComicConnection owner, int index) : IImageSource
        {
            public string Uri => owner._imageFiles[index];

            public ImageLoaderSchedulerGroup PreferredSchedulerGroup => ImageLoaderSchedulerGroup.FromPath(Uri);

            public ImageCacheValidationMode CacheValidationMode => ImageCacheValidationMode.Synchronized;

            public Task<IImageConnection?> Open()
            {
                IDisposable? lease = owner.Ref();
                if (lease is null)
                {
                    return Task.FromResult<IImageConnection?>(null);
                }

                return Task.FromResult<IImageConnection?>(new ImageConnection(owner, index, lease));
            }

            private sealed class ImageConnection(FolderComicConnection owner, int index, IDisposable lease) : IImageConnection
            {
                public string Path => owner._imageFiles[index];

                public string CacheKey => owner._imageFiles[index];

                public string? Fingerprint => owner.GetFileSignature(owner._imageFiles[index]);

                public bool IsVector => false;

                public Task<Stream?> OpenImageStream()
                {
                    string imageFile = owner._imageFiles[index];

                    try
                    {
                        return Task.FromResult<Stream?>(new FileStream(imageFile, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan));
                    }
                    catch (FileNotFoundException ex)
                    {
                        Logger.E(TAG, $"Cannot open '{imageFile}'", ex);
                    }
                    catch (DirectoryNotFoundException ex)
                    {
                        Logger.E(TAG, $"Cannot open '{imageFile}'", ex);
                    }
                    catch (IOException ex)
                    {
                        Logger.E(TAG, $"Cannot open '{imageFile}'", ex);
                    }
                    catch (Exception ex)
                    {
                        Logger.F(TAG, $"Cannot open '{imageFile}'", ex);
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
