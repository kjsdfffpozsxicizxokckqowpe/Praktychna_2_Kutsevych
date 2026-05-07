using System.Text;

namespace StudentGroupManagement;

public sealed class PortLogger
{
    private readonly StringBuilder _logBuilder = new();

    public void LogOperation(string operation, int portNumber, string details)
    {
        if (string.IsNullOrWhiteSpace(operation))
        {
            operation = "operation";
        }

        _logBuilder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        _logBuilder.Append(" | ");
        _logBuilder.Append(operation.Trim());
        _logBuilder.Append(" | port=");
        _logBuilder.Append(portNumber);
        _logBuilder.Append(" | ");
        _logBuilder.AppendLine(details?.Trim() ?? string.Empty);
    }

    public string GetFullLog()
    {
        return _logBuilder.Length == 0 ? "Лог порожній." : _logBuilder.ToString();
    }

    public void SaveLogToFile(string filePath = "port-log.txt")
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(filePath, GetFullLog());
    }

    public string GenerateLargeReport(int recordsCount, StudentGroup group, PortMatrix matrix)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Великий звіт лабораторних портів");
        builder.AppendLine($"Студентів: {group.GroupSize}");
        builder.AppendLine($"Відкритих портів: {matrix.CountOpenPorts()}");

        for (var i = 1; i <= recordsCount; i++)
        {
            builder.AppendLine($"{i:D3}. Активність системи: портів={PortMatrix.Rows * PortMatrix.Columns}, відкрито={matrix.CountOpenPorts()}, середній бал лаб={group.AverageLabGrade:F2}");
        }

        return builder.ToString();
    }
}

