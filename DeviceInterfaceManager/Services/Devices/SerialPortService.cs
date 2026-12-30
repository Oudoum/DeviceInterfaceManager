using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Ports;
using System.Timers;
using Microsoft.Extensions.Logging;

namespace DeviceInterfaceManager.Services.Devices;

public abstract class SerialPortService
{
    protected readonly ILogger Logger;
    private readonly SerialPort _serialPort;
    private readonly Timer _timer = new(1);
    private readonly ConcurrentQueue<byte[]> _framesQueue = new();
    private bool _isProcessing;

    protected SerialPortService(string portName, int baudRate, ILogger logger, bool rtsEnable = false)
    {
        Logger = logger;

        _serialPort = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One);
        _serialPort.RtsEnable = rtsEnable;
    }

    protected bool Connect()
    {
        if (!SerialPort.GetPortNames().Contains(_serialPort.PortName, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            _serialPort.Open();
            _serialPort.DataReceived += OnDataReceived;
            _timer.Elapsed += OnTimedEvent;
            return true;
        }
        catch (UnauthorizedAccessException ex)
        {
            Logger.LogError(ex, "Access denied to serial port: {_serialPort.PortName}. Ensure no other process is using this port.", _serialPort.PortName);
        }
        catch (ArgumentException ex)
        {
            Logger.LogError(ex, "Invalid argument for serial port configuration. Port: {_serialPort.PortName}, BaudRate: {_serialPort.BaudRate}", _serialPort.PortName, _serialPort.BaudRate);
        }
        catch (IOException ex)
        {
            Logger.LogError(ex, "IO error while opening serial port: {_serialPort.PortName}. Port may be in use or unavailable.", _serialPort.PortName);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unexpected error while opening serial port: {_serialPort.PortName}", _serialPort.PortName);
        }

        return false;
    }

    public void Disconnect()
    {
        _timer.Elapsed -= OnTimedEvent;
        _serialPort.DataReceived -= OnDataReceived;

        try
        {
            _serialPort.Close();
        }
        catch (IOException ex)
        {
            Logger.LogError(ex, "IO error while closing serial port: {_serialPort.PortName}. Port may be in use or unavailable.", _serialPort.PortName);
        }
    }

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (_serialPort is not { IsOpen: true, BytesToRead: > 0 })
        {
            return;
        }

        int bytesToRead = _serialPort.BytesToRead;
        byte[] frame = new byte[bytesToRead];
        try
        {
            _serialPort.Read(frame, 0, bytesToRead);
        }
        catch (InvalidOperationException ex)
        {
            Logger.LogWarning(ex, "IO error while reading from serial port. Port: {_serialPort.PortName}", _serialPort.PortName);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unexpected error while reading from serial port. Port: {_serialPort.PortName}", _serialPort.PortName);
        }

        DataReceived(frame);
    }

    // Example of clean async reading that never locks COM ports on unplug:
    // private async Task ReadLoopAsync(CancellationToken token)
    // {
    //     int bytesToRead = _serialPort.BytesToRead;
    //     byte[] buffer = new byte[bytesToRead];
    //     try
    //     {
    //         while (!token.IsCancellationRequested && _serialPort.IsOpen)
    //         {
    //             int bytesRead = await _serialPort.BaseStream.ReadAsync(buffer, 0, buffer.Length, token);
    //             if (bytesRead > 0)
    //             {
    //                 // Process buffer[0...bytesRead]
    //             }
    //         }
    //     }
    //     catch (OperationCanceledException)
    //     {
    //         /* Expected on disconnect */
    //
    //     }
    //     catch (IOException)
    //     {
    //         /* Device unplugged -> trigger Disconnect() */
    //
    //     }
    //     catch (UnauthorizedAccessException)
    //     {
    //         /* Device unplugged -> trigger Disconnect() */ 
    //         
    //     }
    // }

    protected abstract void DataReceived(byte[] frame);

    public void SendData(params byte[] frame)
    {
        _framesQueue.Enqueue(frame);
        if (!_isProcessing)
        {
            ProcessQueue();
        }
    }

    private void ProcessQueue()
    {
        if (!_serialPort.IsOpen)
        {
            return;
        }

        if (!_framesQueue.TryDequeue(out byte[]? frame))
        {
            _isProcessing = false;
            return;
        }

        try
        {
            _serialPort.Write(frame, 0, frame.Length);
        }
        catch (InvalidOperationException ex)
        {
            Logger.LogWarning(ex, "IO error while writing to serial port. Port: {_serialPort.PortName}", _serialPort.PortName);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unexpected error while writing to serial port. Port: {_serialPort.PortName}", _serialPort.PortName);
        }
        _isProcessing = true;
        _timer.Start();
    }

    private void OnTimedEvent(object? sender, ElapsedEventArgs e)
    {
        _timer.Stop();
        ProcessQueue();
    }

    public void SendData(string text)
    {
        if (!_serialPort.IsOpen)
        {
            return;
        }

        try
        {
            _serialPort.WriteLine(text);
        }
        catch (InvalidOperationException ex)
        {
            Logger.LogWarning(ex, "IO error while writing to serial port. Port: {_serialPort.PortName}", _serialPort.PortName);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unexpected error while writing to serial port. Port: {_serialPort.PortName}", _serialPort.PortName);
        }
    }
}