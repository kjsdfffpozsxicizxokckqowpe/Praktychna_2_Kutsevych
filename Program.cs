using System.Globalization;
using System.Text;
using StudentGroupManagement;

Console.OutputEncoding = Encoding.UTF8;

var storagePath = Path.Combine(Directory.GetCurrentDirectory(), "students.json");
var portsPath = Path.Combine(Directory.GetCurrentDirectory(), "ports.json");
var logPath = Path.Combine(Directory.GetCurrentDirectory(), "port-log.txt");
var logger = new PortLogger();
var group = CreateDemoGroup();

while (true)
{
    PrintMenu(group);
    var choice = ReadRequired("Ваш вибір: ");

    try
    {
        switch (choice)
        {
            case "1":
                AddStudent(group);
                break;
            case "2":
                RemoveStudent(group);
                break;
            case "3":
                PrintStudentsWithLabGrades(group.Students);
                break;
            case "4":
                group.PortMatrix.Initialize();
                logger.LogOperation("init", 0, "Матрицю портів 16x16 ініціалізовано");
                Console.WriteLine("Матрицю портів 16x16 ініціалізовано.");
                break;
            case "5":
                TogglePort(group.PortMatrix, logger);
                break;
            case "6":
                WriteToPort(group.PortMatrix, logger);
                break;
            case "7":
                ReadFromPort(group.PortMatrix, logger);
                break;
            case "8":
                Console.WriteLine(group.PortMatrix.ScanMatrix());
                break;
            case "9":
                AssignStudentToPort(group, logger);
                break;
            case "10":
                SimulateLab(group, logger);
                break;
            case "11":
                Console.WriteLine(logger.GetFullLog());
                break;
            case "12":
                Search(group);
                break;
            case "13":
                SaveOrLoad(group, logger, storagePath, portsPath, logPath, ref group);
                break;
            case "14":
                Console.WriteLine(group.BuildStatistics());
                break;
            case "15":
                SearchOpenPorts(group.PortMatrix);
                break;
            case "16":
                Console.WriteLine(logger.GenerateLargeReport(120, group, group.PortMatrix));
                break;
            case "0":
                return;
            default:
                Console.WriteLine("Невідомий пункт меню.");
                break;
        }
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or PortException or IndexOutOfRangeException)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }

    Pause();
}

static StudentGroup CreateDemoGroup()
{
    var group = new StudentGroup
    {
        Name = "КН-11",
        Specialty = "Інженерія програмного забезпечення",
        Course = 1
    };

    var student = new Student
    {
        FullName = "Куцевич Андрій",
        RecordBookNumber = "12345678",
        DateOfBirth = new DateTime(2007, 4, 12),
        EnrollmentDate = new DateTime(2025, 9, 1),
        PersonalEmail = "kutsevych@example.com",
        Status = StudentStatus.Active,
        Notes = "Демонстраційний студент для практичної роботи №2"
    };

    student.UpdateAverageGrade(9);
    student.GradeJournal.AddOrUpdateGrade("ООП", 9);
    student.AddLabGrade(1, 10);
    student.AddLabGrade(2, 9);
    group.AddStudent(student);
    group.AssignStudentToPort(student, 0, 0);
    return group;
}

static void PrintMenu(StudentGroup group)
{
    ClearScreen();
    var builder = new StringBuilder();
    builder.AppendLine("Student Group + Port Matrix Management");
    builder.AppendLine($"Група: {group.Name}, спеціальність: {group.Specialty}, курс: {group.Course}");
    builder.AppendLine($"Студентів: {group.GroupSize}, відкритих портів: {group.PortMatrix.CountOpenPorts()}");
    builder.AppendLine();
    builder.AppendLine("1. Додати студента");
    builder.AppendLine("2. Видалити студента");
    builder.AppendLine("3. Вивести студентів з оцінками лабораторних");
    builder.AppendLine("4. Ініціалізувати матрицю портів 16x16");
    builder.AppendLine("5. Відкрити / закрити порт");
    builder.AppendLine("6. Записати дані в порт");
    builder.AppendLine("7. Прочитати дані з порту");
    builder.AppendLine("8. Вивести повний стан матриці портів");
    builder.AppendLine("9. Прив'язати студента до порту");
    builder.AppendLine("10. Симулювати лабораторну роботу студента");
    builder.AppendLine("11. Переглянути лог портів");
    builder.AppendLine("12. Пошук порту / студента");
    builder.AppendLine("13. Зберегти / завантажити дані JSON");
    builder.AppendLine("14. Вивести статистику");
    builder.AppendLine("15. Знайти відкриті порти за пристроєм");
    builder.AppendLine("16. Згенерувати великий звіт StringBuilder");
    builder.AppendLine("0. Вийти");
    builder.AppendLine();
    Console.Write(builder.ToString());
}

static void AddStudent(StudentGroup group)
{
    Console.WriteLine("Додавання студента");
    var student = new Student
    {
        FullName = ReadRequired("ПІБ: "),
        RecordBookNumber = ReadRequired("Номер залікової (8 цифр): "),
        DateOfBirth = ReadDate("Дата народження (дд.мм.рррр): "),
        EnrollmentDate = ReadDate("Дата зарахування (дд.мм.рррр): "),
        PersonalEmail = ReadRequired("Email: "),
        Status = ReadStatus(),
        Notes = ReadOptional("Нотатки: ")
    };

    student.UpdateAverageGrade(ReadDouble("Середній бал (0-10): ", 0, 10));
    EditGradeJournal(student);
    student.RecalculateAverageGradeFromJournal();
    EditLabGrades(student);
    group.AddStudent(student);
    Console.WriteLine("Студента додано.");
}

static void RemoveStudent(StudentGroup group)
{
    var recordBookNumber = ReadRequired("Номер залікової: ");
    Console.WriteLine(group.RemoveStudent(recordBookNumber)
        ? "Студента видалено."
        : "Студента з таким номером не знайдено.");
}

static void PrintStudentsWithLabGrades(IReadOnlyList<Student> students)
{
    if (students.Count == 0)
    {
        Console.WriteLine("У групі поки немає студентів.");
        return;
    }

    foreach (var student in students)
    {
        var builder = new StringBuilder();
        builder.AppendLine(new string('-', 64));
        builder.AppendLine($"{student.RecordBookNumber} | {student.FullName}");
        builder.AppendLine($"Середній бал лабораторних: {student.GetAverageLabGrade():F2}");
        builder.AppendLine($"Оцінки: {string.Join(", ", student.LabGrades)}");
        builder.AppendLine($"Відсортовані оцінки: {string.Join(", ", student.GetSortedLabGrades())}");
        builder.AppendLine(student.HasAssignedPort
            ? $"Порт: [{student.AssignedPortRow}; {student.AssignedPortColumn}]"
            : "Порт: не призначено");
        Console.Write(builder.ToString());
    }
}

static void TogglePort(PortMatrix matrix, PortLogger logger)
{
    var (row, col) = ReadCoordinates();
    var port = matrix.GetPort(row, col);
    if (port.IsOpen)
    {
        matrix.ClosePort(row, col);
        logger.LogOperation("close", port.PortNumber, $"Закрито порт [{row}; {col}]");
        Console.WriteLine("Порт закрито.");
    }
    else
    {
        matrix.OpenPort(row, col);
        logger.LogOperation("open", port.PortNumber, $"Відкрито порт [{row}; {col}]");
        Console.WriteLine("Порт відкрито.");
    }
}

static void WriteToPort(PortMatrix matrix, PortLogger logger)
{
    var (row, col) = ReadCoordinates();
    var text = ReadRequired("Дані для запису (до 64 байтів): ");
    var data = Encoding.UTF8.GetBytes(text);
    if (data.Length > Port.BufferSize)
    {
        data = data.Take(Port.BufferSize).ToArray();
    }

    matrix.WriteToPort(row, col, data);
    var port = matrix.GetPort(row, col);
    logger.LogOperation("write", port.PortNumber, $"Записано {data.Length} байтів");
    Console.WriteLine("Дані записано.");
}

static void ReadFromPort(PortMatrix matrix, PortLogger logger)
{
    var (row, col) = ReadCoordinates();
    var data = matrix.ReadFromPort(row, col);
    var text = Encoding.UTF8.GetString(data).TrimEnd('\0');
    var port = matrix.GetPort(row, col);
    logger.LogOperation("read", port.PortNumber, $"Прочитано {data.Length} байтів");
    Console.WriteLine(string.IsNullOrWhiteSpace(text) ? "Буфер порожній." : text);
}

static void AssignStudentToPort(StudentGroup group, PortLogger logger)
{
    var student = ReadStudent(group);
    var (row, col) = ReadCoordinates();
    group.AssignStudentToPort(student, row, col);
    var port = group.PortMatrix.GetPort(row, col);
    logger.LogOperation("assign", port.PortNumber, $"Студент {student.FullName} прив'язаний до порту [{row}; {col}]");
    Console.WriteLine("Студента прив'язано до порту.");
}

static void SimulateLab(StudentGroup group, PortLogger logger)
{
    var recordBookNumber = ReadRequired("Номер залікової: ");
    var labNumber = ReadInt("Номер лабораторної (1-10): ", 1, 10);
    var grade = ReadByte("Оцінка (0-10): ", 0, 10);
    var text = ReadRequired("Дані лабораторної для запису в порт: ");
    var data = Encoding.UTF8.GetBytes(text);
    if (data.Length > Port.BufferSize)
    {
        data = data.Take(Port.BufferSize).ToArray();
    }

    group.SimulateLaboratoryWork(recordBookNumber, labNumber, grade, data, logger);
    Console.WriteLine("Лабораторну роботу симульовано.");
}

static void Search(StudentGroup group)
{
    Console.WriteLine("1. Пошук студента за номером залікової");
    Console.WriteLine("2. Пошук студента за ПІБ");
    Console.WriteLine("3. Пошук порту за координатами");
    var choice = ReadRequired("Ваш вибір: ");

    if (choice == "3")
    {
        var (row, col) = ReadCoordinates();
        Console.WriteLine(group.PortMatrix.GetPort(row, col).Describe());
        return;
    }

    var query = ReadRequired("Пошуковий запит: ");
    var mode = choice == "1" ? StudentSearchMode.ByRecordBookNumber : StudentSearchMode.ByFullName;
    var results = group.FindStudent(query, mode);
    if (results.Count == 0)
    {
        Console.WriteLine("Нічого не знайдено.");
        return;
    }

    foreach (var student in results)
    {
        Console.WriteLine(student.ShowDetailedInfo());
    }
}

static void SaveOrLoad(StudentGroup currentGroup, PortLogger logger, string storagePath, string portsPath, string logPath, ref StudentGroup group)
{
    Console.WriteLine("1. Зберегти дані");
    Console.WriteLine("2. Завантажити дані");
    var choice = ReadRequired("Ваш вибір: ");

    if (choice == "1")
    {
        currentGroup.SaveToFile(storagePath);
        currentGroup.PortMatrix.SaveToFile(portsPath);
        logger.SaveLogToFile(logPath);
        Console.WriteLine("Дані групи, портів і лог збережено.");
        return;
    }

    group = StudentGroup.LoadFromFile(storagePath);
    group.PortMatrix = PortMatrix.LoadFromFile(portsPath);
    Console.WriteLine("Дані групи і портів завантажено.");
}

static void SearchOpenPorts(PortMatrix matrix)
{
    var query = ReadRequired("Частина назви пристрою: ");
    var ports = matrix.FindOpenPortsByDevice(query);
    if (ports.Count == 0)
    {
        Console.WriteLine("Відкритих портів такого пристрою не знайдено.");
        return;
    }

    foreach (var port in ports)
    {
        Console.WriteLine($"[{port.Row}; {port.Col}] #{port.PortNumber:D3} {port.DeviceName}");
    }
}

static void EditGradeJournal(Student student)
{
    Console.WriteLine("Журнал оцінок. Залиште предмет порожнім, щоб завершити.");
    while (true)
    {
        var subject = ReadOptional("Предмет: ");
        if (string.IsNullOrWhiteSpace(subject))
        {
            break;
        }

        var grade = ReadDouble("Оцінка (0-10): ", 0, 10);
        student.GradeJournal.AddOrUpdateGrade(subject, grade);
    }
}

static void EditLabGrades(Student student)
{
    Console.WriteLine("Оцінки за лабораторні. Номер 0 завершує введення.");
    while (true)
    {
        var labNumber = ReadInt("Номер лабораторної (0-10): ", 0, 10);
        if (labNumber == 0)
        {
            break;
        }

        var grade = ReadByte("Оцінка (0-10): ", 0, 10);
        student.AddLabGrade(labNumber, grade);
    }
}

static Student ReadStudent(StudentGroup group)
{
    var recordBookNumber = ReadRequired("Номер залікової: ");
    return group.FindStudent(recordBookNumber)
        ?? throw new InvalidOperationException("Студента з таким номером не знайдено.");
}

static (int Row, int Col) ReadCoordinates()
{
    var row = ReadInt("Рядок порту (0-15): ", 0, 15);
    var col = ReadInt("Колонка порту (0-15): ", 0, 15);
    return (row, col);
}

static string ReadRequired(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var value = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }

        Console.WriteLine("Значення не може бути порожнім.");
    }
}

static string ReadOptional(string prompt)
{
    Console.Write(prompt);
    return Console.ReadLine()?.Trim() ?? string.Empty;
}

static DateTime ReadDate(string prompt)
{
    while (true)
    {
        var value = ReadRequired(prompt);
        if (DateTime.TryParse(value, new CultureInfo("uk-UA"), DateTimeStyles.None, out var date))
        {
            return date.Date;
        }

        Console.WriteLine("Введіть дату у форматі дд.мм.рррр.");
    }
}

static double ReadDouble(string prompt, double min, double max)
{
    while (true)
    {
        var value = ReadRequired(prompt);
        if (double.TryParse(value.Replace(',', '.'), CultureInfo.InvariantCulture, out var number)
            && number >= min
            && number <= max)
        {
            return number;
        }

        Console.WriteLine($"Введіть число від {min} до {max}.");
    }
}

static int ReadInt(string prompt, int min, int max)
{
    while (true)
    {
        var value = ReadRequired(prompt);
        if (int.TryParse(value, out var number) && number >= min && number <= max)
        {
            return number;
        }

        Console.WriteLine($"Введіть ціле число від {min} до {max}.");
    }
}

static byte ReadByte(string prompt, byte min, byte max)
{
    return (byte)ReadInt(prompt, min, max);
}

static StudentStatus ReadStatus()
{
    Console.WriteLine("Статус:");
    Console.WriteLine($"1. {StudentStatus.Active.ToDisplayName()}");
    Console.WriteLine($"2. {StudentStatus.AcademicLeave.ToDisplayName()}");
    Console.WriteLine($"3. {StudentStatus.Expelled.ToDisplayName()}");
    Console.WriteLine($"4. {StudentStatus.Graduated.ToDisplayName()}");

    return (StudentStatus)ReadInt("Оберіть статус: ", 1, 4);
}

static void Pause()
{
    Console.WriteLine();
    Console.Write("Натисніть Enter для продовження...");
    Console.ReadLine();
}

static void ClearScreen()
{
    if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
    {
        Console.Clear();
    }
}

