using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DeviceInterfaceManager.Models;

public partial class DigitFormatting : ObservableObject
{
    [JsonConstructor]
    public DigitFormatting()
    {
        
    }

    public DigitFormatting(int digit)
    {
        Digit = digit;
    }

    public int Digit { get; set; }

    [ObservableProperty]
    public partial bool IsDigitChecked { get; set; }

    [ObservableProperty]
    public partial bool IsDecimalPointChecked { get; set; }
}