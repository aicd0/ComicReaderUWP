// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.IO;
using System.Threading.Tasks;

using ComicReaderUWP.Common.Constants;
using ComicReaderUWP.Common.Storage;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Core.Imaging;
using ComicReaderUWP.Helpers.Imaging;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

using Windows.Foundation;

namespace ComicReaderUWP.UserControls.Misc;

internal partial class SimpleImageView : UserControl
{
    private const long RELOAD_INTERVAL_MS = 500;

    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
        nameof(ImageSource),
        typeof(IImageSource),
        typeof(SimpleImageView),
        new PropertyMetadata(null, OnImageSourceChanged));

    private static void OnImageSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SimpleImageView)sender).LoadMeta();
    }

    public static readonly DependencyProperty ImageUriProperty = DependencyProperty.Register(
        nameof(ImageUri),
        typeof(string),
        typeof(SimpleImageView),
        new PropertyMetadata(null, OnImageUriChanged));

    private static void OnImageUriChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SimpleImageView)sender).LoadMeta();
    }

    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch),
        typeof(Stretch),
        typeof(SimpleImageView),
        new PropertyMetadata(Stretch.Uniform, OnStretchChanged));

    private static void OnStretchChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (SimpleImageView)sender;
        view.ImageHolder.Stretch = (Stretch)args.NewValue;
        view.RequestReload();
    }

    public static readonly DependencyProperty ImagePriorityProperty = DependencyProperty.Register(
        nameof(ImagePriority),
        typeof(int),
        typeof(SimpleImageView),
        new PropertyMetadata(ImageLoadingPriority.NORMAL, OnImagePriorityChanged));

    private static void OnImagePriorityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (SimpleImageView)sender;

        // Priority only decides the order of a load that has not finished yet; a displayed picture needs nothing.
        if (view.ImageHolder.Source is null)
        {
            view._imageSession.Next();
            view._loadingImageRequest = null;
            view.RequestReload();
        }
    }

    private static async Task<IImageSource?> ResolveImageSource(string? uri)
    {
        if (string.IsNullOrEmpty(uri))
        {
            return null;
        }

        if (ResourceUri.TryParse(uri, out ResourceUri? resourceUri))
        {
            return await resourceUri.ResolveImage();
        }

        return File.Exists(uri) ? new LocalFileImageSource(uri) : null;
    }

    private ImageLoaderContext? _loaderContext = null;
    private bool _isLoaded = false;

    private readonly CancellationSession _metaSession = new();
    private string? _loadingMetaUri = null;
    private string? _loadedMetaUri = null;
    private IImageSource? _source = null;
    private Size? _originalSize = null;

    private readonly CancellationSession _imageSession = new();
    private bool _reloadPosted = false;
    private bool _reloadPending = false;
    private long _lastReloadTick = 0;
    private Size _availableSize = new(0, 0);
    private ImageRequest? _loadingImageRequest = null;
    private ImageRequest? _shownImageRequest = null;

    public SimpleImageView()
    {
        InitializeComponent();
        Loaded += SimpleImageView_LoadedOrUnloaded;
        Unloaded += SimpleImageView_LoadedOrUnloaded;
    }

    public IImageSource? ImageSource
    {
        get => (IImageSource?)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    public string? ImageUri
    {
        get => (string?)GetValue(ImageUriProperty);
        set => SetValue(ImageUriProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public int ImagePriority
    {
        get => (int)GetValue(ImagePriorityProperty);
        set => SetValue(ImagePriorityProperty, value);
    }

    private void SimpleImageView_LoadedOrUnloaded(object sender, RoutedEventArgs e)
    {
        if (_isLoaded == IsLoaded)
        {
            return;
        }

        _isLoaded = IsLoaded;
        if (_isLoaded)
        {
            LoadMeta();
            RequestReload();
        }
        else
        {
            CancelRequests();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size result = base.MeasureOverride(availableSize);

        if (availableSize != _availableSize)
        {
            _availableSize = availableSize;
            RequestReload(throttled: true, post: true);
        }

        return result;
    }

    //
    // Loading
    //

    private void LoadMeta()
    {
        if (!_isLoaded)
        {
            return;
        }

        IImageSource? source = ImageSource;
        string? uri = source is null ? ImageUri : source.Uri;
        string? currentUri = _loadingMetaUri ?? _loadedMetaUri;
        if (uri == currentUri)
        {
            return;
        }

        CancelRequests();
        UnloadMeta();
        UnloadImage();
        _loadingMetaUri = uri;

        if (string.IsNullOrEmpty(uri))
        {
            return;
        }

        CancellationSession.IToken token = _metaSession.Token;

        CoroutineUtils.Run(async () =>
        {
            source ??= await ResolveImageSource(uri);

            if (source is null || token.IsCancellationRequested)
            {
                return;
            }

            ImageLoaderContext loaderContext = new(source);
            ImageMeta? meta = await ImageLoader.LoadImageMeta(loaderContext, new()
            {
                Token = token,
            });

            if (meta is null || token.IsCancellationRequested || _loadingMetaUri != uri)
            {
                loaderContext.Dispose();
                return;
            }

            _loaderContext = loaderContext;
            _source = source;
            _originalSize = new(meta.Width, meta.Height);
            _loadedMetaUri = uri;
            _loadingMetaUri = null;
            RequestReload();
        });
    }

    private void RequestReload(bool throttled = false, bool post = false)
    {
        if (throttled)
        {
            long elapsed = Environment.TickCount64 - _lastReloadTick;
            if (elapsed < RELOAD_INTERVAL_MS)
            {
                if (_reloadPending)
                {
                    return;
                }

                _reloadPending = true;
                CoroutineUtils.Run(async () =>
                {
                    await Task.Delay((int)(RELOAD_INTERVAL_MS - elapsed));
                    if (_reloadPending)
                    {
                        RequestReload(post: post);
                    }
                });
                return;
            }
        }

        _reloadPending = false;

        if (post)
        {
            PostReload();
        }
        else
        {
            ReloadImage();
        }
    }

    private void PostReload()
    {
        if (_reloadPosted)
        {
            return;
        }

        _reloadPosted = true;
        CoroutineUtils.PostInMainThread(() =>
        {
            _reloadPosted = false;
            ReloadImage();
        });
    }

    private void ReloadImage()
    {
        if (!_isLoaded)
        {
            return;
        }

        IImageSource? source = _source;
        Size? originalSize = _originalSize;
        if (source is null || originalSize is null)
        {
            return;
        }

        double scale = DisplayUtils.GetRasterizationScale(this) * 1.2;
        Size availableSize = new(_availableSize.Width * scale, _availableSize.Height * scale);
        Size newImageSize = CalculateTargetSize(availableSize, originalSize.Value, Stretch);
        if (newImageSize.Width < 1.0 || newImageSize.Height < 1.0)
        {
            return;
        }

        ImageRequest request = new(source.Uri, newImageSize);
        ImageRequest? currentRequest = _loadingImageRequest ?? _shownImageRequest;
        if (currentRequest is { } current && current.IsSimilarTo(request))
        {
            return;
        }

        _imageSession.Next();
        _lastReloadTick = Environment.TickCount64;
        _loadingImageRequest = request;

        CancellationSession.IToken token = _imageSession.Token;
        IImageResultHandler handler = new WeakImageResultHandler(this, request);

        ImageLoaderContext? context = _loaderContext;
        _loaderContext = null;

        LoadImageOptions options = new()
        {
            Token = token,
            DecodeWidth = newImageSize.Width,
            DecodeHeight = newImageSize.Height,
            Handler = handler,
            Priority = ImagePriority,
        };

        CoroutineUtils.Run(async () =>
        {
            if (context is null)
            {
                await ImageLoader.LoadImage(source, options);
                return;
            }

            try
            {
                await ImageLoader.LoadImage(context, options);
            }
            finally
            {
                context.Dispose();
            }
        });
    }

    private static Size CalculateTargetSize(Size available, Size origin, Stretch stretch)
    {
        if (available.Width <= 0.0 || available.Height <= 0.0 || origin.Width <= 0.0 || origin.Height <= 0.0)
        {
            return new(0.0, 0.0);
        }

        switch (stretch)
        {
            case Stretch.None:
                return origin;
            case Stretch.Fill:
                return available;
            case Stretch.UniformToFill:
                {
                    double scale = Math.Max(available.Width / origin.Width, available.Height / origin.Height);
                    return new(origin.Width * scale, origin.Height * scale);
                }
            default:
                {
                    double scale = Math.Min(available.Width / origin.Width, available.Height / origin.Height);
                    return new(origin.Width * scale, origin.Height * scale);
                }
        }
    }

    private void UnloadMeta()
    {
        _loadedMetaUri = null;
        _source = null;
        _originalSize = null;
    }

    private void UnloadImage()
    {
        _imageSession.Next();
        _loadingImageRequest = null;

        ImageHolder.Source = null;
        _shownImageRequest = null;
    }

    private void CancelRequests()
    {
        _metaSession.Next();
        _loadingMetaUri = null;

        _imageSession.Next();
        _loadingImageRequest = null;

        _loaderContext?.Dispose();
        _loaderContext = null;
    }

    private class WeakImageResultHandler(SimpleImageView view, ImageRequest imageRequest) : IImageResultHandler
    {
        private readonly WeakReference<SimpleImageView> _imageViewRef = new(view);

        public void OnSuccess(DecodedImageModel result)
        {
            if (!_imageViewRef.TryGetTarget(out SimpleImageView? view) || view._loadingImageRequest != imageRequest)
            {
                return;
            }

            view.ImageHolder.Source = result.Source;
            view._shownImageRequest = imageRequest;
            view._loadingImageRequest = null;
        }

        public void OnFailure()
        {
        }
    }

    private readonly record struct ImageRequest(string Uri, Size TargetSize)
    {
        public bool IsSimilarTo(ImageRequest other)
        {
            if (Uri != other.Uri)
            {
                return false;
            }

            double widthDiff = Math.Abs(other.TargetSize.Width - TargetSize.Width) / TargetSize.Width;
            double heightDiff = Math.Abs(other.TargetSize.Height - TargetSize.Height) / TargetSize.Height;
            return Math.Max(widthDiff, heightDiff) < 0.05;
        }
    }
}
