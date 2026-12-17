using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FrameForge.Core.Optimization;

namespace FrameForge.App.ViewModels;

public sealed partial class SettingChangeViewModel : ObservableObject
{
    private readonly Action _onInclusionChanged;

    [ObservableProperty]
    private bool _isIncluded;

    public SettingChangeViewModel(SettingChange model, Action onInclusionChanged)
    {
        Model = model;
        _onInclusionChanged = onInclusionChanged;
        _isIncluded = model.IsChanged;
    }

    public SettingChange Model { get; }
    public string Key => Model.Key;
    public string DisplayName => Model.DisplayName;
    public string Category => Model.Category;
    public string? CurrentValue => Model.CurrentValue;
    public string RecommendedValue => Model.RecommendedValue;
    public string CurrentDisplayValue => Model.CurrentDisplayValue;
    public string RecommendedDisplayValue => Model.RecommendedDisplayValue;
    public bool IsChanged => Model.IsChanged;

    public string RawTooltip => $"{Key}: {CurrentValue ?? "unset"} → {RecommendedValue}";

    [RelayCommand]
    private void ToggleIncluded()
    {
        if (IsChanged)
        {
            IsIncluded = !IsIncluded;
        }
    }

    partial void OnIsIncludedChanged(bool value) => _onInclusionChanged();
}