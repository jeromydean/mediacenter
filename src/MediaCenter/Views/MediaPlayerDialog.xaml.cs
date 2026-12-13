using LibVLCSharp.Shared;
using MahApps.Metro.Controls.Dialogs;
using MediaCenter.ViewModels;
using MediaCenter.UI;

namespace MediaCenter.Views
{
  /// <summary>
  /// Interaction logic for MediaPlayerDialog.xaml
  /// </summary>
  public partial class MediaPlayerDialog : CustomDialog
  {
    private readonly IVLCProvider _vlcProvider;

    private MediaPlayerControls? _playerControls;
    private bool _mediaEndReached;
    private int _queueIndex;

    public MediaPlayerDialog(IVLCProvider vlcProvider)
      : base(new MetroDialogSettings { AnimateShow = false, AnimateHide = false })
    {
      InitializeComponent();
      _vlcProvider = vlcProvider;
    }

    private void MediaPlayerDialog_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
      videoView.MediaPlayer = new MediaPlayer(_vlcProvider.Instance);
      videoView.MediaPlayer.PositionChanged += MediaPlayer_PositionChanged;
      videoView.MediaPlayer.EndReached += MediaPlayer_EndReached;
      videoView.MediaPlayer.EncounteredError += MediaPlayer_EncounteredError;

      System.Windows.Point videoViewLocation = PointToScreen(new System.Windows.Point(0, 0));

      _playerControls = new MediaPlayerControls
      {
        Width = ActualWidth,
        Height = ActualHeight,
        Left = videoViewLocation.X,
        Top = videoViewLocation.Y,
        Position = ((MediaPlayerDialogViewModel)DataContext).Position,
        Length = videoView.MediaPlayer.Length
      };

      _playerControls.Closed += _playerControls_Closed;
      _playerControls.PausePlayPressed += _playerControls_PausePlayPressed;
      _playerControls.PositionChanged += _playerControls_PositionChanged;
      _playerControls.Show();
      PlayQueuedMedia();
    }

    private void PlayQueuedMedia()
    {
      var queue = ((MediaPlayerDialogViewModel)DataContext).MediaQueue;
      using var media = new Media(_vlcProvider.Instance, queue[_queueIndex]);

      if (videoView.MediaPlayer?.Play(media) != true)
      {
        ShowPlaybackError();
      }
    }

    private void MediaPlayer_EndReached(object? sender, EventArgs e)
    {
      Dispatcher.BeginInvoke(() =>
      {
        if (_playerControls == null)
        {
          return;
        }

        var queue = ((MediaPlayerDialogViewModel)DataContext).MediaQueue;
        _queueIndex++;

        if (_queueIndex < queue.Count)
        {
          _playerControls.SetPosition(0);
          PlayQueuedMedia();

          return;
        }

        _mediaEndReached = true;
        _playerControls.Close();
      });
    }

    private void MediaPlayer_EncounteredError(object? sender, EventArgs e)
    {
      Dispatcher.BeginInvoke(ShowPlaybackError);
    }

    private void ShowPlaybackError()
    {
      if (_playerControls == null)
      {
        return;
      }

      var queue = ((MediaPlayerDialogViewModel)DataContext).MediaQueue;

      if (_queueIndex >= queue.Count)
      {
        return;
      }

      PopupMessageView.ShowMessage("Playback error", $"VLC could not play {queue[_queueIndex].LocalPath}.", _playerControls);
      _playerControls?.Close();
    }

    private void MediaPlayer_PositionChanged(object? sender, MediaPlayerPositionChangedEventArgs e)
    {
      if (_playerControls != null)
      {
        _playerControls.SetPosition(e.Position);
        _playerControls.Length = videoView?.MediaPlayer?.Length ?? 0;
      }
    }

    private void _playerControls_PositionChanged(object? sender, MediaPlayerControls.PositionChangedEventArgs e)
    {
      if (videoView.MediaPlayer != null)
      {
        videoView.MediaPlayer.Position = (float)e.Value;
      }
    }

    private void _playerControls_PausePlayPressed(object? sender, EventArgs e)
    {
      if (videoView.MediaPlayer != null && videoView.MediaPlayer.IsPlaying)
      {
        videoView.MediaPlayer.Pause();
      }
      else
      {
        videoView.MediaPlayer?.Play();
      }
    }

    private void _playerControls_Closed(object? sender, EventArgs e)
    {
      if (DataContext is MediaPlayerDialogViewModel model)
      {
        model.CloseAction();
      }
    }

    protected override void OnClose()
    {
      if (_playerControls != null)
      {
        _playerControls.Closed -= _playerControls_Closed;
        _playerControls.PausePlayPressed -= _playerControls_PausePlayPressed;
        _playerControls.PositionChanged -= _playerControls_PositionChanged;
        _playerControls = null;
      }

      ((MediaPlayerDialogViewModel)DataContext).Position = _mediaEndReached
        ? 0f
        : videoView?.MediaPlayer?.Position ?? 0f;

      if (videoView?.MediaPlayer is { } player)
      {
        player.EndReached -= MediaPlayer_EndReached;
        player.EncounteredError -= MediaPlayer_EncounteredError;
        player.PositionChanged -= MediaPlayer_PositionChanged;
        player.Stop();
      }

      videoView?.MediaPlayer?.Dispose();
      videoView?.Dispose();

      base.OnClose();
    }
  }
}