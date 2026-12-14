using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndroidDebloater.Components;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public enum Page { Easy, Pro, Restore }

public partial class MainViewModel : ObservableObject
{
    private readonly DispatcherTimer _deviceTimer;
    private bool _checkingDevice;

    public MainViewModel()
    {
        Catalog = PackageCatalog.Load();
        Easy = new EasyViewModel(this);
        Pro = new ProViewModel(this);
        Restore = new RestoreViewModel(this);

        _deviceTimer = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Background, async (_, _) => await CheckDeviceAsync());
        _deviceTimer.Start();
        _ = CheckDeviceAsync();
    }

    public PackageCatalog Catalog { get; }
    public EasyViewModel Easy { get; }
    public ProViewModel Pro { get; }
    public RestoreViewModel Restore { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected), nameof(DeviceTitle), nameof(DeviceSubtitle))]
    public partial DeviceInfo Device { get; set; } = new(DeviceState.None);

    public bool IsConnected => Device.State == DeviceState.Connected;

    public string DeviceTitle => Device.State switch
    {
        DeviceState.Connected => Device.Model,
        DeviceState.Unauthorized => "Waiting for authorization",
        DeviceState.Offline => "Device offline",
        DeviceState.Multiple => "More than one device",
        _ => "No device connected"
    };

    public string DeviceSubtitle => Device.State switch
    {
        DeviceState.Connected => $"{Device.Manufacturer} · Android {Device.AndroidVersion}",
        DeviceState.Unauthorized => "Allow USB debugging on your phone",
        DeviceState.Offline => "Reconnect the cable or restart USB debugging",
        DeviceState.Multiple => "Please connect only one device",
        _ => "Connect your phone with USB debugging enabled"
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEasy), nameof(IsPro), nameof(IsRestore))]
    public partial Page Page { get; set; }

    public bool IsEasy { get => Page == Page.Easy; set { if (value) Page = Page.Easy; } }
    public bool IsPro { get => Page == Page.Pro; set { if (value) Page = Page.Pro; } }
    public bool IsRestore { get => Page == Page.Restore; set { if (value) Page = Page.Restore; } }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial string ProgressText { get; set; } = "";

    [ObservableProperty]
    public partial string Log { get; set; } = "";

    [ObservableProperty]
    public partial bool IsLogOpen { get; set; }

    [ObservableProperty]
    public partial bool IsHelpOpen { get; set; }

    [ObservableProperty]
    public partial ConfirmationViewModel? Confirmation { get; set; }

    [RelayCommand]
    private void ToggleLog() => IsLogOpen = !IsLogOpen;

    [RelayCommand]
    private void ToggleHelp() => IsHelpOpen = !IsHelpOpen;

    [RelayCommand]
    private void ClearLog() => Log = "";

    public PackageItem CreateItem(string package, bool isUserApp, bool isDisabled = false) =>
        new(package, Catalog.RiskOf(package), isUserApp, isDisabled);

    public void AppendLog(string line) => Log = Log.Length == 0 ? line : Log + "\n" + line;

    partial void OnPageChanged(Page value) => _ = LoadCurrentPageAsync();

    private async Task LoadCurrentPageAsync()
    {
        if (!IsConnected) return;
        if (Page == Page.Pro && !Pro.IsLoaded) await Pro.LoadAsync();
        if (Page == Page.Restore && !Restore.IsLoaded) await Restore.LoadAsync();
    }

    private async Task CheckDeviceAsync()
    {
        if (_checkingDevice || IsBusy) return;
        _checkingDevice = true;
        try
        {
            var device = await Adb.GetDeviceAsync();
            if (device == Device) return;

            Device = device;
            Pro.Reset();
            Restore.Reset();
            if (device.State == DeviceState.Connected)
            {
                Easy.PreselectManufacturer(device.Manufacturer);
                await LoadCurrentPageAsync();
            }
        }
        catch (Exception e)
        {
            _deviceTimer.Stop();
            AppendLog(e.Message);
            IsLogOpen = true;
        }
        finally
        {
            _checkingDevice = false;
        }
    }

    public async Task ConfirmAndUninstallAsync(List<PackageItem> items)
    {
        if (items.Count == 0) return;

        Confirmation = new ConfirmationViewModel(items);
        var confirmed = await Confirmation.Result;
        Confirmation = null;

        if (confirmed)
            await RunBatchAsync("Removing", items.Where(i => i.IsChecked).Select(i => i.Name).ToList(), Adb.UninstallAsync);
    }

    public async Task RunBatchAsync(string verb, List<string> packages, Func<string, Task<(bool Ok, string Message)>> action)
    {
        if (packages.Count == 0) return;

        IsBusy = true;
        IsLogOpen = true;
        Progress = 0;
        var succeeded = 0;
        AppendLog($"{verb} {packages.Count} package(s)");

        for (var i = 0; i < packages.Count; i++)
        {
            var package = packages[i];
            ProgressText = $"{verb} {package}";
            try
            {
                var (ok, message) = await action(package);
                if (ok)
                {
                    succeeded++;
                    AppendLog($"  {message,-9}{package}");
                }
                else
                {
                    AppendLog($"  {"Failed",-9}{package}  ({message.ReplaceLineEndings(" ")})");
                }
            }
            catch (Exception e)
            {
                AppendLog($"  {"Failed",-9}{package}  ({e.Message})");
            }
            Progress = (i + 1) * 100.0 / packages.Count;
        }

        AppendLog($"Done. {succeeded} of {packages.Count} succeeded.\n");
        ProgressText = "";
        IsBusy = false;

        // The package lists changed on the device.
        Pro.Reset();
        Restore.Reset();
        await LoadCurrentPageAsync();
    }
}
