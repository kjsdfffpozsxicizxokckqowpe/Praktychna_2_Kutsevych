using System.Text;
using System.Text.Json;

namespace StudentGroupManagement;

public sealed class StudentGroup
{
    private readonly List<Student> _students = [];
    private string _name = string.Empty;
    private string _specialty = string.Empty;
    private int _course = 1;

    public required string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Назва групи не може бути порожньою.", nameof(value));
            }

            _name = value.Trim();
        }
    }

    public required string Specialty
    {
        get => _specialty;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Спеціальність не може бути порожньою.", nameof(value));
            }

            _specialty = value.Trim();
        }
    }

    public int Course
    {
        get => _course;
        set
        {
            if (value is < 1 or > 6)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Курс має бути від 1 до 6.");
            }

            _course = value;
        }
    }

    public PortMatrix PortMatrix { get; set; } = new();

    public int GroupSize => _students.Count;

    public double AverageGroupGrade => _students.Count == 0
        ? 0
        : Math.Round(_students.Average(student => student.AverageGrade), 2);

    public double AverageLabGrade
    {
        get
        {
            var values = _students.Select(student => student.GetAverageLabGrade()).Where(value => value > 0).ToArray();
            return values.Length == 0 ? 0 : Math.Round(values.Average(), 2);
        }
    }

    public IReadOnlyList<Student> Students => _students.AsReadOnly();

    public void AddStudent(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (_students.Any(existing => existing.RecordBookNumber == student.RecordBookNumber))
        {
            throw new InvalidOperationException("Студент з таким номером залікової вже існує в групі.");
        }

        _students.Add(student);
    }

    public bool RemoveStudent(string recordBookNumber)
    {
        var student = FindStudent(recordBookNumber);
        return student is not null && _students.Remove(student);
    }

    public Student? FindStudent(string recordBookNumber)
    {
        return _students.FirstOrDefault(student => student.RecordBookNumber == recordBookNumber);
    }

    public IReadOnlyList<Student> FindStudent(string query, StudentSearchMode mode)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var normalized = query.Trim();
        return mode switch
        {
            StudentSearchMode.ByRecordBookNumber => _students
                .Where(student => student.RecordBookNumber.Contains(normalized, StringComparison.OrdinalIgnoreCase))
                .ToList(),
            StudentSearchMode.ByFullName => _students
                .Where(student => student.FullName.Contains(normalized, StringComparison.OrdinalIgnoreCase))
                .ToList(),
            _ => []
        };
    }

    public IReadOnlyList<Student> GetExcellentStudents()
    {
        return _students.Where(student => student.IsExcellent()).ToList();
    }

    public IReadOnlyList<Student> GetFailingStudents()
    {
        return _students.Where(student => student.IsFailing()).ToList();
    }

    public IReadOnlyList<Student> GetStudentsByStatus(StudentStatus status)
    {
        return _students.Where(student => student.Status == status).ToList();
    }

    public IReadOnlyList<Student> GetStudentsByPortStatus(bool isOpen)
    {
        return _students
            .Where(student => student.HasAssignedPort
                && PortMatrix.GetPort(student.AssignedPortRow!.Value, student.AssignedPortColumn!.Value).IsOpen == isOpen)
            .ToList();
    }

    public double GetExcellentPercentage()
    {
        return GroupSize == 0 ? 0 : Math.Round(GetExcellentStudents().Count * 100.0 / GroupSize, 2);
    }

    public void AssignStudentToPort(Student student, int row, int col)
    {
        ArgumentNullException.ThrowIfNull(student);
        if (!_students.Contains(student))
        {
            throw new InvalidOperationException("Студент має належати до цієї групи.");
        }

        PortMatrix.GetPort(row, col);
        student.AssignPort(row, col);
    }

    public void SimulateLaboratoryWork(string recordBookNumber, int labNumber, byte grade, byte[] data, PortLogger logger)
    {
        var student = FindStudent(recordBookNumber)
            ?? throw new InvalidOperationException("Студента з таким номером залікової не знайдено.");

        if (!student.HasAssignedPort)
        {
            throw new InvalidOperationException("Спочатку прив'яжіть студента до лабораторного порту.");
        }

        var port = PortMatrix.GetPort(student.AssignedPortRow!.Value, student.AssignedPortColumn!.Value);
        if (!port.IsOpen)
        {
            port.Open();
            logger.LogOperation("open", port.PortNumber, $"Автоматичне відкриття порту для {student.FullName}");
        }

        student.AddLabGrade(labNumber, grade);
        port.Write(data);
        logger.LogOperation("lab", port.PortNumber, $"Студент {student.FullName}, лабораторна {labNumber}, оцінка {grade}");
    }

    public string BuildStatistics()
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Кількість студентів: {GroupSize}");
        builder.AppendLine($"Середній бал групи: {AverageGroupGrade:F2}");
        builder.AppendLine($"Середній бал лабораторних: {AverageLabGrade:F2}");
        builder.AppendLine($"Відсоток відмінників: {GetExcellentPercentage():F2}%");
        builder.AppendLine($"Активні студенти: {GetStudentsByStatus(StudentStatus.Active).Count}");
        builder.AppendLine($"Студенти з відкритими портами: {GetStudentsByPortStatus(true).Count}");
        builder.AppendLine($"Студенти із закритими портами: {GetStudentsByPortStatus(false).Count}");
        builder.AppendLine($"Відкриті порти: {PortMatrix.CountOpenPorts()}");
        return builder.ToString();
    }

    public void SaveToFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Шлях до файлу не може бути порожнім.", nameof(filePath));
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var storage = new StudentGroupStorage(Name, Specialty, Course, _students);
        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(filePath, JsonSerializer.Serialize(storage, options));
    }

    public static StudentGroup LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Файл з даними групи не знайдено.", filePath);
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var storage = JsonSerializer.Deserialize<StudentGroupStorage>(File.ReadAllText(filePath), options)
            ?? throw new InvalidOperationException("Файл порожній або має неправильний формат.");

        var group = new StudentGroup
        {
            Name = storage.Name,
            Specialty = storage.Specialty,
            Course = storage.Course
        };

        foreach (var student in storage.Students)
        {
            group.AddStudent(student);
        }

        return group;
    }

    private sealed record StudentGroupStorage(
        string Name,
        string Specialty,
        int Course,
        List<Student> Students);
}

