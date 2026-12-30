using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceInterfaceManager.Models;
using DeviceInterfaceManager.Models.FlightSim.MSFS.PMDG;
using DeviceInterfaceManager.Models.Modifiers;
using DeviceInterfaceManager.Services.Devices;

namespace DeviceInterfaceManager.ViewModels;

public partial class OutputCreatorViewModel : BaseCreatorViewModel, IOutputCreator
{
    private readonly IOutputCreator _outputCreator;

    public OutputCreatorViewModel(IDeviceService deviceService, IOutputCreator outputCreator, IReadOnlyCollection<OutputCreator> outputCreators, IEnumerable<IPrecondition>? preconditions)
        : base(deviceService, outputCreators, preconditions)
    {
        _outputCreator = outputCreator;
        Description = outputCreator.Description;
        OutputType = outputCreator.OutputType;
        Components = GetComponents(OutputType);
        if (outputCreator.Outputs?.Length > 1)
        {
            OutputsCollection = [.. outputCreator.Outputs];
            Position = 0;
        }

        if (outputCreator.Outputs?.Length > 0)
        {
            Output = Components?.FirstOrDefault(x => x == outputCreator.Outputs[^1]);
        }

        DataType = outputCreator.DataType;
        Data = outputCreator.Data;
        SearchPmdgData = Data;
        Unit = outputCreator.Unit;
        ModifiersCollection = [.. outputCreator.Modifiers ?? []];
        Display = outputCreator.Display?.Clone() ?? new Display();
    }

    public override Precondition[]? Copy()
    {
        _outputCreator.Description = GetDescription();
        _outputCreator.OutputType = OutputType;
        _outputCreator.Outputs = OutputsCollection.Count switch
        {
            > 0 => [.. OutputsCollection],
            0 => GetOutputs(),
            _ => _outputCreator.Outputs
        };
        _outputCreator.DataType = DataType;
        _outputCreator.Data = Data;
        _outputCreator.Unit = Unit;
        _outputCreator.Modifiers = ModifiersCollection.Count switch
        {
            > 0 => [.. ModifiersCollection],
            0 => null,
            _ => _outputCreator.Modifiers
        }; 
        _outputCreator.Display = IsDisplay ? Display : null;
        return base.Copy();
    }

    private int[]? GetOutputs()
    {
        if (Output is null)
        {
            return null;
        }

        return [Output.Value];
    }

    private string? GetDescription()
    {
        if (!string.IsNullOrEmpty(Description))
        {
            return Description;
        }

        if (Data is null)
        {
            return Data;
        }

        if (Unit is not null)
        {
            return Data + " [" + Unit + "]";
        }

        return Data;
    }

    public string? Description { get; set; }

    [ObservableProperty]
    public partial string? OutputType { get; set; }

    partial void OnOutputTypeChanged(string? value)
    {
        switch (value)
        {
            case ProfileCreatorModel.Led:
            case ProfileCreatorModel.Dataline:
            case ProfileCreatorModel.Analog:
                Components = GetComponents(value);
                IsDisplay = false;
                break;

            case ProfileCreatorModel.SevenSegment:
                Components = GetComponents(value);
                IsDisplay = true;
                break;
        }
    }

    private IEnumerable<int>? GetComponents(string? value)
    {
        return value switch
        {
            ProfileCreatorModel.Led => DeviceService.Outputs?.Led.Components.Keys,
            ProfileCreatorModel.Dataline => DeviceService.Outputs?.Dataline.Components.Keys,
            ProfileCreatorModel.SevenSegment => DeviceService.Outputs?.SevenSegment.Components.Keys,
            ProfileCreatorModel.Analog => DeviceService.Outputs?.Analog.Components.Keys,
            _ => null,
        };
    }

    [ObservableProperty]
    public partial bool IsDisplay { get; set; }

    public static string[] OutputTypes => [ProfileCreatorModel.Led, ProfileCreatorModel.Dataline, ProfileCreatorModel.SevenSegment, ProfileCreatorModel.Analog];

    [ObservableProperty]
    public partial IEnumerable<int>? Components { get; set; }

    [ObservableProperty]
    public partial int? Output { get; set; }

    partial void OnOutputChanged(int? value)
    {
        Position = value;
        if (value is null)
        {
            return;
        }

        int position = value.Value;
        switch (OutputType)
        {
            case ProfileCreatorModel.Led:
                Task.Run(async () => await DeviceService.SetLedAsync(position, false));
                break;

            case ProfileCreatorModel.Dataline:
                Task.Run(async () => await DeviceService.SetDatalineAsync(position, false));
                break;

            case ProfileCreatorModel.SevenSegment:
                Task.Run(async () => await DeviceService.SetSevenSegmentAsync(position, " "));
                break;

            case ProfileCreatorModel.Analog:
                Task.Run(async () => await DeviceService.SetAnalogAsync(position, 0));
                break;
        }
    }

    public int[]? Outputs { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<int> OutputsCollection { get; set; } = [];

    [RelayCommand]
    private void RemoveOutputs(IList list)
    {
        List<int> outputs = [..list.Cast<int>()];
        foreach (int output in outputs)
        {
            OutputsCollection.Remove(output);
        }

        if (OutputsCollection.Count > 0)
        {
            Position = OutputsCollection[^1];
        }
    }

    [ObservableProperty]
    public partial int? Position { get; set; }

    [RelayCommand]
    private void AddOutput()
    {
        if (Output is null || OutputsCollection.Contains(Output.Value))
        {
            return;
        }

        OutputsCollection.Add(Output.Value);
        OutputsCollection = [.. OutputsCollection.Order()];
        Position = Output;
    }

    public string? DataType
    {
        get;
        set
        {
            IsMsfsSimConnect = value switch
            {
                ProfileCreatorModel.MsfsSimConnect => true,
                ProfileCreatorModel.Pmdg737 => false,
                ProfileCreatorModel.Pmdg777 => false,
                ProfileCreatorModel.Dim => false,
                _ => IsMsfsSimConnect
            };

            switch (value)
            {
                case ProfileCreatorModel.MsfsSimConnect:
                    IsMsfsSimConnect = true;
                    break;

                case ProfileCreatorModel.Pmdg737:
                    IsPmdg737 = true;
                    break;

                case ProfileCreatorModel.Pmdg777:
                    IsPmdg777 = true;
                    break;

                case ProfileCreatorModel.Dim:
                    IsDim = true;
                    break;
            }

            field = value;
        }
    }

    [ObservableProperty]
    public partial bool IsMsfsSimConnect { get; set; }

    partial void OnIsMsfsSimConnectChanged(bool value)
    {
        if (!value)
        {
            return;
        }

        DataType = ProfileCreatorModel.MsfsSimConnect;
        OnMsfsSimConnectChanged();
        IsDim = false;
    }

    private void OnMsfsSimConnectChanged()
    {
        IsPmdg737 = false;
        IsPmdg777 = false;
        IsPmdg = false;
        SearchPmdgData = null;
        Data = null;
        Unit = null;
    }

    [ObservableProperty]
    public partial bool IsPmdg { get; set; }

    [ObservableProperty]
    public partial bool IsPmdg737 { get; set; }

    partial void OnIsPmdg737Changed(bool value)
    {
        if (!value)
        {
            return;
        }

        DataType = ProfileCreatorModel.Pmdg737;
        OnPmdgChanged();
        PmdgDataEnumerable = typeof(B737.Data).GetFields().Select(field => field.Name);
    }

    [ObservableProperty]
    public partial bool IsPmdg777 { get; set; }

    partial void OnIsPmdg777Changed(bool value)
    {
        if (!value)
        {
            return;
        }

        DataType = ProfileCreatorModel.Pmdg777;
        OnPmdgChanged();
        PmdgDataEnumerable = typeof(B777.Data).GetFields().Select(field => field.Name);
    }

    private void OnPmdgChanged()
    {
        IsMsfsSimConnect = false;
        IsDim = false;
        IsPmdg = true;
        Data = null;
        Unit = null;
        SearchPmdgData = null;
    }

    [ObservableProperty]
    public partial bool IsDim { get; set; }

    partial void OnIsDimChanged(bool value)
    {
        if (!value)
        {
            return;
        }

        DataType = ProfileCreatorModel.Dim;
        IsMsfsSimConnect = false;
        OnMsfsSimConnectChanged();
        Data = null;
        Unit = null;
    }


    [ObservableProperty]
    public partial string? Data { get; set; }

    partial void OnDataChanged(string? value)
    {
        if (value == string.Empty)
        {
            Data = null;
        }

        if (!(DataType == ProfileCreatorModel.Pmdg737 | DataType == ProfileCreatorModel.Pmdg747 | DataType == ProfileCreatorModel.Pmdg777))
        {
            return;
        }

        OnPropertyChanged(nameof(PmdgDataArrayIndices));
        Unit = PmdgDataArrayIndices.FirstOrDefault();
    }

    [ObservableProperty]
    public partial string? Unit { get; set; }

    partial void OnUnitChanged(string? value)
    {
        if (value == string.Empty)
        {
            Unit = null;
        }
    }

    [ObservableProperty]
    public partial string? SearchPmdgData { get; set; }

    [ObservableProperty]
    public partial IEnumerable<string?>? PmdgDataEnumerable { get; set; }

    public string?[] PmdgDataArrayIndices => GetPmdgDataArrayIndices();

    private string?[] GetPmdgDataArrayIndices()
    {
        if (string.IsNullOrEmpty(Data))
        {
            return [];
        }

        if (IsPmdg737 && typeof(B737.Data).GetField(Data)?.GetCustomAttribute<MarshalAsAttribute>() is { } attribute1 && attribute1.Value != UnmanagedType.ByValTStr && attribute1.SizeConst is var size1)
        {
            return [.. Enumerable.Range(0, size1).Select(i => i.ToString())];
        }

        if (IsPmdg777 && typeof(B777.Data).GetField(Data)?.GetCustomAttribute<MarshalAsAttribute>() is { } attribute2 && attribute2.Value != UnmanagedType.ByValTStr && attribute2.SizeConst is var size2)
        {
            return [.. Enumerable.Range(0, size2).Select(i => i.ToString())];
        }

        return [];
    }

    public IModifier[]? Modifiers { get; set; }

    public ObservableCollection<IModifier> ModifiersCollection { get; set; }

    [RelayCommand]
    private void AddModifier(string type)
    {
        IModifier modifier;
        switch (type)
        {
            case nameof(Transformation):
                modifier = new Transformation();
                break;

            case nameof(Comparison):
                modifier = new Comparison();
                break;

            case nameof(Interpolation):
                modifier = new Interpolation();
                break;

            case nameof(Padding):
                modifier = new Padding();
                break;

            case nameof(Inserting):
                modifier = new Inserting();
                break;

            case nameof(Substring):
                modifier = new Substring();
                break;

            case nameof(Blinking):
                modifier = new Blinking();
                break;

            default:
                return;
        }

        ModifiersCollection.Add(modifier);
        modifier.PropertyChanged += OnModifierOrDisplayPropertyChanged;
        SetFinalValue();
    }

    [RelayCommand]
    private void RemoveModifier(IModifier modifier)
    {
        ModifiersCollection.Remove(modifier);
        modifier.PropertyChanged -= OnModifierOrDisplayPropertyChanged;
        SetFinalValue();
    }

    [ObservableProperty]
    public partial Display? Display { get; set; }

    partial void OnDisplayChanging(Display? oldValue, Display? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.PropertyChanged -= OnModifierOrDisplayPropertyChanged;
            oldValue.Digits.CollectionChanged -= DigitsOnCollectionChanged;
            foreach (DigitFormatting digit in oldValue.Digits)
            {
                digit.PropertyChanged -= OnModifierOrDisplayPropertyChanged;
            }
        }

        if (newValue is not null)
        {
            newValue.PropertyChanged += OnModifierOrDisplayPropertyChanged;
            newValue.Digits.CollectionChanged += DigitsOnCollectionChanged;
            foreach (DigitFormatting digit in newValue.Digits)
            {
                digit.PropertyChanged += OnModifierOrDisplayPropertyChanged;
            }
        }

        SetFinalValue();
    }

    private void DigitsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SetFinalValue();

        if (e.OldItems is not null)
        {
            foreach (object item in e.OldItems)
            {
                if (item is INotifyPropertyChanged notifyItem)
                {
                    notifyItem.PropertyChanged -= OnModifierOrDisplayPropertyChanged;
                }
            }
        }

        if (e.NewItems is null)
        {
            return;
        }

        {
            foreach (object item in e.NewItems)
            {
                if (item is INotifyPropertyChanged notifyItem)
                {
                    notifyItem.PropertyChanged += OnModifierOrDisplayPropertyChanged;
                }
            }
        }
    }

    private async Task SetOutputPosition(string? position, bool isEnabled)
    {
        int positionNumber = Convert.ToInt32(position);
        switch (OutputType)
        {
            case ProfileCreatorModel.Led:
                await DeviceService.SetLedAsync(positionNumber, isEnabled);
                break;

            case ProfileCreatorModel.Dataline:
                await DeviceService.SetDatalineAsync(positionNumber, isEnabled);
                break;

            case ProfileCreatorModel.SevenSegment:
                await DeviceService.SetSevenSegmentAsync(positionNumber, isEnabled ? "8" : " ");
                break;
            
            case ProfileCreatorModel.Analog:
                await DeviceService.SetAnalogAsync(positionNumber, isEnabled ? 100 : 0);
                break;
        }
    }

    [RelayCommand]
    private async Task PointerEnteredComboBox(string? position)
    {
        await SetOutputPosition(position, true);
    }

    [RelayCommand]
    private async Task PointerExitedComboBox(string? position)
    {
        await SetOutputPosition(position, false);
    }

    public bool IsTestEnabled
    {
        get;
        set
        {
            field = value;
            if (value)
            {
                SetFinalValue();
                return;
            }

            FinalValue = "?";
        }
    }

    public string RawValue
    {
        get;
        set
        {
            field = value;
            SetFinalValue();
        }
    } = "1";

    private void SetFinalValue()
    {
        if (!IsTestEnabled)
        {
            return;
        }

        StringBuilder sb = new(RawValue);
        ModifiersCollection.ApplyAll(ref sb);
        if (IsDisplay)
        {
            Display?.SetDisplayValue(ref sb);
        }
        FinalValue = sb.ToString();
    }

    [ObservableProperty]
    public partial string FinalValue { get; private set; } = "?";

    private void OnModifierOrDisplayPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        SetFinalValue();
    }
}