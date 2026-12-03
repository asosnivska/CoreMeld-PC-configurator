using System.Data.Common;
using System.Net.Sockets;
using CoreMeld.BLL.Logging;
using CoreMeld.DAL;
using CoreMeld.Domain.Exceptions;
using CoreMeld.Domain.Interfaces.Repositories;
using CoreMeld.Domain.Models;
using Microsoft.Extensions.Logging;

namespace CoreMeld.BLL.Tests.Logging;

public sealed class LoggingTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "coremeld-tests-" + Guid.NewGuid());
    private string FilePath => Path.Combine(_folder, "errors.log");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static LogEntry Entry(string message = "boom")
        => new(Guid.NewGuid(), DateTimeOffset.UtcNow, "Error", "test", message,
            null, null, null, Guid.NewGuid(), Guid.NewGuid(), "1.0");

    private sealed class FakeLogRepository : ILogRepository
    {
        public List<LogEntry> Saved { get; } = [];
        public Func<LogEntry, Exception?> Fail { get; set; } = _ => null;

        public Task AddAsync(LogEntry entry)
        {
            if (Fail(entry) is { } error)
                return Task.FromException(error);
            Saved.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDbException(string? sqlState) : DbException("db")
    {
        public override string? SqlState => sqlState;
    }

    [Fact]
    public void LogFile_AppendReadRemove_KeepsOrder()
    {
        var file = new LogFile(FilePath);
        var first = Entry("1");
        var second = Entry("2");
        file.Append(first);
        file.Append(second);

        Assert.Equal(["1", "2"], file.Read(10).Select(e => e.Message));

        file.Remove([first.Id]);

        Assert.Equal(["2"], file.Read(10).Select(e => e.Message));
    }

    [Fact]
    public void LogFile_TwoInstancesOnOneFile_DoNotLoseEntries()
    {
        var first = new LogFile(FilePath);
        var second = new LogFile(FilePath);

        Parallel.For(0, 200, i => (i % 2 == 0 ? first : second).Append(Entry(i.ToString())));

        Assert.Equal(200, first.Read(1000).Count);
    }

    [Fact]
    public void LogFile_OverLimit_DropsOldestAndStaysUnderLimit()
    {
        var file = new LogFile(FilePath, maxBytes: 4000);
        for (var i = 0; i < 100; i++)
            file.Append(Entry(i.ToString()));

        var messages = file.Read(1000).Select(e => e.Message).ToList();

        Assert.True(new FileInfo(FilePath).Length <= 4000);
        Assert.Equal("99", messages[^1]);
        Assert.DoesNotContain("0", messages);
    }

    [Fact]
    public void LogFile_BrokenLine_IsSkipped()
    {
        var file = new LogFile(FilePath);
        file.Append(Entry("ok"));
        File.AppendAllText(FilePath, "{\"Id\": \"cut");

        Assert.Equal("ok", Assert.Single(file.Read(10)).Message);
    }

    [Fact]
    public async Task Shipper_DatabaseAvailable_SendsAndEmptiesQueue()
    {
        var file = new LogFile(FilePath);
        file.Append(Entry("1"));
        file.Append(Entry("2"));
        var repository = new FakeLogRepository();

        await new LogShipper(file) { Repository = repository }.FlushAsync();

        Assert.Equal(2, repository.Saved.Count);
        Assert.Empty(file.Read(10));
    }

    [Fact]
    public async Task Shipper_NoConnection_KeepsEntriesAndSendsThemLater()
    {
        var file = new LogFile(FilePath);
        file.Append(Entry());
        var repository = new FakeLogRepository { Fail = _ => new FakeDbException(null) };
        var shipper = new LogShipper(file) { Repository = repository };

        await shipper.FlushAsync();
        Assert.Single(file.Read(10));

        repository.Fail = _ => null;
        await shipper.FlushAsync();

        Assert.Single(repository.Saved);
        Assert.Empty(file.Read(10));
    }

    [Fact]
    public async Task Shipper_EntryRejectedByDatabase_DoesNotBlockTheQueue()
    {
        var file = new LogFile(FilePath);
        file.Append(Entry("bad"));
        file.Append(Entry("good"));
        var repository = new FakeLogRepository
        {
            Fail = e => e.Message == "bad" ? new FakeDbException("22001") : null
        };

        await new LogShipper(file) { Repository = repository }.FlushAsync();

        Assert.Equal("good", Assert.Single(repository.Saved).Message);
        Assert.Empty(file.Read(10));
    }

    [Fact]
    public void Logger_Error_IsQueuedWithDetailsAndLastAction()
    {
        var file = new LogFile(FilePath);
        var installation = Guid.NewGuid();
        using var provider = new QueuedLoggerProvider(file, new LogShipper(file), installation, "2.0");
        var logger = provider.CreateLogger("source");
        UserActions.Record("Пошук деталі");

        logger.LogInformation("not stored");
        logger.LogError(new InvalidOperationException("Host=x;Password=secret;"), "Не вдалося");

        var entry = Assert.Single(file.Read(10));
        Assert.Equal("Error", entry.Level);
        Assert.Equal("Не вдалося", entry.Message);
        Assert.Equal(typeof(InvalidOperationException).FullName, entry.ExceptionType);
        Assert.DoesNotContain("secret", entry.StackTrace);
        Assert.Equal("Пошук деталі", entry.LastAction);
        Assert.Equal(installation, entry.InstallationId);
    }

    [Theory]
    [InlineData("Password=abc123;Host=x", "Password=***;Host=x")]
    [InlineData("pwd = 'a b';", "pwd=***;")]
    public void Sanitizer_HidesPasswords(string text, string expected)
    {
        Assert.Equal(expected, LogSanitizer.Clean(text, 100));
    }

    [Fact]
    public void Sanitizer_HidesProfileFolderAndCutsLongText()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Assert.Equal("%USERPROFILE%", LogSanitizer.Clean(profile, 100));
        Assert.Equal(5, LogSanitizer.Clean(new string('a', 50), 5).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyConnectionString_GivesItsOwnMessage(string connectionString)
    {
        var exception = Assert.Throws<DatabaseNotConfiguredException>(
            () => new DbConnectionManager(connectionString).CreateConnection());

        Assert.Equal(ErrorMessages.NotConfigured, ErrorMessages.For(exception, "x"));
    }

    [Fact]
    public void ErrorMessages_MapsFailuresToUserText()
    {
        Assert.Equal(ErrorMessages.NoConnection, ErrorMessages.For(new FakeDbException(null), "x"));
        Assert.Equal(ErrorMessages.NoConnection,
            ErrorMessages.For(new InvalidOperationException("wrap", new SocketException()), "x"));
        Assert.Equal(ErrorMessages.Database, ErrorMessages.For(new FakeDbException("42P01"), "x"));
        Assert.Equal(ErrorMessages.BadCatalogData, ErrorMessages.For(new InvalidDataException(), "x"));
        Assert.Equal("x", ErrorMessages.For(new InvalidOperationException(), "x"));
    }
}
