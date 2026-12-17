using System.Windows;

namespace TeamsLoopBGSwap.App.Controls;

public partial class LoopingVideoPlayer
{
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(string),
        typeof(LoopingVideoPlayer),
        new PropertyMetadata(null, (dependencyObject, _) => ((LoopingVideoPlayer)dependencyObject).LoadSource()));

    private Window? _window;

    public LoopingVideoPlayer()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += (_, _) => UpdatePlayback();
    }

    public string? Source
    {
        get => (string?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _window = Window.GetWindow(this);
        if (_window is not null)
        {
            _window.StateChanged += OnWindowStateChanged;
        }

        LoadSource();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_window is not null)
        {
            _window.StateChanged -= OnWindowStateChanged;
            _window = null;
        }

        Player.Close();
        Player.Source = null;
    }

    private void OnWindowStateChanged(object? sender, EventArgs e) => UpdatePlayback();

    private void LoadSource()
    {
        Player.Stop();
        Player.Close();
        Player.Source = null;
        ErrorText.Visibility = Visibility.Collapsed;
        if (!IsLoaded || string.IsNullOrEmpty(Source) || !File.Exists(Source))
        {
            return;
        }

        Player.Source = new Uri(Source, UriKind.Absolute);
        UpdatePlayback();
    }

    private void UpdatePlayback()
    {
        if (Player.Source is null)
        {
            return;
        }

        if (IsVisible && _window?.WindowState != WindowState.Minimized)
        {
            Player.Play();
        }
        else
        {
            Player.Pause();
        }
    }

    private void OnMediaOpened(object sender, RoutedEventArgs e) => ErrorText.Visibility = Visibility.Collapsed;

    private void OnMediaEnded(object sender, RoutedEventArgs e)
    {
        Player.Position = TimeSpan.Zero;
        Player.Play();
    }

    private void OnMediaFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        ErrorText.Text = "This preview can't be played here: " + e.ErrorException?.Message
            + Environment.NewLine + "On Windows “N” editions, install the Media Feature Pack. The file itself is fine for Teams.";
        ErrorText.Visibility = Visibility.Visible;
    }
}
