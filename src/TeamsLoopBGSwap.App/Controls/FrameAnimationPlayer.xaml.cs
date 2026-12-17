using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.App.Controls;

public partial class FrameAnimationPlayer
{
    public static readonly DependencyProperty AnimationProperty = DependencyProperty.Register(
        nameof(Animation),
        typeof(PreviewAnimation),
        typeof(FrameAnimationPlayer),
        new PropertyMetadata(null, (dependencyObject, _) => ((FrameAnimationPlayer)dependencyObject).LoadAnimation()));

    private readonly Stopwatch _clock = new();
    private WriteableBitmap? _bitmap;
    private Window? _window;
    private int _shownFrame = -1;
    private bool _isRendering;

    public FrameAnimationPlayer()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += (_, _) => UpdatePlayback();
    }

    public PreviewAnimation? Animation
    {
        get => (PreviewAnimation?)GetValue(AnimationProperty);
        set => SetValue(AnimationProperty, value);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _window = Window.GetWindow(this);
        if (_window is not null)
        {
            _window.StateChanged += OnWindowStateChanged;
        }

        UpdatePlayback();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_window is not null)
        {
            _window.StateChanged -= OnWindowStateChanged;
            _window = null;
        }

        StopRendering();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e) => UpdatePlayback();

    private void LoadAnimation()
    {
        _clock.Reset();
        _shownFrame = -1;
        _bitmap = Animation is { } animation
            ? new WriteableBitmap(animation.Width, animation.Height, 96, 96, PixelFormats.Bgr32, null)
            : null;
        FrameImage.Source = _bitmap;
        ShowFrame(0);
        UpdatePlayback();
    }

    private void UpdatePlayback()
    {
        var shouldPlay = Animation is { Frames.Count: > 1 } && IsLoaded && IsVisible && _window?.WindowState != WindowState.Minimized;
        if (!shouldPlay)
        {
            StopRendering();
            return;
        }

        _clock.Start();
        if (!_isRendering)
        {
            CompositionTarget.Rendering += OnRendering;
            _isRendering = true;
        }
    }

    private void StopRendering()
    {
        _clock.Stop();
        if (_isRendering)
        {
            CompositionTarget.Rendering -= OnRendering;
            _isRendering = false;
        }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (Animation is { } animation)
        {
            ShowFrame(animation.FrameIndexAt(_clock.Elapsed));
        }
    }

    private void ShowFrame(int index)
    {
        if (index == _shownFrame || _bitmap is null || Animation is not { } animation)
        {
            return;
        }

        _bitmap.WritePixels(new Int32Rect(0, 0, animation.Width, animation.Height), animation.Frames[index], animation.Stride, 0);
        _shownFrame = index;
    }
}
