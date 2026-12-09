// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

using ComicReaderUWP.Common.Archive;
using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Core.Common.DebugTools;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Storage.FileSystem;

namespace ComicReaderUWP.Data.Models.Comic;

internal static class ComicScanner
{
    public static IEnumerable<ItemInfo> Search(string path, PathType type, Func<string, bool>? canDescend = null)
    {
        List<PathInfo> paths = [new PathInfo(type, path)];
        List<PathInfo> nextPaths = [];
        while (paths.Count > 0)
        {
            foreach (PathInfo pathInfo in paths)
            {
                foreach (ItemInfo item in pathInfo.Ctx.Search())
                {
                    PathType? nextType = null;
                    if (item.Type == ItemType.File)
                    {
                        string filename = StringUtils.ItemNameFromPath(item.Path);
                        string extension = StringUtils.ExtensionFromFilename(filename);
                        if (AppInfoProvider.IsSupportedArchiveExtension(extension))
                        {
                            nextType = PathType.Archive;
                        }
                    }
                    else if (item.Type == ItemType.Folder && pathInfo.Type == PathType.Folder)
                    {
                        nextType = PathType.Folder;
                    }

                    if (nextType.HasValue)
                    {
                        if (canDescend is not null && !canDescend(item.Path))
                        {
                            yield return new ItemInfo
                            {
                                Type = ItemType.SkippedLocation,
                                Path = item.Path,
                            };
                            continue;
                        }

                        nextPaths.Add(new PathInfo(nextType.Value, item.Path));
                    }

                    yield return item;
                }
            }

            (paths, nextPaths) = (nextPaths, paths);
            nextPaths.Clear();
        }
    }

    private class PathInfo(PathType pathType, string path)
    {
        public readonly PathType Type = pathType;
        public readonly string Path = path;

        public readonly IStorageItemSearchContext Ctx = pathType switch
        {
            PathType.Folder => new FolderSearchContext(path),
            PathType.Archive => new ArchiveSearchContext(path),
            _ => throw new ArgumentException(null, nameof(pathType)),
        };
    }

    private interface IStorageItemSearchContext
    {
        IEnumerable<ItemInfo> Search();
    }

    private class FolderSearchContext(string path) : IStorageItemSearchContext
    {
        private const string TAG = nameof(FolderSearchContext);

        // System Error Codes
        // https://docs.microsoft.com/en-us/windows/win32/debug/system-error-codes--0-499-?redirectedfrom=MSDN
        internal const int ERROR_ACCESS_DENIED = 5;

        internal const int FIND_FIRST_EX_CASE_SENSITIVE = 1;
        internal const int FIND_FIRST_EX_LARGE_FETCH = 2;
        internal const int FIND_FIRST_EX_ON_DISK_ENTRIES_ONLY = 4;

        internal const int GENERIC_READ = unchecked((int)0x80000000);
        internal const int GENERIC_ALL = unchecked(0x10000000);

        internal const int CREATE_NEW = 1;
        internal const int CREATE_ALWAYS = 2;
        internal const int OPEN_EXISTING = 3;
        internal const int OPEN_ALWAYS = 4;
        internal const int TRUNCATE_EXISTING = 5;

        internal const int FILE_ATTRIBUTE_NORMAL = 0x80;

        private readonly string _path = path;

        public IEnumerable<ItemInfo> Search()
        {
            foreach (ItemInfo item in SubItems(_path, "*"))
            {
                yield return item;
            }
        }

        private static IEnumerable<ItemInfo> SubItems(string path, string name)
        {
            FINDEX_INFO_LEVELS findInfoLevel;
            FINDEX_SEARCH_OPS indexSearchOps = FINDEX_SEARCH_OPS.FindExSearchNameMatch;
            uint additionalFlags;

            if (Environment.OSVersion.Version.Major >= 6)
            {
                findInfoLevel = FINDEX_INFO_LEVELS.FindExInfoBasic;
                additionalFlags = FIND_FIRST_EX_LARGE_FETCH;
            }
            else
            {
                findInfoLevel = FINDEX_INFO_LEVELS.FindExInfoStandard;
                additionalFlags = 0;
            }

            if (!path.EndsWith('\\'))
            {
                path += "\\";
            }

            string searchPath = path + name;
            HANDLE hFile = FindFirstFileExFromApp(searchPath, findInfoLevel,
                out WIN32_FIND_DATAW findData, indexSearchOps, additionalFlags);
            if (hFile == HANDLE.INVALID_HANDLE_VALUE)
            {
                int errorCode = Marshal.GetLastWin32Error();
                Logger.I(TAG, $"Unable to access '{searchPath}' ({errorCode})");

                // TODO: Differentiate between non-existing folder and no-access folder
                yield return new ItemInfo
                {
                    Type = ItemType.SkippedLocation,
                    Path = path,
                };

                yield break;
            }

            try
            {
                do
                {
                    string cFileName = findData.cFileName.ToString();
                    string fullpath = path + cFileName;
                    if (((FileAttributes)findData.dwFileAttributes & FileAttributes.Directory) == FileAttributes.Directory)
                    {
                        if (cFileName == "." || cFileName == "..")
                        {
                            continue;
                        }

                        yield return new ItemInfo
                        {
                            Type = ItemType.Folder,
                            Path = fullpath,
                        };
                    }
                    else
                    {
                        yield return new ItemInfo
                        {
                            Type = ItemType.File,
                            Path = fullpath,
                        };
                    }
                }
                while (FindNextFile(hFile, out findData));
            }
            finally
            {
                PInvoke.FindClose(hFile);
            }
        }

        private static unsafe HANDLE FindFirstFileExFromApp(
            string lpFileName, FINDEX_INFO_LEVELS fInfoLevelId,
            out WIN32_FIND_DATAW findData, FINDEX_SEARCH_OPS fSearchOp,
            uint dwAdditionalFlags)
        {
            fixed (char* lpFileNameLocal = lpFileName)
            {
                WIN32_FIND_DATAW findDataLocal;
                HANDLE handle = PInvoke.FindFirstFileExFromApp(lpFileNameLocal, fInfoLevelId, &findDataLocal, fSearchOp, default, dwAdditionalFlags);
                findData = findDataLocal;
                return handle;
            }
        }

        private static unsafe BOOL FindNextFile(HANDLE hFindFile, out WIN32_FIND_DATAW lpFindFileData)
        {
            WIN32_FIND_DATAW findDataLocal;
            BOOL result = PInvoke.FindNextFile(hFindFile, &findDataLocal);
            lpFindFileData = findDataLocal;
            return result;
        }
    }

    private class ArchiveSearchContext(string path) : IStorageItemSearchContext
    {
        private const string TAG = nameof(ArchiveSearchContext);

        private readonly string _path = path;

        public IEnumerable<ItemInfo> Search()
        {
            List<string> files = [];
            HashSet<string> folders = [];

            bool success = false;
            try
            {
                ArchiveManager.VisitEntries(_path, entry =>
                {
                    string path = entry.FullName.Replace('/', '\\');
                    if (entry.IsDirectory)
                    {
                        folders.Add(path[..^1]);
                    }
                    else
                    {
                        files.Add(path);
                        for (int i = 0; (i = path.IndexOf('\\', i)) >= 0; ++i)
                        {
                            folders.Add(path[..i]);
                        }
                    }

                    return ArchiveManager.ICallbackResult.Continue;
                });
                success = true;
            }
            catch (ArchiveIOException)
            {
                Logger.E(TAG, $"Unable to open archive stream: {_path}");
            }

            if (!success)
            {
                yield return new ItemInfo
                {
                    Type = ItemType.SkippedLocation,
                    Path = _path,
                };
                yield break;
            }

            foreach (string file in files)
            {
                yield return new ItemInfo
                {
                    Type = ItemType.File,
                    Path = _path + ArchiveManager.ARCHIVE_SEP + file,
                };
            }

            foreach (string folder in folders)
            {
                yield return new ItemInfo
                {
                    Type = ItemType.Folder,
                    Path = _path + ArchiveManager.ARCHIVE_SEP + folder,
                };
            }
        }
    }

    public enum PathType
    {
        Folder,
        Archive,
    }

    public enum ItemType
    {
        Folder,
        File,
        SkippedLocation,
    }

    public struct ItemInfo
    {
        public ItemType Type;
        public string Path;
    }
}
