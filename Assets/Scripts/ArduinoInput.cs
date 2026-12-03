using System;
using System.IO;
using System.IO.Ports;
using UnityEngine;
using UnityEngine.InputSystem;

public class ArduinoInput : MonoBehaviour
{
    private const int BaudRate = 9600;

    [SerializeField] private string _portName = "COM3";

    // The order matches the bits in ArduinoState
    private readonly int[] _pins = { 8, 7, 4, 2, 13 };

    private SerialPort _serialPort;
    private ArduinoDevice _device;
    private string _buffer = "";
    private uint _buttons;

    private void OnEnable()
    {
        _buffer = "";
        _buttons = 0;
        _device = InputSystem.AddDevice<ArduinoDevice>();

        _serialPort = new SerialPort(_portName, BaudRate);

        // Resets most Arduino boards, so the current switch position is sent again
        _serialPort.DtrEnable = true;

        try
        {
            _serialPort.Open();
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not open {_portName}: {exception.Message}");
        }
    }

    private void Update()
    {
        if (!_serialPort.IsOpen)
        {
            return;
        }

        try
        {
            if (_serialPort.BytesToRead == 0)
            {
                return;
            }

            _buffer += _serialPort.ReadExisting();
        }
        catch (IOException exception)
        {
            Debug.LogError($"Lost connection to Arduino: {exception.Message}");
            _serialPort.Close();

            // Release everything so no button stays stuck
            _buttons = 0;
            SendState();
            return;
        }

        // Only handle complete lines, keep the rest for the next frame
        int newLineIndex = _buffer.IndexOf('\n');

        while (newLineIndex >= 0)
        {
            string line = _buffer.Substring(0, newLineIndex).Trim();
            _buffer = _buffer.Substring(newLineIndex + 1);

            HandleLine(line);
            newLineIndex = _buffer.IndexOf('\n');
        }
    }

    private void HandleLine(string line)
    {
        // Expected format: D<pin>,<0 or 1>
        string[] parts = line.Split(',');

        if (parts.Length != 2 || !parts[0].StartsWith("D"))
        {
            return;
        }

        if (!int.TryParse(parts[0].Substring(1), out int pin))
        {
            return;
        }

        int bit = Array.IndexOf(_pins, pin);

        if (bit < 0)
        {
            return;
        }

        if (parts[1] == "1")
        {
            _buttons |= 1u << bit;
        }
        else
        {
            _buttons &= ~(1u << bit);
        }

        SendState();
    }

    private void SendState()
    {
        InputSystem.QueueStateEvent(_device, new ArduinoState { Buttons = _buttons });
    }

    private void OnDisable()
    {
        if (_serialPort != null && _serialPort.IsOpen)
        {
            _serialPort.Close();
        }

        if (_device != null)
        {
            InputSystem.RemoveDevice(_device);
            _device = null;
        }
    }
}