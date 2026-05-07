using System.Text;
using System.Text.Json.Serialization;

namespace StudentGroupManagement;

public sealed class Port : ICloneable
{
    public const int BufferSize = 64;

    [JsonConstructor]
    public Port(int portNumber, string deviceName, byte[]? dataBuffer, bool isOpen)
    {
        if (portNumber is < 0 or > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(portNumber), "Номер порту має бути від 0 до 255.");
        }

        if (string.IsNullOrWhiteSpace(deviceName))
        {
            throw new ArgumentException("Назва пристрою не може бути порожньою.", nameof(deviceName));
        }

        PortNumber = portNumber;
        DeviceName = deviceName.Trim();
        DataBuffer = new byte[BufferSize];
        if (dataBuffer is not null)
        {
            Array.Copy(dataBuffer, DataBuffer, Math.Min(BufferSize, dataBuffer.Length));
        }

        IsOpen = isOpen;
    }

    public Port(int portNumber, string deviceName)
        : this(portNumber, deviceName, new byte[BufferSize], false)
    {
    }

    public int PortNumber { get; }

    public byte[] DataBuffer { get; }

    public bool IsOpen { get; private set; }

    public string DeviceName { get; }

    public void Open()
    {
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
    }

    public void Write(byte[] data)
    {
        if (!IsOpen)
        {
            throw new PortException($"Порт {PortNumber} закритий. Запис неможливий.");
        }

        ArgumentNullException.ThrowIfNull(data);
        if (data.Length > BufferSize)
        {
            throw new PortException($"Буфер порту має тільки {BufferSize} байти.");
        }

        Array.Clear(DataBuffer);
        Array.Copy(data, DataBuffer, data.Length);
    }

    public byte[] Read()
    {
        if (!IsOpen)
        {
            throw new PortException($"Порт {PortNumber} закритий. Читання неможливе.");
        }

        return (byte[])DataBuffer.Clone();
    }

    public string Describe()
    {
        var builder = new StringBuilder();
        builder.Append($"#{PortNumber:D3} ");
        builder.Append(DeviceName);
        builder.Append(IsOpen ? " [open]" : " [closed]");
        builder.Append(" data=");
        builder.Append(BitConverter.ToString(DataBuffer.Take(8).ToArray()));
        return builder.ToString();
    }

    public object Clone()
    {
        return new Port(PortNumber, DeviceName, (byte[])DataBuffer.Clone(), IsOpen);
    }
}

