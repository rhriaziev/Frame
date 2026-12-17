using System.Diagnostics;
using System.IO;
using FrameForge.Core.Games;
using Microsoft.Win32;

namespace FrameForge.App.Services;

public interface IDialogService
{
    string? PickConfigFile(string? initialPath, ConfigFormat format);
}

public interface IShellService
{
    void OpenFolderForFile(string filePath);
}

public sealed class WpfDialogService : IDialogService
{
    public string? PickConfigFile(string? initialPath, ConfigFormat format)
    {
        var filter = format switch
        {
            ConfigFormat.Xml => "XML Config (*.xml)|*.xml|All Files (*.*)|*.*",
            ConfigFormat.Json => "JSON Config (*.json)|*.json|All Files (*.*)|*.*",
            ConfigFormat.Ini => "INI / Settings (*.ini;*.settings)|*.ini;*.settings|All Files (*.*)|*.*",
            ConfigFormat.Cfg => "CFG Config (*.cfg)|*.cfg|All Files (*.*)|*.*",
            ConfigFormat.ValveKeyValues => "Valve Video Config (*.txt;*.vcfg)|*.txt;*.vcfg|All Files (*.*)|*.*",
            _ => "All Files (*.*)|*.*"
        };

        var dialog = new OpenFileDialog
        {
            Title = "Select Game Configuration File",
            Filter = filter,
            CheckFileExists = true
        };

        if (!string.IsNullOrWhiteSpace(initialPath))
        {
            var directory = File.Exists(initialPath) ? Path.GetDirectoryName(initialPath) : initialPath;
            if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
            {
                dialog.InitialDirectory = directory;
            }
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}

public sealed class WindowsShellService : IShellService
{
    public void OpenFolderForFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        var directory = File.Exists(filePath) ? Path.GetDirectoryName(filePath) : filePath;
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = File.Exists(filePath) ? $"/select,\"{filePath}\"" : $"\"{directory}\"",
            UseShellExecute = true
        });
    }
}
