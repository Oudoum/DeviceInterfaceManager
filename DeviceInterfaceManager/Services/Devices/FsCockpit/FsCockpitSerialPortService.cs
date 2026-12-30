using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace DeviceInterfaceManager.Services.Devices.FsCockpit;

public class FsCockpitSerialPortService: SerialPortService
{
    public readonly Queue<byte> Buffer = [];
    public Predicate<byte>? GetResponse;
    public string PanelModelPrefix { get; private set; } = string.Empty;
    public string SerialNumber { get; private set; } = string.Empty;
    public bool HasHighTensionDetents { get; private set; }

    public FsCockpitSerialPortService(string portName, bool hasHighTensionDetents, ILogger logger) : base(portName, 115200, logger, true)
    {
        HasHighTensionDetents = hasHighTensionDetents;
    }

    public async Task<IDeviceService?> GetDeviceServiceAsync(CancellationToken cancellationToken)
    {
        if (!Connect())
        {
            return null;
        }

        SendData((byte)DeviceCommands.ResetCommunicationStateMachine, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF);
        SendData((byte)DeviceCommands.GetDeviceSerialNumber);
        SendData((byte)DeviceCommands.GetDeviceMode);
        SendData((byte)DeviceCommands.GetFirmwareVersion);

        CancellationTokenSource cts = new();
        Task delayTask = Task.Delay(TimeSpan.FromSeconds(10), cts.Token);

        while (string.IsNullOrEmpty(PanelModelPrefix) || string.IsNullOrEmpty(SerialNumber))
        {
            if (delayTask.IsCompleted)
            {
                return null;
            }

            await Task.Yield();
        }

        await cts.CancelAsync();

        IDeviceService? deviceService = PanelModelPrefix switch
        {
            FsCockpitServiceBase.AirbusRmp => new FsCockpitAirbusRmpService(this, Logger),
            FsCockpitServiceBase.AirbusFcuLite => new FsCockpitAirbusFcuLiteService(this, Logger),
            FsCockpitServiceBase.AirbusEfisCpt => new FsCockpitAirbusEfisService(this, Logger),
            FsCockpitServiceBase.AirbusEfisFo => new FsCockpitAirbusEfisService(this, Logger),
            FsCockpitServiceBase.AirbusMcduLite => new FsCockpitAirbusMcduLiteService(this, Logger),
            FsCockpitServiceBase.AirbusEcamSw => new FsCockpitAirbusEcamSwService(this, Logger),
            FsCockpitServiceBase.AirbusTcasLpfo => new FsCockpitAirbusTcasLpfoService(this, Logger),
            FsCockpitServiceBase.AirbusTpbp => new FsCockpitAirbusTpbpService(this, Logger),
            FsCockpitServiceBase.AirbusAcp => new FsCockpitAirbusAcpService(this, Logger),
            FsCockpitServiceBase.AirbusWrClp => new FsCockpitAirbusWrClpService(this, Logger),
            FsCockpitServiceBase.AirbusMiniOvh => new FsCockpitAirbusMiniOvhService(this, Logger),
            FsCockpitServiceBase.AirbusThrottleEsp => new FsCockpitAirbusThrottleService(this, Logger),
            FsCockpitServiceBase.AirbusLeftOvh => new FsCockpitAirbusLeftOvhService(this, Logger),
            FsCockpitServiceBase.AirbusRightOvh => new FsCockpitAirbusRightOvhService(this, Logger),
            FsCockpitServiceBase.AirbusAdirsOvh => new FsCockpitAirbusAdirsOvhService(this, Logger),
            FsCockpitServiceBase.AirbusAirconOvh => new FsCockpitAirbusAirconOvhService(this, Logger),
            FsCockpitServiceBase.AirbusElecOvh => new FsCockpitAirbusElecOvhService(this, Logger),
            FsCockpitServiceBase.AirbusFuelHydFire => new FsCockpitAirbusFuelHydFireService(this, Logger),
            FsCockpitServiceBase.AirbusAbLgsPtiClk => new FsCockpitAirbusAbLgsPtiClkService(this, Logger),
            FsCockpitServiceBase.AirbusN2PfdCpt => new FsCockpitAirbusN2PfdService(this, Logger),
            FsCockpitServiceBase.AirbusN2PfdFo => new FsCockpitAirbusN2PfdService(this, Logger),
            FsCockpitServiceBase.AirbusAcpPro => new FsCockpitAirbusAcpProService(this, Logger),
            FsCockpitServiceBase.AirbusSidestickCpt => new FsCockpitAirbusSidestick(this, Logger),
            FsCockpitServiceBase.AirbusSidestickFo => new FsCockpitAirbusSidestick(this, Logger),
            _ => null
        };

        deviceService?.ConnectAsync(cancellationToken);
        return deviceService;
    }

    protected override void DataReceived(byte[] data)
    {
        foreach (byte b in data)
        {
            Buffer.Enqueue(b);
        }

        while (Buffer.Count > 0)
        {
            byte response = Buffer.Peek();
            switch ((DeviceResponses)response)
            {
                case DeviceResponses.DeviceSerialNumber when Buffer.Count >= 9:
                    byte[] serialNumber = GetFrame(9);
                    PanelModelPrefix = GetFrameByLength(serialNumber, 4);
                    SerialNumber = GetFrameByLength(serialNumber, 8);
                    break;

                case DeviceResponses.DeviceSerialNumber:
                    return;

                case DeviceResponses.DeviceMode when Buffer.Count >= 2:
                    GetFrame(2);
                    break;

                case DeviceResponses.DeviceMode:
                    return;

                case DeviceResponses.FirmwareVersion when Buffer.Count >= 5:
                    GetFrame(5);
                    break;

                case DeviceResponses.FirmwareVersion:
                    return;

                default:
                    if (GetResponse is not null && !GetResponse(response))
                    {
                        return;
                    }

                    break;
            }
        }
    }

    public byte[] GetFrame(int position)
    {
        byte[] frame = new byte[position];
        for (int i = 0; i < position; i++)
        {
            frame[i] = Buffer.Dequeue();
        }

        return frame;
    }

    private static string GetFrameByLength(byte[] frame, int length)
    {
        byte[] data = new byte[length];
        Array.Copy(frame, 1, data, 0, length);
        return Encoding.ASCII.GetString(data);
    }

    private enum DeviceCommands
    {
        GetDeviceSerialNumber = 0x00,
        GetDeviceMode = 0x01,
        GetFirmwareVersion = 0x02,
        ResetCommunicationStateMachine = 0xFF
    }

    private enum DeviceResponses
    {
        DeviceSerialNumber = 0x80,
        DeviceMode = 0x81,
        FirmwareVersion = 0x82
    }
}