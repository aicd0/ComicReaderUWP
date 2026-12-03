// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Concurrent;
using System.Threading;

using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Core.Imaging;

namespace ComicReaderUWP.Data.Models.Comic;

internal abstract partial class BaseComicConnection : IComicConnection
{
    #region Public API

    public abstract int ImageCount { get; }

    public virtual string GetImageName(int index)
    {
        return string.Empty;
    }

    public abstract IImageSource? GetImage(int index);

    #endregion

    #region File signature

    private const long SIGNATURE_CACHE_MS = 5000;

    private readonly ConcurrentDictionary<string, SignatureEntry> _signatures = [];

    protected string GetFileSignature(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        long now = Environment.TickCount64;
        if (_signatures.TryGetValue(path, out SignatureEntry entry) && now - entry.Tick < SIGNATURE_CACHE_MS)
        {
            return entry.Signature;
        }

        string? signature = FileUtils.GetFileSignature(path);
        if (!string.IsNullOrEmpty(signature))
        {
            _signatures[path] = new SignatureEntry(signature, now);
        }

        return signature ?? string.Empty;
    }

    private readonly record struct SignatureEntry(string Signature, long Tick);

    #endregion

    #region Ref count

    private readonly Lock _refLock = new();
    private int _refCount = 0;
    private bool _disposeRequested = false;
    private bool _disposed = false;

    public void Dispose()
    {
        bool dispose;

        lock (_refLock)
        {
            _disposeRequested = true;
            dispose = TryTakeDisposeSlot();
        }

        if (dispose)
        {
            Dispose(true);
        }

        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
    }

    protected IDisposable? Ref()
    {
        lock (_refLock)
        {
            if (_disposeRequested)
            {
                return null;
            }

            _refCount++;
        }

        return new Lease(this);
    }

    private void Release()
    {
        bool dispose;

        lock (_refLock)
        {
            if (_refCount == 0)
            {
                return;
            }

            _refCount--;
            dispose = _disposeRequested && TryTakeDisposeSlot();
        }

        if (dispose)
        {
            Dispose(true);
        }
    }

    // Must be called while holding _refLock.
    private bool TryTakeDisposeSlot()
    {
        if (_refCount > 0 || _disposed)
        {
            return false;
        }

        _disposed = true;
        return true;
    }

    private sealed partial class Lease(BaseComicConnection owner) : IDisposable
    {
        private int _released = 0;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) != 0)
            {
                return;
            }

            owner.Release();
        }
    }

    #endregion
}
