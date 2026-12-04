// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.Core.Common.ErrorHandling;
using ComicReaderUWP.Core.Imaging;

namespace ComicReaderUWP.Core.Tests.Imaging;

/// <summary>
/// A picture whose source cannot be read is not a picture whose source changed: whatever is cached is handed out, and
/// the source is only read again when it can answer.
/// </summary>
[TestFixture]
public class ImageCacheValidationTests
{
    private const string VALIDATION_URI = "test://validation";
    private const string CHANGED_URI = "test://changed";
    private const string MAPPED_URI = "test://mapped";
    private const string MAPPED_CACHE_KEY = "test://mapped-cache-key";
    private const string LIVE_CACHE_KEY = "test://live-cache-key";
    private const string BUFFER_URI = "test://buffer";
    private const string STORED_FINGERPRINT = "9f3c";
    private const string NEW_FINGERPRINT = "a1b2";
    private const int WIDTH = 320;
    private const int HEIGHT = 240;

    private string? _directoryPath = null;

    [TearDown]
    public void TearDown()
    {
        ImageMemoryCache.Instance.Clear();

        if (_directoryPath is not { } path)
        {
            return;
        }

        _directoryPath = null;
        try
        {
            Directory.Delete(path, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Test]
    public async Task HandsOutNoFingerprintWhenTheSourceCannotBeRead()
    {
        FakeImageSource source = new(VALIDATION_URI, ImageCacheValidationMode.Synchronized, fingerprint: null);
        using ImageLoaderContext context = new(source);

        string? fingerprint = await context.GetValidationFingerprint();

        Assert.That(fingerprint, Is.Null);
    }

    [Test]
    public async Task HandsOutTheFingerprintWhenTheSourceCanBeRead()
    {
        FakeImageSource source = new(VALIDATION_URI, ImageCacheValidationMode.Synchronized, fingerprint: STORED_FINGERPRINT);
        using ImageLoaderContext context = new(source);

        string? fingerprint = await context.GetValidationFingerprint();

        Assert.That(fingerprint, Is.EqualTo(STORED_FINGERPRINT));
    }

    [Test]
    public void TreatsAMissingFingerprintAsUnknown()
    {
        ImageCacheDatabase.CacheRecord record = CreateSeededRecord(VALIDATION_URI, STORED_FINGERPRINT);

        Assert.That(ImageLoaderContext.ValidateCacheRecord(record, null), Is.True);
        Assert.That(ImageLoaderContext.ValidateCacheRecord(record, string.Empty), Is.True);
        Assert.That(ImageLoaderContext.ValidateCacheRecord(record, STORED_FINGERPRINT), Is.True);
        Assert.That(ImageLoaderContext.ValidateCacheRecord(record, NEW_FINGERPRINT), Is.False);
    }

    [Test]
    public void RequiresAMatchWhenAFingerprintIsKnown()
    {
        ImageCacheDatabase.CacheRecord record = CreateSeededRecord(VALIDATION_URI, fingerprint: null);

        Assert.That(ImageLoaderContext.ValidateCacheRecord(record, null), Is.True);
        Assert.That(ImageLoaderContext.ValidateCacheRecord(record, NEW_FINGERPRINT), Is.False);
    }

    [Test]
    public async Task UsesTheCachedMetaWhenTheSourceCannotBeRead()
    {
        CreateSeededRecord(VALIDATION_URI, STORED_FINGERPRINT);
        FakeImageSource source = new(VALIDATION_URI, ImageCacheValidationMode.Synchronized, fingerprint: null);

        OperationResult<ImageMeta> result = await ImageLoader.LoadImageMeta(source, new());

        Assert.That(result.IsSuccessful, Is.True);
        Assert.That(result.Result.Width, Is.EqualTo(WIDTH));
        Assert.That(result.Result.Height, Is.EqualTo(HEIGHT));
        Assert.That(result.Result.IsVector, Is.True);
        Assert.That(source.OpenImageStreamCount, Is.Zero);
    }

    [Test]
    public async Task RejectsTheCachedMetaWhenTheSourceChanged()
    {
        CreateSeededRecord(CHANGED_URI, STORED_FINGERPRINT);
        FakeImageSource source = new(CHANGED_URI, ImageCacheValidationMode.Synchronized, fingerprint: NEW_FINGERPRINT);

        OperationResult<ImageMeta> result = await ImageLoader.LoadImageMeta(source, new());

        Assert.That(result.IsSuccessful, Is.False);
        Assert.That(source.OpenImageStreamCount, Is.EqualTo(1));
    }

    [Test]
    public async Task FindsTheCacheByItsMappingWhenTheSourceCannotBeOpened()
    {
        CreateSeededRecord(MAPPED_URI, STORED_FINGERPRINT, MAPPED_CACHE_KEY);
        FakeImageSource source = new(MAPPED_URI, ImageCacheValidationMode.Synchronized, fingerprint: null)
        {
            Opens = false,
        };

        OperationResult<ImageMeta> result = await ImageLoader.LoadImageMeta(source, new());

        Assert.That(result.IsSuccessful, Is.True);
        Assert.That(result.Result.Width, Is.EqualTo(WIDTH));
        Assert.That(source.OpenImageStreamCount, Is.Zero);
    }

    [Test]
    public async Task DerivesTheKeyFromTheConnectionWhenItCanBeOpened()
    {
        CreateSeededRecord(MAPPED_URI, STORED_FINGERPRINT, MAPPED_CACHE_KEY);
        FakeImageSource source = new(MAPPED_URI, ImageCacheValidationMode.Synchronized, fingerprint: STORED_FINGERPRINT)
        {
            CacheKey = LIVE_CACHE_KEY,
        };

        OperationResult<ImageMeta> result = await ImageLoader.LoadImageMeta(source, new());

        Assert.That(result.IsSuccessful, Is.False);
        Assert.That(source.OpenImageStreamCount, Is.EqualTo(1));
    }

    [Test]
    public async Task KeepsTheBufferWhenTheFingerprintIsUnknown()
    {
        using (Stream? filling = await ImageMemoryCache.Instance.AcquireAsync(BUFFER_URI, new ImageMemoryCache.Request
        {
            Fingerprint = STORED_FINGERPRINT,
            OpenStream = () => Task.FromResult<Stream?>(new MemoryStream([1, 2, 3], writable: false)),
        }))
        {
            Assert.That(filling, Is.Not.Null);
        }

        using Stream? reused = ImageMemoryCache.Instance.TryAcquire(BUFFER_URI, string.Empty);

        Assert.That(reused, Is.Not.Null);
        Assert.That(ImageMemoryCache.Instance.Contains(BUFFER_URI), Is.True);
    }

    private ImageCacheDatabase.CacheRecord CreateSeededRecord(string uri, string? fingerprint, string? cacheKey = null)
    {
        _directoryPath = Path.Combine(Path.GetTempPath(), "ComicReaderUWPTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directoryPath);

        ImageCacheDatabase database = new(Path.Combine(_directoryPath, "Images.sqlite"));
        ImageLoaderContext.InjectDatabase(database);

        if (cacheKey is not null)
        {
            database.SetCacheKey(uri, cacheKey);
        }

        ImageCacheDatabase.CacheRecord record = database.GetOrCreateCache(cacheKey ?? uri);
        ImageLoaderContext.SaveImageMetaToCacheRecord(record, fingerprint, new ImageMeta
        {
            Width = WIDTH,
            Height = HEIGHT,
            DpiX = 96.0,
            DpiY = 96.0,
            Format = "PNG",
            BitsPerPixel = 32,
            Size = 1024,
            FrameCount = 1,
            IsVector = true,
        });
        record.Save();
        return record;
    }

    private sealed class FakeImageSource(string uri, ImageCacheValidationMode validationMode, string? fingerprint) : IImageSource
    {
        public bool Opens { get; init; } = true;

        public string? CacheKey { get; init; }

        public int OpenImageStreamCount { get; private set; }

        public string Uri => uri;

        public ImageLoaderSchedulerGroup PreferredSchedulerGroup => ImageLoaderSchedulerGroup.Default;

        public ImageCacheValidationMode CacheValidationMode => validationMode;

        public Task<IImageConnection?> Open()
        {
            if (!Opens)
            {
                return Task.FromResult<IImageConnection?>(null);
            }

            return Task.FromResult<IImageConnection?>(new Connection(this, fingerprint));
        }

        private sealed class Connection(FakeImageSource owner, string? fingerprint) : IImageConnection
        {
            public string Path => owner.Uri;

            public string CacheKey => owner.CacheKey ?? owner.Uri;

            public string? Fingerprint => fingerprint;

            public bool IsVector => false;

            public void Dispose()
            {
            }

            public Task<Stream?> OpenImageStream()
            {
                owner.OpenImageStreamCount++;
                return Task.FromResult<Stream?>(null);
            }

            public IVectorImageService? OpenVectorService()
            {
                return null;
            }
        }
    }
}
