using System.Windows;
using System.Windows.Input;
using AudioDeckStarter.Models;
using AudioDeckStarter.Services;
using AudioDeckStarter.ViewModels;
using System.Windows.Threading;
namespace AudioDeckStarter;

public partial class MainWindow : Window
{
    private readonly AudioService _audioService = new();
    private readonly AppSettingsService _settingsService = new();
    private readonly AudioMirrorService _mirrorService;
    private readonly HotkeyService _hotkeyService = new();
    private MainViewModel _viewModel = null!;
    private System.Windows.Forms.NotifyIcon? _notifyIcon;
    private readonly DispatcherTimer _audioRefreshTimer = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    public MainWindow()
    {
        InitializeComponent();

        _mirrorService = new AudioMirrorService(_audioService);
        var settings = _settingsService.Load();
        _viewModel = new MainViewModel(_audioService, _mirrorService, _settingsService, settings);
        _viewModel.SettingsRequested += OpenSettings;
        DataContext = _viewModel;
        _audioRefreshTimer.Tick += (_, _) => _viewModel.RefreshLiveAudioState();
        _viewModel.Devices.CollectionChanged += (_, _) =>
        {
            Dispatcher.BeginInvoke(new Action(AdjustWidthToVisibleDevices));
        };
        Topmost = settings.AlwaysOnTop;

        SourceInitialized += (_, _) => RegisterHotkey(settings);
        Loaded += (_, _) =>
        {
            CreateTrayIcon();
            AdjustWidthToVisibleDevices();

            _viewModel.RefreshLiveAudioState();
            _audioRefreshTimer.Start();
        };
        Closed += (_, _) => Cleanup();
    }

    private const double DeviceColumnWidth = 340;
    private const double WindowExtraWidth = 2;

    private void AdjustWidthToVisibleDevices()
    {
        if (_viewModel is null)
            return;

        var deviceCount = Math.Max(1, _viewModel.Devices.Count);

        var desiredWidth = deviceCount * DeviceColumnWidth + WindowExtraWidth;

        desiredWidth = Math.Max(MinWidth, desiredWidth);
        desiredWidth = Math.Min(MaxWidth, desiredWidth);

        Width = desiredWidth;

    }
    private void OpenSettings()
    {
        var vm = new SettingsViewModel(_audioService, _viewModel.Settings);
        var window = new SettingsWindow(vm)
        {
            Owner = this
        };

        if (window.ShowDialog() == true)
        {
            var newSettings = vm.ToSettings(_viewModel.Settings);
            _viewModel.ReplaceSettings(newSettings);
            Topmost = newSettings.AlwaysOnTop;
            RegisterHotkey(newSettings);
            AdjustWidthToVisibleDevices();
        }
    }

    private void RegisterHotkey(AppSettings settings)
    {
        try
        {
            _hotkeyService.Register(this, settings.HotkeyModifiers, settings.HotkeyVirtualKey, BringToFront);
            _viewModel.Status = "Hotkey registrata";
        }
        catch (Exception ex)
        {
            _viewModel.Status = ex.Message;
        }
    }

    private void BringToFront()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = _viewModel.Settings.AlwaysOnTop;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized)
            Hide();
    }

    private void CreateTrayIcon()
    {
        _notifyIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "AudioDeck",
            Visible = true,
            ContextMenuStrip = new System.Windows.Forms.ContextMenuStrip()
        };

        _notifyIcon.DoubleClick += (_, _) => BringToFront();
        _notifyIcon.ContextMenuStrip.Items.Add("Apri", null, (_, _) => BringToFront());
        _notifyIcon.ContextMenuStrip.Items.Add("Esci", null, (_, _) => Close());
    }

    private void Cleanup()
    {
        _audioRefreshTimer.Stop();
        _hotkeyService.Dispose();
        _mirrorService.Dispose();
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }
    private void HeaderDrag_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        OpenSettings();
    }
}
