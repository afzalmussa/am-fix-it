using System.IO;
using System.Windows;
using System.Windows.Threading;
using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Camera;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Licensing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;
using AMFixIt.Services;
using AMFixIt.ViewModels;
using AMFixIt.Views;
using AMFixIt.Windows.Bluetooth;
using AMFixIt.Windows.Camera;
using AMFixIt.Windows.Fixing;
using AMFixIt.Windows.Internet;
using AMFixIt.Windows.Licensing;
using AMFixIt.Windows.Microphone;
using AMFixIt.Windows.Platform;
using AMFixIt.Windows.Printing;
using AMFixIt.Windows.Privacy;
using AMFixIt.Windows.Sound;

namespace AMFixIt;

public partial class App : Application
{
    // Two copies fixing things at once would get in each other's way, so only one is allowed.
    // "Local" keeps it per signed-in account.
    private const string SingleInstanceName = @"Local\AMSoftware.FixIt.SingleInstance";

    private Mutex? _singleInstance;
    private IAppLog? _log;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var options = AppOptions.Parse(e.Args);
        if (options.HelperFor is { } name)
        {
            FixWithPermission(name);
            return;
        }

        _log = new FileAppLog(FileAppLog.DefaultDirectory, options.DryRun);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            _log.Info("A second copy was started while AM Fix It was already open. Closing the second copy.");
            MessageWindow.Show(
                null,
                "AM Fix It is already open",
                "AM Fix It is already running. Look for it on the taskbar at the bottom of your screen.");
            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown();
            return;
        }

        Start(options, _log);
    }

    private void Start(AppOptions options, IAppLog log)
    {
        log.Info($"{AppInfo.ProductName} {AppInfo.Version} started on {Environment.OSVersion.VersionString} " +
                  $"from {Environment.ProcessPath}. Dry run: {(options.DryRun ? "yes, nothing will be changed" : "no")}.");
        if (options.UnknownArguments.Count > 0)
        {
            log.Warning($"Ignored unrecognised command-line arguments: {string.Join(' ', options.UnknownArguments)}");
        }

        // Checking only reads. Nothing changes until the person clicks Fix and then says yes.
        var dialogs = new DialogService();
        var shell = new WindowsShell(log);

        // Checking a licence sends only the key, AM Software's Polar organisation id and a random label for this PC.
        // Nothing about the PC or what's wrong with it.
        var settings = AppSettings.LoadEmbedded();
        var polar = settings.Polar ?? new PolarSettings();
        var licence = new LicenceManager(
            new PolarLicenceService(PolarLicenceService.CreateHttpClient(polar), polar),
            new DpapiLicenceStore(AppPaths.Licence),
            log,
            DeveloperMode.IsOn());
        log.Info($"Licence: {licence.Current.State}.");
        dialogs.Licence = new LicenceViewModel(licence, dialogs, shell, settings);
        IProGate pro = options.DryRun ? new AlwaysPro() : new LicenceGate(licence);
        var sound = new WindowsSoundSystem(log);
        var permission = new PermissionHelper(Environment.ProcessPath ?? "AMFixIt.exe", log);
        var lastFix = new LastFix(AppPaths.LastFix, log);
        var history = new FixHistory(AppPaths.History, log);
        var soundScreen = new ProblemViewModel(
            new SoundProblem(sound, new SoundFixes(sound, permission, log, dryRun: options.DryRun), log),
            SoundActions.Make(new WindowsTestSound(), dialogs, shell, log),
            lastFix, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        var printers = new WindowsPrinterSystem(log);
        var printerProblem = new PrinterProblem(printers, new PrinterFixes(printers, permission, log, dryRun: options.DryRun), log);
        var printerScreen = new ProblemViewModel(printerProblem, PrinterActions.Make(printerProblem, printers, shell, log), lastFix, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        var net = new WindowsNetSystem(log);
        var netScreen = new ProblemViewModel(new NetProblem(net, new NetFixes(net, permission, log, dryRun: options.DryRun), log), NetActions.Make(shell, () =>
        {
            if (!pro.IsPro)
            {
                log.Info("The person clicked Watch the Wi-Fi, which needs Pro.");
                dialogs.ShowLicence();
                return;
            }

            dialogs.ShowWifiWatch(new WifiWatchViewModel(net, dialogs, log, ProblemViewModel.WindowsName));
        }), lastFix, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        var camera = new WindowsCameraSystem(log);
        var cameraScreen = new ProblemViewModel(new CameraProblem(camera, new CameraFixes(camera, permission, log, dryRun: options.DryRun), log), CameraActions.Make(shell), lastFix, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        var micPrivacy = new WindowsPrivacySwitches(WindowsPrivacySwitches.Microphone, WindowsPrivacySwitches.MicrophonePolicy, log);
        var mic = new WindowsMicSystem(sound, micPrivacy, log);
        var micScreen = new ProblemViewModel(new MicProblem(mic, new MicFixes(sound, micPrivacy, permission, log, dryRun: options.DryRun), log), MicActions.Make(shell), lastFix, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        var bluetooth = new WindowsBluetoothSystem(log);
        var bluetoothScreen = new ProblemViewModel(new BluetoothProblem(bluetooth, permission, log, dryRun: options.DryRun), BluetoothActions.Make(shell), lastFix, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        var screens = new[] { soundScreen, printerScreen, netScreen, cameraScreen, micScreen, bluetoothScreen };

        var window = new MainWindow
        {
            DataContext = new MainViewModel(log, shell, options,
            [
                new(FixText.Problems.Sound, FixText.Problems.SoundDescription, soundScreen),
                new(FixText.Problems.Printer, FixText.Problems.PrinterDescription, printerScreen),
                new(FixText.Problems.Internet, FixText.Problems.InternetDescription, netScreen),
                new(FixText.Problems.Camera, FixText.Problems.CameraDescription, cameraScreen),
                new(FixText.Problems.Microphone, FixText.Problems.MicrophoneDescription, micScreen, ProOnly: true),
                new(FixText.Problems.Bluetooth, FixText.Problems.BluetoothDescription, bluetoothScreen, ProOnly: true),
            ], licence, dialogs, settings, new HistoryViewModel(history, screens, log)),
        };
        MainWindow = window;
        window.Closing += (_, args) =>
        {
            // A fix with permission finishes on its own, but the window should still say how it went.
            if (screens.Any(s => s.IsBusy) && !dialogs.Confirm("Close AM Fix It?", "A fix is still running. If you close now, you won't see whether it worked.", "Close anyway", "Keep it open"))
            {
                args.Cancel = true;
            }
        };
        ((MainViewModel)window.DataContext).FollowLicence();
        window.ContentRendered += async (_, _) => await ((MainViewModel)window.DataContext).CheckLicenceInBackground();
        window.Show();
    }

    /// <summary>
    /// This copy was started by one whose window is open, with administrator rights, to do one fix. It has no window of
    /// its own, sends its log to the other copy and closes when it's done.
    /// </summary>
    private async void FixWithPermission(string name)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            await PermissionHelper.RunAsync(name);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or UnauthorizedAccessException)
        {
            // The window has gone, so there's nobody to fix for and nobody to tell.
        }

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _log?.Info($"{AppInfo.ProductName} closed.");
        if (_singleInstance is not null)
        {
            _singleInstance.ReleaseMutex();
            _singleInstance.Dispose();
        }

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _log?.Error("Something unexpected went wrong.", e.Exception);
        e.Handled = true;
        MessageWindow.Show(
            MainWindow is { IsVisible: true } ? MainWindow : null,
            "Something went wrong",
            "AM Fix It ran into a problem it didn't expect. Click Check again to see where things stand. " +
            "The details have been saved in the log, which you can open with \"View log\" at the bottom of the window.");
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e) =>
        _log?.Error("A serious error closed the app.", e.ExceptionObject as Exception);

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _log?.Error("A background task failed.", e.Exception);
        e.SetObserved();
    }
}
