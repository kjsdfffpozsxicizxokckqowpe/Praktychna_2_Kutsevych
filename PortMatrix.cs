using System.Text;
using System.Text.Json;

namespace StudentGroupManagement;

public sealed class PortMatrix
{
    public const int Rows = 16;
    public const int Columns = 16;

    private readonly Port[,] _ports = new Port[Rows, Columns];

    public PortMatrix()
    {
        Initialize();
    }

    public void Initialize()
    {
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Columns; col++)
            {
                var portNumber = row * Columns + col;
                _ports[row, col] = new Port(portNumber, $"LabDevice-{row:D2}-{col:D2}");
            }
        }
    }

    public Port GetPort(int row, int col)
    {
        ValidateCoordinates(row, col);
        return _ports[row, col];
    }

    public void OpenPort(int row, int col)
    {
        GetPort(row, col).Open();
    }

    public void ClosePort(int row, int col)
    {
        GetPort(row, col).Close();
    }

    public void WriteToPort(int row, int col, byte[] data)
    {
        GetPort(row, col).Write(data);
    }

    public byte[] ReadFromPort(int row, int col)
    {
        return GetPort(row, col).Read();
    }

    public string ScanMatrix()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Матриця портів 16x16: O - відкритий, X - закритий");
        builder.Append("    ");
        for (var col = 0; col < Columns; col++)
        {
            builder.Append($"{col,3}");
        }

        builder.AppendLine();
        for (var row = 0; row < Rows; row++)
        {
            builder.Append($"{row,3} ");
            for (var col = 0; col < Columns; col++)
            {
                builder.Append(_ports[row, col].IsOpen ? "  O" : "  X");
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }

    public int CountOpenPorts()
    {
        var count = 0;
        foreach (var port in _ports)
        {
            if (port.IsOpen)
            {
                count++;
            }
        }

        return count;
    }

    public IReadOnlyList<PortLocation> FindOpenPortsByDevice(string deviceNamePart)
    {
        if (string.IsNullOrWhiteSpace(deviceNamePart))
        {
            return [];
        }

        var result = new List<PortLocation>();
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Columns; col++)
            {
                var port = _ports[row, col];
                if (port.IsOpen && port.DeviceName.Contains(deviceNamePart, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(new PortLocation(row, col, port.PortNumber, port.DeviceName));
                }
            }
        }

        return result;
    }

    public void SaveToFile(string filePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var cells = new List<PortCell>();
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Columns; col++)
            {
                cells.Add(new PortCell(row, col, (Port)_ports[row, col].Clone()));
            }
        }

        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(filePath, JsonSerializer.Serialize(cells, options));
    }

    public static PortMatrix LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Файл з портами не знайдено.", filePath);
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var cells = JsonSerializer.Deserialize<List<PortCell>>(File.ReadAllText(filePath), options)
            ?? throw new InvalidOperationException("Файл портів порожній або має неправильний формат.");

        var matrix = new PortMatrix();
        foreach (var cell in cells)
        {
            ValidateCoordinates(cell.Row, cell.Col);
            matrix._ports[cell.Row, cell.Col] = (Port)cell.Port.Clone();
        }

        return matrix;
    }

    public static void ValidateCoordinates(int row, int col)
    {
        if (row is < 0 or >= Rows)
        {
            throw new IndexOutOfRangeException("Рядок порту має бути від 0 до 15.");
        }

        if (col is < 0 or >= Columns)
        {
            throw new IndexOutOfRangeException("Колонка порту має бути від 0 до 15.");
        }
    }

    private sealed record PortCell(int Row, int Col, Port Port);
}

public sealed record PortLocation(int Row, int Col, int PortNumber, string DeviceName);

