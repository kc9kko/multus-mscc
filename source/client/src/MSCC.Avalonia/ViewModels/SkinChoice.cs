using CommunityToolkit.Mvvm.ComponentModel;

namespace MSCC.Avalonia.ViewModels;

/// <summary>One custom skin button on the SETTINGS list.</summary>
public partial class SkinChoice : ObservableObject
{
    public SkinChoice(string name, string tag)
    {
        Name = name;
        Tag = tag;
    }

    public string Name { get; }
    public string Tag { get; }

    [ObservableProperty] private bool _isSelected;
}
