using System;
using System.IO.Ports;
using System.Linq;

/// <summary>
/// Send trigger to Neuracle device via serial port.
/// Based on the original Python implementation by Jie Mei and Lixia Lin.
/// </summary>
public class NeuraclePort : IDisposable
{
    private SerialPort _serialPort;

    /// <summary>
    /// Initializes a new instance of the NeuraclePort class.
    /// </summary>
    /// <param name="portName">The COM port name (e.g., "COM3" on Windows or "/dev/ttyUSB0" on Linux).</param>
    /// <param name="baudRate">The baud rate. Default is 115200.</param>
    public NeuraclePort(string portName, int baudRate = 115200)
    {
        _serialPort = new SerialPort(portName, baudRate);
        _serialPort.Open();
    }

    /// <summary>
    /// Sends a trigger label to the Neuracle device.
    /// Note: Neuracle does NOT require sending a '0' before a non-zero trigger.
    /// </summary>
    /// <param name="label">The trigger label (non-negative integer, typically 1–255).</param>
    public void SetData(int label)
    {
        if (label == 0)
            return; // Neuracle ignores 0 triggers per documentation

        // Fixed header: '01E10100'
        string headString = "01E10100";

        // Convert label to 2-digit uppercase hex (e.g., 5 -> "05", 255 -> "FF")
        string hexLabel = label.ToString("X2").ToUpper();

        // Full command string
        string sendString = headString + hexLabel;

        // Convert hex string to byte array (2 chars = 1 byte)
        byte[] sendBytes = Enumerable.Range(0, sendString.Length / 2)
                                     .Select(i => Convert.ToByte(sendString.Substring(i * 2, 2), 16))
                                     .ToArray();

        // Send via serial port
        _serialPort.Write(sendBytes, 0, sendBytes.Length);
    }

    public void Dispose()
    {
        _serialPort?.Close();
        _serialPort?.Dispose();
    }
}