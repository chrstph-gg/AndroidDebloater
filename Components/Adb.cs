using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace AndroidDebloater.Components;

public enum DeviceState { None, Connected, Unauthorized, Offline, Multiple }

public record DeviceInfo(DeviceState State, string Model = "", string Manufacturer = "", string AndroidVersion = "");

public static class Adb
{
    private static string? _path;

    private static string AdbPath => _path ??= FindAdb();

    private static string FindAdb()
    {
        var (folder, file) = OperatingSystem.IsWindows() ? ("windows", "adb.exe")
            : OperatingSystem.IsMacOS() ? ("macos", "adb")
            : ("linux", "adb");

        var path = Path.Combine(AppContext.BaseDirectory, "Components", "adb", folder, file);
        if (!File.Exists(path))
            throw new FileNotFoundException("ADB binary not found: " + path);

        // The executable bit can get lost when the app is copied or unpacked.
        if (!OperatingSystem.IsWindows())
        {
            var mode = File.GetUnixFileMode(path);
            if (!mode.HasFlag(UnixFileMode.UserExecute))
            {
                try
                {
                    File.SetUnixFileMode(path, mode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
                }
                catch (UnauthorizedAccessException) { }
            }
        }

        return path;
    }

    public static async Task<(int ExitCode, string Output)> RunAsync(params string[] args)
    {
        var info = new ProcessStartInfo(AdbPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        using var process = Process.Start(info)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        var output = (await stdout + "\n" + await stderr).Trim();
        return (process.ExitCode, output);
    }

    public static async Task<DeviceInfo> GetDeviceAsync()
    {
        var (_, output) = await RunAsync("devices");

        // Skip the header and daemon messages like "* daemon started successfully".
        var devices = Lines(output)
            .Where(l => !l.StartsWith("List of") && !l.StartsWith('*'))
            .Select(l => l.Split((char[])['\t', ' '], StringSplitOptions.RemoveEmptyEntries))
            .Where(p => p.Length >= 2)
            .ToList();

        if (devices.Count == 0) return new DeviceInfo(DeviceState.None);
        if (devices.Count > 1) return new DeviceInfo(DeviceState.Multiple);

        switch (devices[0][1])
        {
            case "device":
                break;
            case "unauthorized":
                return new DeviceInfo(DeviceState.Unauthorized);
            default:
                return new DeviceInfo(DeviceState.Offline);
        }

        var model = await GetPropAsync("ro.product.model");
        var manufacturer = await GetPropAsync("ro.product.manufacturer");
        var version = await GetPropAsync("ro.build.version.release");
        return new DeviceInfo(DeviceState.Connected, model, manufacturer, version);
    }

    private static async Task<string> GetPropAsync(string name) => (await RunAsync("shell", "getprop", name)).Output;

    public static async Task<HashSet<string>> GetInstalledPackagesAsync() =>
        ParsePackages((await RunAsync("shell", "pm", "list", "packages")).Output);

    // Packages removed with "pm uninstall --user 0" are still on the system partition,
    // so they show up with -u but not in the regular list.
    public static async Task<List<string>> GetRemovedPackagesAsync()
    {
        var all = ParsePackages((await RunAsync("shell", "pm", "list", "packages", "-u")).Output);
        var installed = await GetInstalledPackagesAsync();
        all.ExceptWith(installed);
        return all.Order().ToList();
    }

    public static async Task<(bool Ok, string Output)> UninstallAsync(string package)
    {
        var (code, output) = await RunAsync("shell", "pm", "uninstall", "--user", "0", package);
        return (code == 0 && output.Contains("Success"), output);
    }

    public static async Task<(bool Ok, string Output)> RestoreAsync(string package)
    {
        var (code, output) = await RunAsync("shell", "cmd", "package", "install-existing", package);
        return (code == 0 && output.Contains("installed for user"), output);
    }

    private static HashSet<string> ParsePackages(string output) =>
        Lines(output)
            .Where(l => l.StartsWith("package:"))
            .Select(l => l["package:".Length..])
            .ToHashSet();

    private static IEnumerable<string> Lines(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
