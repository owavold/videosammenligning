using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using LibVLCSharp.Avalonia;
using LibVLCSharp.Shared;

namespace VideoSammenligning;

public class MainWindow : Window
{
    private readonly LibVLC _libVLC;
    private readonly MediaPlayer _player1;
    private readonly MediaPlayer _player2;
    private readonly VideoView _videoView1;
    private readonly VideoView _videoView2;

    private readonly TextBlock _label1;
    private readonly TextBlock _label2;
    private readonly TextBlock _timeLabel1;
    private readonly TextBlock _timeLabel2;
    private readonly TextBlock _offsetLabel;
    private readonly TextBlock _speedLabel;
    private readonly Slider _seekBar;
    private readonly Slider _speedSlider;
    private readonly Button _playBtn;
    private readonly TextBlock _masterTimeLabel;

    private bool _loaded1;
    private bool _loaded2;
    private double _offsetMs; // offset in ms: player2 time - player1 time
    private bool _userDraggingSeek;
    private DateTime _lastUserSeek = DateTime.MinValue;
    private readonly DispatcherTimer _syncTimer;

    public MainWindow()
    {
        Title = "TrønderTV - Videosammenligning";
        Width = 1400;
        Height = 800;
        Background = new SolidColorBrush(Color.Parse("#0e1116"));

        // --no-xlib finnes bare i X11-bygg av VLC. Sendes den til macOS- eller
        // Windows-bygg avviser libvlc_new hele opsjonslisten og returnerer null.
        _libVLC = OperatingSystem.IsLinux() ? new LibVLC("--no-xlib") : new LibVLC();
        _player1 = new MediaPlayer(_libVLC);
        _player2 = new MediaPlayer(_libVLC);

        _videoView1 = new VideoView { MediaPlayer = _player1 };
        _videoView2 = new VideoView { MediaPlayer = _player2 };

        _label1 = MakeLabel("Video 1 - klikk for å velge");
        _label2 = MakeLabel("Video 2 - klikk for å velge");
        _timeLabel1 = MakeSmallLabel("0:00.0");
        _timeLabel2 = MakeSmallLabel("0:00.0");
        _offsetLabel = MakeSmallLabel("Forskyvning: 0.00 s");
        _speedLabel = MakeSmallLabel("1.00x");
        _masterTimeLabel = MakeSmallLabel("0:00.0 / 0:00.0");

        _playBtn = MakeButton("▶ Spill", OnPlayPause);
        _seekBar = new Slider { Minimum = 0, Maximum = 1000, Value = 0, Foreground = new SolidColorBrush(Color.Parse("#4f9cf9")) };
        _speedSlider = new Slider { Minimum = 10, Maximum = 200, Value = 100, Width = 150, Foreground = new SolidColorBrush(Color.Parse("#34d399")) };

        // Track when user is dragging the seek bar
        _seekBar.AddHandler(PointerPressedEvent, (_, _) =>
        {
            _userDraggingSeek = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _seekBar.AddHandler(PointerReleasedEvent, (_, _) =>
        {
            _userDraggingSeek = false;
            _lastUserSeek = DateTime.UtcNow;
            SeekBoth(_seekBar.Value / 1000.0);
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _seekBar.AddHandler(PointerCaptureLostEvent, (_, _) =>
        {
            if (_userDraggingSeek)
            {
                _userDraggingSeek = false;
                _lastUserSeek = DateTime.UtcNow;
                SeekBoth(_seekBar.Value / 1000.0);
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // Also seek on value change while dragging for live preview
        _seekBar.PropertyChanged += (_, e) =>
        {
            if (e.Property.Name == "Value" && _userDraggingSeek)
            {
                _lastUserSeek = DateTime.UtcNow;
                SeekBoth(_seekBar.Value / 1000.0);
            }
        };

        _speedSlider.PropertyChanged += (_, e) =>
        {
            if (e.Property.Name == "Value")
            {
                var rate = (float)(_speedSlider.Value / 100.0);
                _player1.SetRate(rate);
                _player2.SetRate(rate);
                _speedLabel.Text = $"{rate:F2}x";
            }
        };

        BuildUI();

        // Sync timer: checks every 50ms and corrects drift
        _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _syncTimer.Tick += OnSyncTick;
        _syncTimer.Start();

        // Keyboard shortcuts
        KeyDown += OnKeyDown;
    }

    private void BuildUI()
    {
        var headerText = new TextBlock
        {
            Text = "🎬 Videosammenligning",
            FontSize = 16, FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(Color.Parse("#e6edf3")),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0)
        };

        var hintText = new TextBlock
        {
            Text = "Mellomrom: spill/pause · ←/→: bilde · S: synk nullstill",
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.Parse("#8b97a7")),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(10, 0)
        };

        var header = new DockPanel
        {
            Background = new SolidColorBrush(Color.Parse("#171c24")),
            Height = 44,
            Children = { headerText, hintText }
        };
        DockPanel.SetDock(headerText, Dock.Left);
        DockPanel.SetDock(hintText, Dock.Right);

        // Video panels
        var vid1Panel = MakeVideoPanel(_videoView1, _label1, _timeLabel1, 0);
        var vid2Panel = MakeVideoPanel(_videoView2, _label2, _timeLabel2, 1);

        var videoGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,8,*"),
            RowDefinitions = new RowDefinitions("*"),
            Margin = new Thickness(10),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        videoGrid.Children.Add(vid1Panel); Grid.SetColumn(vid1Panel, 0);
        videoGrid.Children.Add(vid2Panel); Grid.SetColumn(vid2Panel, 2);

        // Transport controls
        var backBtn = MakeButton("⏮", () => StepBoth(-1));
        var fwdBtn = MakeButton("⏭", () => StepBoth(1));
        var restartBtn = MakeButton("↺ Start", () => SeekBoth(0));

        var offsetMinus = MakeButton("−0,1s", () => AdjustOffset(-100));
        var offsetPlus = MakeButton("+0,1s", () => AdjustOffset(100));
        var offsetReset = MakeButton("Nullstill", () => { _offsetMs = 0; UpdateOffsetLabel(); });
        var offsetMinusBig = MakeButton("−1s", () => AdjustOffset(-1000));
        var offsetPlusBig = MakeButton("+1s", () => AdjustOffset(1000));

        var speedBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var sp in new[] { 0.1f, 0.25f, 0.5f, 1.0f, 2.0f })
        {
            var rate = sp;
            var btn = MakeButton($"{rate}x", () =>
            {
                _speedSlider.Value = rate * 100;
                _player1.SetRate(rate);
                _player2.SetRate(rate);
                _speedLabel.Text = $"{rate:F2}x";
            });
            speedBtns.Children.Add(btn);
        }

        var controls = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(10, 4),
            Children =
            {
                backBtn, _playBtn, fwdBtn, restartBtn,
                MakeSep(),
                offsetMinusBig, offsetMinus, _offsetLabel, offsetPlus, offsetPlusBig, offsetReset,
                MakeSep(),
                new TextBlock { Text = "Hastighet:", Foreground = new SolidColorBrush(Color.Parse("#8b97a7")), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8,0,4,0) },
                _speedSlider, _speedLabel,
                speedBtns,
            }
        };

        var seekPanel = new DockPanel { Margin = new Thickness(10, 2) };
        seekPanel.Children.Add(_masterTimeLabel);
        DockPanel.SetDock(_masterTimeLabel, Dock.Right);
        seekPanel.Children.Add(_seekBar);

        var footer = new StackPanel
        {
            Background = new SolidColorBrush(Color.Parse("#171c24")),
            Children = { seekPanel, controls }
        };

        var root = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(header);
        root.Children.Add(footer);
        root.Children.Add(videoGrid);

        Content = root;
    }

    private Border MakeVideoPanel(VideoView videoView, TextBlock label, TextBlock timeLabel, int index)
    {
        // Dedicated "Velg fil" button (VideoView swallows pointer events)
        var pickBtn = MakeButton($"Velg Video {index + 1}", async () => await PickVideo(index));
        pickBtn.FontSize = 14;
        pickBtn.Padding = new Thickness(16, 8);
        pickBtn.Background = new SolidColorBrush(Color.Parse("#4f9cf9"));
        pickBtn.Foreground = Brushes.White;

        var topBar = new DockPanel
        {
            Background = new SolidColorBrush(Color.Parse("#1f2630")),
        };
        DockPanel.SetDock(pickBtn, Dock.Right);
        topBar.Children.Add(pickBtn);
        topBar.Children.Add(label);

        // Navbar for per-video nudge
        var navBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 3,
            Background = new SolidColorBrush(Color.Parse("#1f2630")),
            Children =
            {
                MakeButton("−1s", () => NudgeOne(index, -1000)),
                MakeButton("−0,1s", () => NudgeOne(index, -100)),
                MakeButton("−0,01s", () => NudgeOne(index, -33)),
                timeLabel,
                MakeButton("+0,01s", () => NudgeOne(index, 33)),
                MakeButton("+0,1s", () => NudgeOne(index, 100)),
                MakeButton("+1s", () => NudgeOne(index, 1000)),
            }
        };

        // Ensure VideoView stretches to fill available space
        videoView.HorizontalAlignment = HorizontalAlignment.Stretch;
        videoView.VerticalAlignment = VerticalAlignment.Stretch;

        var stack = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(topBar, Dock.Top);
        DockPanel.SetDock(navBar, Dock.Bottom);
        stack.Children.Add(topBar);
        stack.Children.Add(navBar);
        stack.Children.Add(videoView);

        var border = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#171c24")),
            BorderBrush = new SolidColorBrush(Color.Parse("#2a323d")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = stack
        };

        // Enable drag and drop
        DragDrop.SetAllowDrop(border, true);
        border.AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            e.DragEffects = DragDropEffects.Copy;
            border.BorderBrush = new SolidColorBrush(Color.Parse("#4f9cf9"));
            border.BorderThickness = new Thickness(2);
        });
        border.AddHandler(DragDrop.DragLeaveEvent, (_, _) =>
        {
            border.BorderBrush = new SolidColorBrush(Color.Parse("#2a323d"));
            border.BorderThickness = new Thickness(1);
        });
        border.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            border.BorderBrush = new SolidColorBrush(Color.Parse("#2a323d"));
            border.BorderThickness = new Thickness(1);
            var files = e.Data.GetFiles();
            if (files != null)
            {
                foreach (var file in files)
                {
                    var path = file.Path.LocalPath;
                    if (!string.IsNullOrEmpty(path))
                    {
                        LoadVideoFromPath(index, path);
                        break;
                    }
                }
            }
        });

        return border;
    }

    private async Task PickVideo(int index)
    {
        var topLevel = GetTopLevel(this);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = $"Velg video {index + 1}",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Video") { Patterns = new[] { "*.mp4", "*.mkv", "*.avi", "*.mov", "*.webm", "*.ts", "*.flv", "*.wmv" } },
                FilePickerFileTypes.All
            }
        });

        if (files.Count == 0) return;
        LoadVideoFromPath(index, files[0].Path.LocalPath);
    }

    private void LoadVideoFromPath(int index, string path)
    {
        var player = index == 0 ? _player1 : _player2;
        var label = index == 0 ? _label1 : _label2;

        var media = new Media(_libVLC, path, FromType.FromPath);
        player.Media = media;

        label.Text = System.IO.Path.GetFileName(path);

        if (index == 0) _loaded1 = true;
        else _loaded2 = true;

        // Reset offset and seek both players to zero
        _offsetMs = 0;
        UpdateOffsetLabel();
        var otherPlayer = index == 0 ? _player2 : _player1;
        var otherLoaded = index == 0 ? _loaded2 : _loaded1;
        if (otherLoaded && otherPlayer.Length > 0)
        {
            otherPlayer.Time = 0;
        }

        // Play and pause on first frame so the video is visible immediately
        void OnPlaying(object? s, EventArgs args)
        {
            player.Playing -= OnPlaying;
            // Small delay to let the frame render, then pause at time 0
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                System.Threading.Thread.Sleep(150);
                player.SetPause(true);
                player.Time = 0;
                Dispatcher.UIThread.Post(() => _playBtn.Content = "▶ Spill");
            });
        }
        player.Playing += OnPlaying;
        player.Play();
    }

    private void OnPlayPause()
    {
        if (!_loaded1 && !_loaded2) return;

        if (IsPlaying())
        {
            if (_loaded1) _player1.Pause();
            if (_loaded2) _player2.Pause();
            _playBtn.Content = "▶ Spill";
        }
        else
        {
            // Synchronized start: start both as close together as possible
            if (_loaded1 && _loaded2)
            {
                // Ensure correct offset before playing
                var t1 = _player1.Time;
                var t2desired = t1 + (long)_offsetMs;
                if (Math.Abs(_player2.Time - t2desired) > 50)
                    _player2.Time = Math.Max(0, t2desired);

                _player1.Play();
                _player2.Play();
            }
            else if (_loaded1) _player1.Play();
            else if (_loaded2) _player2.Play();

            _playBtn.Content = "⏸ Pause";
        }
    }

    private bool IsPlaying()
    {
        return (_loaded1 && _player1.IsPlaying) || (_loaded2 && _player2.IsPlaying);
    }

    private void StepBoth(int direction)
    {
        if (_loaded1 && _player1.IsPlaying) _player1.Pause();
        if (_loaded2 && _player2.IsPlaying) _player2.Pause();
        _playBtn.Content = "▶ Spill";

        long stepMs = direction * 33; // ~1 frame at 30fps
        if (_loaded1)
            _player1.Time = Math.Max(0, _player1.Time + stepMs);
        if (_loaded2)
            _player2.Time = Math.Max(0, _player2.Time + stepMs);
    }

    private void SeekBoth(double fraction)
    {
        if (_loaded1 && _player1.Length > 0)
        {
            var t1 = (long)(fraction * _player1.Length);
            _player1.Time = Math.Max(0, Math.Min(_player1.Length, t1));
        }
        if (_loaded2 && _player2.Length > 0)
        {
            var t2 = (long)(fraction * _player2.Length + _offsetMs);
            _player2.Time = Math.Max(0, Math.Min(_player2.Length, t2));
        }
    }

    private void NudgeOne(int index, long deltaMs)
    {
        var player = index == 0 ? _player1 : _player2;
        var loaded = index == 0 ? _loaded1 : _loaded2;
        if (!loaded) return;

        if (player.IsPlaying) player.Pause();
        _playBtn.Content = "▶ Spill";
        player.Time = Math.Max(0, player.Time + deltaMs);

        // Recalculate offset from current positions
        if (_loaded1 && _loaded2)
        {
            _offsetMs = _player2.Time - _player1.Time;
            UpdateOffsetLabel();
        }
    }

    private void AdjustOffset(double deltaMs)
    {
        _offsetMs += deltaMs;
        UpdateOffsetLabel();

        // Apply offset: adjust player2 position
        if (_loaded1 && _loaded2)
        {
            var desired = _player1.Time + (long)_offsetMs;
            _player2.Time = Math.Max(0, desired);
        }
    }

    private void UpdateOffsetLabel()
    {
        var secs = _offsetMs / 1000.0;
        _offsetLabel.Text = $"Forskyvning: {(secs >= 0 ? "+" : "")}{secs:F2} s";
    }

    private void OnSyncTick(object? sender, EventArgs e)
    {
        // Don't overwrite seekbar while user is dragging or just finished dragging
        var recentSeek = (DateTime.UtcNow - _lastUserSeek).TotalMilliseconds < 300;

        // Update seek bar and time display
        if (_loaded1 && _player1.Length > 0)
        {
            if (!_userDraggingSeek && !recentSeek)
                _seekBar.Value = (double)_player1.Time / _player1.Length * 1000;
            _masterTimeLabel.Text = $"{FormatTime(_player1.Time)} / {FormatTime(_player1.Length)}";
            _timeLabel1.Text = FormatTime(_player1.Time);
        }
        if (_loaded2 && _player2.Length > 0)
        {
            _timeLabel2.Text = FormatTime(_player2.Time);
        }

        // Sync correction during playback: keep player2 locked to player1 + offset
        if (_loaded1 && _loaded2 && _player1.IsPlaying && _player2.IsPlaying)
        {
            var desired = _player1.Time + (long)_offsetMs;
            var drift = _player2.Time - desired;

            // If drift exceeds 80ms, correct it
            if (Math.Abs(drift) > 80)
            {
                _player2.Time = Math.Max(0, desired);
            }
        }

        // Update play button state
        _playBtn.Content = IsPlaying() ? "⏸ Pause" : "▶ Spill";
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space) { e.Handled = true; OnPlayPause(); }
        else if (e.Key == Key.Right) { e.Handled = true; StepBoth(1); }
        else if (e.Key == Key.Left) { e.Handled = true; StepBoth(-1); }
        else if (e.Key == Key.S) { e.Handled = true; _offsetMs = 0; UpdateOffsetLabel(); if (_loaded1 && _loaded2) _player2.Time = _player1.Time; }
    }

    private static string FormatTime(long ms)
    {
        var ts = TimeSpan.FromMilliseconds(ms);
        return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}.{ts.Milliseconds / 100}";
    }

    private static TextBlock MakeLabel(string text) => new()
    {
        Text = text,
        Foreground = new SolidColorBrush(Color.Parse("#e6edf3")),
        FontSize = 13, FontWeight = FontWeight.SemiBold,
        Padding = new Thickness(10, 6),
        Background = new SolidColorBrush(Color.Parse("#1f2630")),
        TextTrimming = TextTrimming.CharacterEllipsis,
    };

    private static TextBlock MakeSmallLabel(string text) => new()
    {
        Text = text,
        Foreground = new SolidColorBrush(Color.Parse("#34d399")),
        FontSize = 12, FontWeight = FontWeight.SemiBold,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(6, 0),
    };

    private static Button MakeButton(string text, Action onClick)
    {
        var btn = new Button
        {
            Content = text,
            Background = new SolidColorBrush(Color.Parse("#283140")),
            Foreground = new SolidColorBrush(Color.Parse("#e6edf3")),
            BorderBrush = new SolidColorBrush(Color.Parse("#2a323d")),
            Padding = new Thickness(8, 5),
            Margin = new Thickness(2),
            FontSize = 12,
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center,
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static Button MakeButton(string text, Func<Task> onClickAsync)
    {
        var btn = new Button
        {
            Content = text,
            Background = new SolidColorBrush(Color.Parse("#283140")),
            Foreground = new SolidColorBrush(Color.Parse("#e6edf3")),
            BorderBrush = new SolidColorBrush(Color.Parse("#2a323d")),
            Padding = new Thickness(8, 5),
            Margin = new Thickness(2),
            FontSize = 12,
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center,
        };
        btn.Click += async (_, _) => await onClickAsync();
        return btn;
    }

    private static Border MakeSep() => new()
    {
        Width = 1, Height = 24,
        Background = new SolidColorBrush(Color.Parse("#2a323d")),
        Margin = new Thickness(6, 0),
        VerticalAlignment = VerticalAlignment.Center
    };

    protected override void OnClosed(EventArgs e)
    {
        _syncTimer.Stop();
        _player1.Stop();
        _player2.Stop();
        _player1.Dispose();
        _player2.Dispose();
        _libVLC.Dispose();
        base.OnClosed(e);
    }
}
