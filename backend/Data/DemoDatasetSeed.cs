using ExamSphere.Models;
using ExamSphere.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Data;

public static class DemoDatasetSeed
{
    private const string Marker = "ExamSphere synthetic demonstration data v1";
    private const string SyntheticActivity = "Synthetic demonstration activity; not evidence of misconduct.";

    private sealed record DemoUser(string Key, string Email, string Name, UserRole Role);
    private sealed record DemoQuestion(string Prompt, string Answer, string[] Distractors, QuestionDifficulty Difficulty);
    private sealed record DemoExam(string Title, string Subject, int QuestionCount, int DurationMinutes,
        DateTime StartsAtUtc, DateTime EndsAtUtc, decimal QuestionMarks, decimal PassingMarks, bool Published);

    private static DemoQuestion Q(string prompt, string answer, string d1, string d2, string d3,
        QuestionDifficulty difficulty = QuestionDifficulty.Medium) =>
        new(prompt, answer, [d1, d2, d3], difficulty);

    private static readonly (string Name, DemoQuestion[] Questions)[] QuestionSets =
    [
        ("Cybersecurity Fundamentals",
        [
            Q("Which security property ensures that only authorized users can read protected information?", "Confidentiality", "Availability", "Integrity", "Non-repudiation", QuestionDifficulty.Easy),
            Q("Which action is the strongest first response to a suspicious email asking you to sign in through an unfamiliar link?", "Open the organization’s known site directly and report the message", "Reply and ask the sender to confirm", "Open the link in a private browser window", "Forward it to coworkers to identify the sender", QuestionDifficulty.Easy),
            Q("What is the primary purpose of a network firewall?", "Apply rules to allow or block network traffic", "Encrypt every file on a computer", "Replace endpoint anti-malware", "Assign public IP addresses", QuestionDifficulty.Easy),
            Q("Why should a service store a password hash rather than a reversible encrypted password?", "A suitable one-way password hash does not provide a decryption operation", "Hashes are always shorter than passwords", "Encryption cannot use keys", "Hashing automatically prevents phishing", QuestionDifficulty.Medium),
            Q("Which practice best prevents SQL injection in a database-backed application?", "Use parameterized queries with values kept separate from SQL syntax", "Concatenate user input after removing spaces", "Give the database account administrator rights", "Hide database error messages only", QuestionDifficulty.Medium),
            Q("What does symmetric encryption use to encrypt and decrypt data?", "The same shared secret key", "A public key only", "A different password for every byte", "A hash digest", QuestionDifficulty.Easy),
            Q("What security benefit does HTTPS provide when correctly configured?", "Confidentiality and integrity for data in transit, with server authentication", "Protection from every form of malware", "Guaranteed anonymity of the user", "Automatic authorization for all requests", QuestionDifficulty.Medium),
            Q("What is multi-factor authentication?", "Using evidence from at least two distinct factor categories", "Using two passwords from the same category", "Changing a password twice each month", "Signing in from two devices", QuestionDifficulty.Easy),
            Q("Which statement best describes malware?", "Software designed to perform harmful or unauthorized actions", "Any software distributed online", "A firewall configuration file", "A cryptographic hash algorithm", QuestionDifficulty.Easy),
            Q("What does the principle of least privilege require?", "Grant only the permissions needed for the task and duration", "Give every employee the same broad access", "Keep unused accounts active", "Use one shared administrator account", QuestionDifficulty.Medium)
        ]),
        ("Computer Networks",
        [
            Q("Which OSI layer is responsible for routing packets between networks?", "Network layer", "Physical layer", "Session layer", "Presentation layer", QuestionDifficulty.Easy),
            Q("Which transport protocol provides ordered, reliable byte-stream delivery?", "TCP", "UDP", "ARP", "ICMP", QuestionDifficulty.Easy),
            Q("What does DNS primarily do?", "Maps domain names to records such as IP addresses", "Assigns MAC addresses to network cards", "Encrypts all web traffic", "Chooses a Wi-Fi channel", QuestionDifficulty.Easy),
            Q("Which service commonly leases IP configuration to clients automatically?", "DHCP", "DNS", "SSH", "SMTP", QuestionDifficulty.Easy),
            Q("How many usable host addresses are available in a typical IPv4 /24 subnet?", "254", "256", "255", "252", QuestionDifficulty.Medium),
            Q("What does HTTPS add to HTTP in normal web deployments?", "TLS protection for the connection", "A different IP addressing scheme", "Guaranteed protection from malicious web pages", "A replacement for DNS", QuestionDifficulty.Easy),
            Q("What is the main role of an IP router?", "Forward packets between IP networks using routing information", "Repeat electrical signals only", "Translate every URL into HTML", "Assign a MAC address to each packet", QuestionDifficulty.Medium),
            Q("Which IPv4 prefix corresponds to subnet mask 255.255.255.240?", "/28", "/24", "/26", "/30", QuestionDifficulty.Medium),
            Q("What does a MAC address identify at the link layer?", "A network interface on a local link", "A website’s domain name", "A TCP application port", "A route across the public internet", QuestionDifficulty.Easy),
            Q("How does a basic Ethernet switch usually choose an output port?", "By looking up the destination MAC address in its forwarding table", "By resolving the destination hostname with DNS", "By reading the TCP password field", "By selecting the shortest URL", QuestionDifficulty.Medium)
        ]),
        ("Database Management Systems",
        [
            Q("What is the main purpose of a primary key?", "Uniquely identify each row in a table", "Store a duplicate copy of every row", "Sort rows permanently", "Encrypt the table", QuestionDifficulty.Easy),
            Q("What does a foreign key enforce?", "A relationship to a candidate key in another or the same table", "Uniqueness of every text column", "Automatic compression of rows", "A fixed order for query results", QuestionDifficulty.Easy),
            Q("Which SQL statement retrieves rows from a table?", "SELECT", "UPDATE", "CREATE", "COMMIT", QuestionDifficulty.Easy),
            Q("What is a goal of normalization in relational database design?", "Reduce avoidable redundancy and update anomalies", "Make every table contain one row", "Remove all foreign keys", "Store every value as text", QuestionDifficulty.Medium),
            Q("Which ACID property means a transaction is all-or-nothing?", "Atomicity", "Consistency", "Isolation", "Durability", QuestionDifficulty.Easy),
            Q("What does COMMIT do in a transaction?", "Makes the transaction’s changes permanent", "Undoes all earlier transactions", "Creates an index", "Locks the database forever", QuestionDifficulty.Easy),
            Q("What is a common trade-off of adding an index?", "Reads may improve while storage and write costs increase", "All writes become free", "Foreign keys stop working", "The table is automatically encrypted", QuestionDifficulty.Medium),
            Q("Which join returns rows with matching values in both joined inputs?", "INNER JOIN", "CROSS JOIN", "LEFT JOIN", "FULL OUTER JOIN", QuestionDifficulty.Easy),
            Q("What does a UNIQUE constraint generally enforce?", "No two non-null key values in its scope are equal", "Every row must have identical values", "A column cannot contain nulls in all databases", "Rows must be returned in insertion order", QuestionDifficulty.Medium),
            Q("What is referential integrity?", "Relationships between referenced and referencing rows remain valid", "All database values are encrypted", "Every query uses an index", "Transactions never wait for locks", QuestionDifficulty.Medium)
        ]),
        ("C# and .NET Fundamentals",
        [
            Q("What is a class in C#?", "A reference type definition that can contain data and behavior", "A running operating-system process", "A database index", "A namespace alias only", QuestionDifficulty.Easy),
            Q("What does inheritance allow a derived class to do?", "Reuse and extend accessible behavior from a base class", "Change a private field in any object", "Skip type checking", "Create a database transaction automatically", QuestionDifficulty.Easy),
            Q("What does an interface primarily define?", "A contract of members that implementing types provide", "A concrete database table", "A way to store a password", "A runtime thread", QuestionDifficulty.Easy),
            Q("What is dependency injection?", "Providing a component’s dependencies from outside rather than constructing them internally", "Compiling a program at runtime", "Sending a request through a firewall", "Converting a class into a value type", QuestionDifficulty.Medium),
            Q("What does await do in an async method?", "Asynchronously waits for an awaitable operation without blocking the current thread", "Starts a new operating-system process", "Guarantees an operation succeeds", "Makes CPU work parallel automatically", QuestionDifficulty.Medium),
            Q("What is a typical responsibility of an ASP.NET Core controller?", "Receive HTTP requests, bind inputs and return HTTP responses", "Store all application data in static fields", "Compile Entity Framework migrations", "Run PostgreSQL as a child process", QuestionDifficulty.Easy),
            Q("What does Entity Framework Core provide?", "Object-relational mapping and database access for .NET applications", "A browser rendering engine", "A JWT signing algorithm", "A replacement for PostgreSQL", QuestionDifficulty.Easy),
            Q("What does LINQ provide in C#?", "A consistent query syntax over objects and supported data sources", "A password hashing standard", "A way to bypass database constraints", "A user interface framework", QuestionDifficulty.Easy),
            Q("Which pattern is appropriate for handling an expected exception in C#?", "Catch a specific exception where recovery or translation is meaningful", "Catch every exception and return success", "Disable all exception handling", "Ignore all failed tasks", QuestionDifficulty.Medium),
            Q("What should an API validate when accepting a JWT bearer token?", "Signature, issuer, audience and lifetime", "Only the token’s display name", "Only that the token is valid JSON", "The user’s browser theme", QuestionDifficulty.Medium)
        ])
    ];

    private static readonly DemoUser[] AdditionalUsers =
    [
        new("Examiner2", "examiner2@examsphere.test", "Morgan Patel", UserRole.Examiner),
        new("Examiner3", "examiner3@examsphere.test", "Riley Chen", UserRole.Examiner),
        new("Student2", "student2@examsphere.test", "Avery Brooks", UserRole.Student),
        new("Student3", "student3@examsphere.test", "Jordan Rivera", UserRole.Student),
        new("Student4", "student4@examsphere.test", "Taylor Kim", UserRole.Student),
        new("Student5", "student5@examsphere.test", "Casey Morgan", UserRole.Student),
        new("Student6", "student6@examsphere.test", "Quinn Shah", UserRole.Student),
        new("Student7", "student7@examsphere.test", "Jamie Chen", UserRole.Student),
        new("Student8", "student8@examsphere.test", "Drew Wilson", UserRole.Student),
        new("Student9", "student9@examsphere.test", "Skyler Reed", UserRole.Student),
        new("Student10", "student10@examsphere.test", "Alexis Park", UserRole.Student)
    ];

    public static async Task RunAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Demo data seeding is available only in Development.");

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!string.Equals(db.Database.GetDbConnection().Database, "examsphere", StringComparison.Ordinal))
            throw new InvalidOperationException("Demo data seeding requires the local examsphere database.");

        var primaryStudentEmail = app.Configuration["Demo:Student:Email"]
            ?? throw new InvalidOperationException("Initialize local demo credentials first.");
        var primaryExaminerEmail = app.Configuration["Demo:Examiner:Email"]
            ?? throw new InvalidOperationException("Initialize local demo credentials first.");
        var now = DateTime.UtcNow;
        var examData = BuildExams(now);
        var historicalAttemptIds = new List<long>();

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)");
            var users = await EnsureUsers(app, db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());
            var primaryExaminer = users.Single(u => u.Email.Equals(primaryExaminerEmail, StringComparison.OrdinalIgnoreCase));
            var students = users.Where(u => u.Role == UserRole.Student).OrderBy(u => u.Email).ToArray();
            var primaryStudent = students.Single(u => u.Email.Equals(primaryStudentEmail, StringComparison.OrdinalIgnoreCase));
            if (users.Any(u => !u.IsActive))
                throw new InvalidOperationException("All demo accounts must be active before assigning demonstration examinations.");

            var subjects = await EnsureSubjects(db);
            await EnsureGrants(db, subjects, users);
            var questions = await EnsureQuestions(db, subjects);
            foreach (var spec in examData)
            {
                var examiner = primaryExaminer;
                await EnsureExam(db, spec, examiner, students, questions[spec.Subject]);
            }

            var historical = new[]
            {
                (Title: "C# Fundamentals", Emails: students.Select(u => u.Email).ToArray(), Correct: new[] { 9, 8, 7, 6, 5, 4, 10, 3, 8, 6 }),
                (Title: "Cybersecurity Assessment", Emails: students.Where((_, i) => i is >= 1 and <= 5).Select(u => u.Email).ToArray(), Correct: new[] { 10, 8, 7, 4, 2 })
            };
            foreach (var history in historical)
            {
                var exam = await db.Examinations.SingleAsync(e => e.Title == history.Title && e.Description == Marker);
                var studentIndex = 0;
                foreach (var email in history.Emails)
                {
                    var student = students.Single(u => u.Email == email);
                    var attemptId = await EnsureHistoricalAttempt(db, exam, student, history.Correct[studentIndex],
                        studentIndex, questions[exam.Subject.Name]);
                    if (attemptId > 0) historicalAttemptIds.Add(attemptId);
                    studentIndex++;
                }
            }
            await EnsureHistoricalActivity(db, historicalAttemptIds);
            await transaction.CommitAsync();
        }

        db.ChangeTracker.Clear();
        var finalizer = scope.ServiceProvider.GetRequiredService<AttemptFinalizer>();
        var historyExamIds = await db.Examinations.AsNoTracking().Where(e =>
                e.Description == Marker && (e.Title == "C# Fundamentals" || e.Title == "Cybersecurity Assessment"))
            .Select(e => e.Id).ToArrayAsync();
        await finalizer.Reconcile(db.ExamAttempts.Where(a =>
            historyExamIds.Contains(a.ExamId) && a.DeadlineAtUtc <= DateTime.UtcNow), CancellationToken.None);
        db.ChangeTracker.Clear();
        var primaryStudentId = await db.Users.Where(u => u.Email == primaryStudentEmail).Select(u => u.Id).SingleAsync();
        await PublishSelectedHistory(db, primaryStudentId);

        var counts = new
        {
            Users = await db.Users.CountAsync(),
            Subjects = await db.Subjects.CountAsync(s => QuestionSets.Select(x => x.Name).Contains(s.Name)),
            Questions = await db.Questions.CountAsync(q => q.Prompt.StartsWith("[Demo] ")),
            Examinations = await db.Examinations.CountAsync(e => e.Description == Marker),
            Attempts = await db.ExamAttempts.CountAsync(a => historyExamIds.Contains(a.ExamId)),
            Results = await db.ExamResults.CountAsync(r => historyExamIds.Contains(r.Attempt.ExamId)),
            Activity = await db.ExamActivityLogs.CountAsync(a => historyExamIds.Contains(a.Attempt.ExamId))
        };
        Console.WriteLine($"Demo data ready: {counts.Users} users; {counts.Subjects} demo subjects; {counts.Questions} demo questions; {counts.Examinations} demo exams; {counts.Attempts} historical attempts; {counts.Results} results; {counts.Activity} synthetic activity events.");
    }

    private static async Task<User[]> EnsureUsers(WebApplication app, AppDbContext db, IPasswordHasher<User> hasher)
    {
        var users = new List<User>();
        foreach (var (key, role) in new[]
                 {
                     ("Administrator", UserRole.Administrator),
                     ("Examiner", UserRole.Examiner),
                     ("Student", UserRole.Student)
                 })
        {
            var email = app.Configuration[$"Demo:{key}:Email"]
                ?? throw new InvalidOperationException($"Initialize local {key} credentials first.");
            var existing = await db.Users.SingleOrDefaultAsync(u =>
                u.NormalizedEmail == email.ToLowerInvariant());
            if (existing is null || existing.Role != role || existing.PasswordHash is null || !existing.IsActive)
                throw new InvalidOperationException($"The configured base demo {key} account is missing, inactive or conflicts with another role.");
            if (role != UserRole.Administrator) users.Add(existing);
        }

        foreach (var seed in AdditionalUsers)
        {
            var email = app.Configuration[$"Demo:{seed.Key}:Email"] ?? seed.Email;
            if (!email.Equals(seed.Email, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Unexpected local email configured for {seed.Key}.");
            var existing = await db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == email.ToLowerInvariant());
            if (existing is not null)
            {
                if (existing.Role != seed.Role || existing.PasswordHash is null)
                    throw new InvalidOperationException($"Demo account {seed.Email} conflicts with an existing user.");
                users.Add(existing);
                continue;
            }

            var password = app.Configuration[$"Demo:{seed.Key}:Password"];
            if (string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException($"No local password is configured for {seed.Key}; run backend/Initialize-Development.ps1.");
            var user = new User { Email = seed.Email, DisplayName = seed.Name, Role = seed.Role };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            users.Add(user);
        }
        await db.SaveChangesAsync();
        return users.ToArray();
    }

    private static async Task<Dictionary<string, Subject>> EnsureSubjects(AppDbContext db)
    {
        var subjects = new Dictionary<string, Subject>(StringComparer.Ordinal);
        foreach (var item in QuestionSets)
        {
            var subject = await db.Subjects.SingleOrDefaultAsync(s => s.Name == item.Name);
            if (subject is null)
            {
                subject = new Subject { Name = item.Name, Description = "ExamSphere demonstration subject." };
                db.Subjects.Add(subject);
            }
            subjects.Add(item.Name, subject);
        }
        await db.SaveChangesAsync();
        return subjects;
    }

    private static async Task EnsureGrants(AppDbContext db, IReadOnlyDictionary<string, Subject> subjects, User[] users)
    {
        var primary = users.Single(u => u.Email.Equals("examiner@examsphere.test", StringComparison.OrdinalIgnoreCase));
        var second = users.Single(u => u.Email.Equals("examiner2@examsphere.test", StringComparison.OrdinalIgnoreCase));
        var third = users.Single(u => u.Email.Equals("examiner3@examsphere.test", StringComparison.OrdinalIgnoreCase));
        var grants = QuestionSets.Select(s => (Subject: subjects[s.Name], Examiner: primary))
            .Concat(QuestionSets.Where(s => s.Name is "Computer Networks" or "Database Management Systems")
                .Select(s => (Subject: subjects[s.Name], Examiner: second)))
            .Concat(QuestionSets.Where(s => s.Name is "Cybersecurity Fundamentals" or "C# and .NET Fundamentals")
                .Select(s => (Subject: subjects[s.Name], Examiner: third)));
        foreach (var grant in grants)
        {
            if (!await db.SubjectExaminers.AnyAsync(g =>
                    g.SubjectId == grant.Subject.Id && g.ExaminerId == grant.Examiner.Id))
                db.SubjectExaminers.Add(new SubjectExaminer
                {
                    SubjectId = grant.Subject.Id,
                    ExaminerId = grant.Examiner.Id
                });
        }
        await db.SaveChangesAsync();
    }

    private static async Task<Dictionary<string, Question[]>> EnsureQuestions(
        AppDbContext db, IReadOnlyDictionary<string, Subject> subjects)
    {
        var result = new Dictionary<string, Question[]>(StringComparer.Ordinal);
        foreach (var set in QuestionSets)
        {
            var subject = subjects[set.Name];
            var questions = new List<Question>();
            for (var index = 0; index < set.Questions.Length; index++)
            {
                var spec = set.Questions[index];
                var prompt = "[Demo] " + spec.Prompt;
                var question = await db.Questions.Include(q => q.Options)
                    .SingleOrDefaultAsync(q => q.SubjectId == subject.Id && q.Prompt == prompt);
                if (question is null)
                {
                    var values = new[] { spec.Answer }.Concat(spec.Distractors).ToArray();
                    var shift = (index + (set.Name.Length % 4)) % 4;
                    var ordered = Enumerable.Range(0, 4).Select(i => values[(i + shift) % 4]).ToArray();
                    question = new Question
                    {
                        SubjectId = subject.Id,
                        Prompt = prompt,
                        Difficulty = spec.Difficulty,
                        DefaultMarks = 3m
                    };
                    for (short optionIndex = 0; optionIndex < ordered.Length; optionIndex++)
                    {
                        question.Options.Add(new QuestionOption
                        {
                            Position = (short)(optionIndex + 1),
                            Text = ordered[optionIndex],
                            IsCorrect = ordered[optionIndex] == spec.Answer
                        });
                    }
                    db.Questions.Add(question);
                }
                else if (question.Options.Count != 4 || question.Options.Count(o => o.IsCorrect) != 1)
                    throw new InvalidOperationException($"Existing demo question '{prompt}' has an invalid option set; it was not modified.");
                questions.Add(question);
            }
            result.Add(set.Name, questions.ToArray());
        }
        await db.SaveChangesAsync();
        return result;
    }

    private static DemoExam[] BuildExams(DateTime now)
    {
        var tomorrow = now.Date.AddDays(1).AddHours(9);
        return
        [
            new("Cybersecurity Assessment", "Cybersecurity Fundamentals", 10, 30,
                now.AddHours(-2), now.AddDays(30), 3m, 18m, true),
            new("Computer Networks Quiz", "Computer Networks", 10, 20,
                now.AddHours(-1), now.AddDays(30), 2m, 12m, true),
            new("DBMS Assessment", "Database Management Systems", 10, 30,
                tomorrow, tomorrow.AddHours(3), 3m, 18m, true),
            new("C# Fundamentals", "C# and .NET Fundamentals", 10, 20,
                now.AddDays(-20), now.AddDays(-19), 3m, 18m, true),
            new("Cybersecurity Practice Test", "Cybersecurity Fundamentals", 5, 15,
                now.AddHours(1), now.AddDays(30), 3m, 9m, false),
            new("Automatic Submission Demo", "Cybersecurity Fundamentals", 5, 2,
                now.AddHours(-1), now.AddDays(30), 3m, 9m, true)
        ];
    }

    private static async Task EnsureExam(AppDbContext db, DemoExam spec, User examiner, User[] students,
        Question[] bankQuestions)
    {
        var exam = await db.Examinations.SingleOrDefaultAsync(e =>
            e.Title == spec.Title && e.Subject.Name == spec.Subject && e.Description == Marker);
        if (exam is null)
        {
            exam = new Examination
            {
                Title = spec.Title,
                SubjectId = bankQuestions[0].SubjectId,
                ExaminerId = examiner.Id,
                Description = Marker,
                Instructions = $"Demonstration examination. Duration: {spec.DurationMinutes} minutes. Work independently.",
                CreatedAtUtc = DateTime.UtcNow,
                StartsAtUtc = spec.StartsAtUtc,
                EndsAtUtc = spec.EndsAtUtc,
                DurationMinutes = spec.DurationMinutes,
                TotalMarks = spec.QuestionCount * spec.QuestionMarks,
                PassingMarks = spec.PassingMarks
            };
            db.Examinations.Add(exam);
            await db.SaveChangesAsync();
            var selected = bankQuestions.Take(spec.QuestionCount).ToArray();
            for (var i = 0; i < selected.Length; i++)
                db.ExamQuestions.Add(new ExamQuestion
                {
                    ExamId = exam.Id,
                    QuestionId = selected[i].Id,
                    Position = i + 1,
                    Marks = spec.QuestionMarks
                });
            if (spec.Published)
            {
                foreach (var student in students)
                    db.ExamAssignments.Add(new ExamAssignment { ExamId = exam.Id, StudentId = student.Id });
            }
            await db.SaveChangesAsync();
            if (spec.Published)
            {
                exam.PublicationStatus = ExamPublicationStatus.Published;
                exam.PublishedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
            return;
        }

        if (exam.ExaminerId != examiner.Id || exam.DurationMinutes != spec.DurationMinutes ||
            exam.ExamQuestions.Count != 0 && exam.PublicationStatus == ExamPublicationStatus.Draft && spec.Published)
            throw new InvalidOperationException($"The existing seeded examination '{spec.Title}' does not match the expected demonstration configuration.");
        if (!spec.Published && exam.PublicationStatus != ExamPublicationStatus.Draft)
            throw new InvalidOperationException($"The demonstration draft '{spec.Title}' has been published and will not be changed.");
        if (spec.Published && exam.PublicationStatus != ExamPublicationStatus.Published)
            throw new InvalidOperationException($"The demonstration examination '{spec.Title}' exists but is not published.");
    }

    private static async Task<long> EnsureHistoricalAttempt(AppDbContext db, Examination exam, User student,
        int correctCount, int studentIndex, Question[] bankQuestions)
    {
        var existing = await db.ExamAttempts.SingleOrDefaultAsync(a =>
            a.ExamId == exam.Id && a.StudentId == student.Id);
        if (existing is not null) return 0;
        if (!await db.ExamAssignments.AnyAsync(a => a.ExamId == exam.Id && a.StudentId == student.Id))
            db.ExamAssignments.Add(new ExamAssignment { ExamId = exam.Id, StudentId = student.Id });

        var started = exam.StartsAtUtc.AddMinutes(2 + studentIndex);
        var deadline = ExamSchedule.CalculateDeadline(exam.EndsAtUtc, started, exam.DurationMinutes);
        var attempt = new ExamAttempt
        {
            ExamId = exam.Id,
            StudentId = student.Id,
            Status = AttemptStatus.InProgress,
            StartedAtUtc = started,
            DeadlineAtUtc = deadline
        };
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync();

        var questions = await db.ExamQuestions.AsNoTracking().Where(q => q.ExamId == exam.Id)
            .OrderBy(q => q.Position).Include(q => q.Question).ThenInclude(q => q.Options)
            .ToListAsync();
        var unansweredCount = studentIndex % 4 == 3 ? 1 : 0;
        var answerCount = Math.Min(questions.Count, correctCount + (questions.Count - correctCount) - unansweredCount);
        for (var questionIndex = 0; questionIndex < answerCount; questionIndex++)
        {
            var options = questions[questionIndex].Question.Options.OrderBy(o => o.Position).ToArray();
            var correct = options.Single(o => o.IsCorrect);
            var shouldBeCorrect = questionIndex < correctCount;
            var selected = shouldBeCorrect
                ? correct
                : options.First(o => o.Id != correct.Id);
            db.StudentAnswers.Add(new StudentAnswer
            {
                AttemptId = attempt.Id,
                ExamId = exam.Id,
                QuestionId = questions[questionIndex].QuestionId,
                SelectedOptionId = selected.Id,
                SavedAtUtc = started.AddMinutes(1)
            });
        }
        await db.SaveChangesAsync();
        return attempt.Id;
    }

    private static async Task EnsureHistoricalActivity(AppDbContext db, IReadOnlyCollection<long> attemptIds)
    {
        if (attemptIds.Count == 0) return;
        var attempts = await db.ExamAttempts.Where(a => attemptIds.Contains(a.Id)).ToListAsync();
        var events = Enum.GetValues<ExamActivityType>();
        foreach (var attempt in attempts)
        {
            for (var index = 0; index < events.Length; index++)
            {
                if (await db.ExamActivityLogs.AnyAsync(log => log.AttemptId == attempt.Id &&
                        log.EventType == events[index] && log.WarningMessage == SyntheticActivity))
                    continue;
                db.ExamActivityLogs.Add(new ExamActivityLog
                {
                    AttemptId = attempt.Id,
                    EventType = events[index],
                    RecordedAtUtc = attempt.StartedAtUtc.AddSeconds(index + 1),
                    WarningMessage = SyntheticActivity
                });
            }
        }
        await db.SaveChangesAsync();
    }

    private static async Task PublishSelectedHistory(AppDbContext db, long primaryStudentId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)");
        var selected = await db.ExamResults
            .Include(r => r.Attempt)
            .Where(r => r.Attempt.Assignment.Exam.Description == Marker &&
                        r.Attempt.ActivityLogs.Any(log => log.WarningMessage == SyntheticActivity) &&
                        (r.Attempt.Assignment.Exam.Title == "C# Fundamentals" ||
                         r.Attempt.Assignment.Exam.Title == "Cybersecurity Assessment"))
            .ToListAsync();
        foreach (var result in selected)
        {
            if ((result.Attempt.StudentId == primaryStudentId ||
                 (result.Attempt.StudentId + result.Attempt.ExamId) % 2 == 0) &&
                result.PublicationStatus == ResultPublicationStatus.Unpublished)
            {
                result.PublicationStatus = ResultPublicationStatus.Published;
                result.PublishedAtUtc = DateTime.UtcNow;
            }
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
