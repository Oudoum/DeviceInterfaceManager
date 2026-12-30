using CommunityToolkit.Mvvm.ComponentModel;

namespace DeviceInterfaceManager.Models.Devices;

public partial class ComponentRuntimeState : ObservableObject
{
    public ComponentRuntimeState(int position)
    {
        Position = position;
        Name = position.ToString();
    }

    public int Position { get; }

    public string? Name { get; }

    [ObservableProperty]
    public partial bool IsSet { get; set; }

    [ObservableProperty]
    public partial double Value { get; set; }

    [ObservableProperty]
    public partial string? StringValue { get; set; }
}