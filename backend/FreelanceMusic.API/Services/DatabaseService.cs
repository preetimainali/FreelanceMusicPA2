using Microsoft.Data.Sqlite;
using System.Data;

namespace FreelanceMusic.API.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? 
                throw new ArgumentNullException("Connection string not found");
        }

        public async Task InitializeDatabaseAsync()
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            // Create Teachers table
            await CreateTeachersTableAsync(connection);
            
            // Create Students table
            await CreateStudentsTableAsync(connection);
            
            // Create Lessons table
            await CreateLessonsTableAsync(connection);
            
            // Create Bookings table
            await CreateBookingsTableAsync(connection);
            
            // Create Payments table
            await CreatePaymentsTableAsync(connection);
            
            // Create TeacherAvailability table
            await CreateTeacherAvailabilityTableAsync(connection);
            
            // Create enhanced tables
            await CreateUsersTableAsync(connection);
            await CreateEnhancedTeachersTableAsync(connection);
            await CreateTeacherInstrumentsTableAsync(connection);
            await CreateAvailabilityBlocksTableAsync(connection);
            await CreateAvailabilitySlotsTableAsync(connection);
            await CreateEnhancedLessonsTableAsync(connection);
            await CreateTeacherRatesTableAsync(connection);
            await CreateLessonFinancialsTableAsync(connection);
            await CreateLessonAttachmentsTableAsync(connection);
            await CreateMessagesTableAsync(connection);
            await CreateNotificationsTableAsync(connection);
            await CreatePayoutsTableAsync(connection);
            await CreateSimpleAvailabilityTableAsync(connection);
        }

        private async Task CreateTeachersTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Teachers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Instrument TEXT NOT NULL,
                    Bio TEXT,
                    Contact TEXT NOT NULL,
                    Rate DECIMAL(10,2) NOT NULL,
                    CustomRate DECIMAL(10,2)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateStudentsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Students (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Instrument TEXT NOT NULL,
                    Contact TEXT NOT NULL
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateLessonsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Lessons (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    StudentId INTEGER,
                    Instrument TEXT NOT NULL,
                    DateTime TEXT NOT NULL,
                    Type TEXT NOT NULL CHECK (Type IN ('in-person', 'virtual')),
                    SheetMusicPath TEXT,
                    FOREIGN KEY (TeacherId) REFERENCES Teachers (Id),
                    FOREIGN KEY (StudentId) REFERENCES Students (Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateBookingsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Bookings (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    LessonId INTEGER NOT NULL,
                    StudentId INTEGER NOT NULL,
                    TeacherId INTEGER NOT NULL,
                    DateTime TEXT NOT NULL,
                    FOREIGN KEY (LessonId) REFERENCES Lessons (Id),
                    FOREIGN KEY (StudentId) REFERENCES Students (Id),
                    FOREIGN KEY (TeacherId) REFERENCES Teachers (Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreatePaymentsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Payments (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StudentId INTEGER NOT NULL,
                    CardNumber TEXT NOT NULL,
                    ExpirationDate TEXT NOT NULL,
                    IsValid BOOLEAN NOT NULL DEFAULT 0,
                    FOREIGN KEY (StudentId) REFERENCES Students (Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateTeacherAvailabilityTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS TeacherAvailability (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    Date TEXT NOT NULL,
                    StartTime TEXT NOT NULL,
                    EndTime TEXT NOT NULL,
                    Duration INTEGER NOT NULL,
                    Type TEXT NOT NULL,
                    IsAvailable BOOLEAN NOT NULL DEFAULT 1,
                    StudentId INTEGER,
                    FOREIGN KEY (TeacherId) REFERENCES Teachers(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateUsersTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Email TEXT NOT NULL UNIQUE,
                    PasswordHash TEXT NOT NULL,
                    FirstName TEXT NOT NULL,
                    LastName TEXT NOT NULL,
                    Phone TEXT,
                    Role TEXT NOT NULL,
                    AcquisitionSource TEXT,
                    IsEmailConfirmed BOOLEAN NOT NULL DEFAULT 0,
                    EmailConfirmationToken TEXT,
                    EmailConfirmationTokenExpiry DATETIME,
                    PasswordResetToken TEXT,
                    PasswordResetTokenExpiry DATETIME,
                    CreatedAt DATETIME NOT NULL,
                    LastLoginAt DATETIME,
                    IsActive BOOLEAN NOT NULL DEFAULT 1
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateEnhancedTeachersTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS EnhancedTeachers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    DisplayName TEXT NOT NULL,
                    Bio TEXT NOT NULL,
                    ProfilePhotoUrl TEXT,
                    VideoIntroUrl TEXT,
                    Timezone TEXT NOT NULL DEFAULT 'UTC',
                    ProfileVisibility TEXT NOT NULL DEFAULT 'public',
                    TeachingExperienceYears INTEGER NOT NULL,
                    Qualifications TEXT,
                    LanguagesSpoken TEXT,
                    PrimaryLocation TEXT,
                    CustomRatePerLesson DECIMAL(10,2),
                    Currency TEXT NOT NULL DEFAULT 'USD',
                    DefaultDurationMinutes INTEGER NOT NULL DEFAULT 30,
                    CreatedAt DATETIME NOT NULL,
                    UpdatedAt DATETIME NOT NULL,
                    IsApproved BOOLEAN NOT NULL DEFAULT 0,
                    IsActive BOOLEAN NOT NULL DEFAULT 1,
                    FOREIGN KEY (UserId) REFERENCES Users(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateTeacherInstrumentsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS TeacherInstruments (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    InstrumentId INTEGER NOT NULL,
                    InstrumentName TEXT NOT NULL,
                    IsPrimary BOOLEAN NOT NULL DEFAULT 0,
                    CreatedAt DATETIME NOT NULL,
                    FOREIGN KEY (TeacherId) REFERENCES EnhancedTeachers(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateAvailabilityBlocksTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS AvailabilityBlocks (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    StartDateTime DATETIME NOT NULL,
                    EndDateTime DATETIME NOT NULL,
                    RecurrenceRule TEXT,
                    IsRecurring BOOLEAN NOT NULL DEFAULT 0,
                    RecurrenceEndDate TEXT,
                    IsActive BOOLEAN NOT NULL DEFAULT 1,
                    CreatedAt DATETIME NOT NULL,
                    UpdatedAt DATETIME NOT NULL,
                    FOREIGN KEY (TeacherId) REFERENCES EnhancedTeachers(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateAvailabilitySlotsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS AvailabilitySlots (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    AvailabilityBlockId INTEGER,
                    StartDateTime DATETIME NOT NULL,
                    EndDateTime DATETIME NOT NULL,
                    Status TEXT NOT NULL DEFAULT 'available',
                    StudentId INTEGER,
                    LessonId INTEGER,
                    CreatedAt DATETIME NOT NULL,
                    UpdatedAt DATETIME NOT NULL,
                    FOREIGN KEY (TeacherId) REFERENCES EnhancedTeachers(Id),
                    FOREIGN KEY (AvailabilityBlockId) REFERENCES AvailabilityBlocks(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateEnhancedLessonsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS EnhancedLessons (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SlotId INTEGER NOT NULL,
                    TeacherId INTEGER NOT NULL,
                    StudentId INTEGER NOT NULL,
                    InstrumentId INTEGER NOT NULL,
                    InstrumentName TEXT NOT NULL,
                    StartDateTime DATETIME NOT NULL,
                    EndDateTime DATETIME NOT NULL,
                    DurationMinutes INTEGER NOT NULL,
                    Status TEXT NOT NULL DEFAULT 'pending',
                    AppliedRate DECIMAL(10,2) NOT NULL,
                    Currency TEXT NOT NULL DEFAULT 'USD',
                    LessonType TEXT NOT NULL DEFAULT 'in-person',
                    MeetingLink TEXT,
                    TeacherNotes TEXT,
                    StudentNotes TEXT,
                    TeacherRating INTEGER,
                    StudentRating INTEGER,
                    ConfirmedAt DATETIME,
                    CompletedAt DATETIME,
                    CancelledAt DATETIME,
                    CancellationReason TEXT,
                    CreatedAt DATETIME NOT NULL,
                    UpdatedAt DATETIME NOT NULL,
                    FOREIGN KEY (SlotId) REFERENCES AvailabilitySlots(Id),
                    FOREIGN KEY (TeacherId) REFERENCES EnhancedTeachers(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateTeacherRatesTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS TeacherRates (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    Rate DECIMAL(10,2) NOT NULL,
                    Currency TEXT NOT NULL DEFAULT 'USD',
                    EffectiveFrom DATETIME NOT NULL,
                    EffectiveTo DATETIME,
                    IsActive BOOLEAN NOT NULL DEFAULT 1,
                    CreatedAt DATETIME NOT NULL,
                    FOREIGN KEY (TeacherId) REFERENCES EnhancedTeachers(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateLessonFinancialsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS LessonFinancials (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    LessonId INTEGER NOT NULL,
                    AppliedRate DECIMAL(10,2) NOT NULL,
                    PlatformFee DECIMAL(10,2) NOT NULL,
                    PayoutAmount DECIMAL(10,2) NOT NULL,
                    Currency TEXT NOT NULL DEFAULT 'USD',
                    PaymentStatus TEXT NOT NULL DEFAULT 'pending',
                    PaymentIntentId TEXT,
                    PaidAt DATETIME,
                    CreatedAt DATETIME NOT NULL,
                    UpdatedAt DATETIME NOT NULL,
                    FOREIGN KEY (LessonId) REFERENCES EnhancedLessons(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        public async Task<SqliteConnection> GetConnectionAsync()
        {
            var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();
            return connection;
        }

        private async Task CreateLessonAttachmentsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS LessonAttachments (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    LessonId INTEGER NOT NULL,
                    UploaderId INTEGER NOT NULL,
                    FileName TEXT NOT NULL,
                    FileUrl TEXT NOT NULL,
                    MimeType TEXT NOT NULL,
                    FileSize INTEGER NOT NULL,
                    Description TEXT,
                    CreatedAt DATETIME NOT NULL,
                    FOREIGN KEY (LessonId) REFERENCES EnhancedLessons(Id),
                    FOREIGN KEY (UploaderId) REFERENCES Users(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateMessagesTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Messages (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ThreadId INTEGER NOT NULL,
                    SenderId INTEGER NOT NULL,
                    RecipientId INTEGER NOT NULL,
                    Body TEXT NOT NULL,
                    AttachmentUrl TEXT,
                    AttachmentMimeType TEXT,
                    AttachmentSize INTEGER,
                    IsRead BOOLEAN NOT NULL DEFAULT 0,
                    CreatedAt DATETIME NOT NULL,
                    FOREIGN KEY (SenderId) REFERENCES Users(Id),
                    FOREIGN KEY (RecipientId) REFERENCES Users(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateNotificationsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Notifications (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    Type TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    Message TEXT NOT NULL,
                    Channel TEXT NOT NULL,
                    IsRead BOOLEAN NOT NULL DEFAULT 0,
                    IsSent BOOLEAN NOT NULL DEFAULT 0,
                    SentAt DATETIME,
                    RetryCount INTEGER NOT NULL DEFAULT 0,
                    ErrorMessage TEXT,
                    CreatedAt DATETIME NOT NULL,
                    ScheduledFor DATETIME,
                    FOREIGN KEY (UserId) REFERENCES Users(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreatePayoutsTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS Payouts (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    Amount DECIMAL(10,2) NOT NULL,
                    Currency TEXT NOT NULL DEFAULT 'USD',
                    Status TEXT NOT NULL DEFAULT 'pending',
                    RequestedAt DATETIME NOT NULL,
                    ProcessedAt DATETIME,
                    BankAccountId TEXT,
                    TransactionId TEXT,
                    FailureReason TEXT,
                    PlatformFee DECIMAL(10,2) NOT NULL DEFAULT 0,
                    NetAmount DECIMAL(10,2) NOT NULL,
                    FOREIGN KEY (TeacherId) REFERENCES EnhancedTeachers(Id)
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }

        private async Task CreateSimpleAvailabilityTableAsync(SqliteConnection connection)
        {
            var createTableCommand = connection.CreateCommand();
            createTableCommand.CommandText = @"
                CREATE TABLE IF NOT EXISTS SimpleAvailability (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TeacherId INTEGER NOT NULL,
                    Date TEXT NOT NULL,
                    StartTime TEXT NOT NULL,
                    EndTime TEXT NOT NULL,
                    Duration INTEGER NOT NULL,
                    Type TEXT NOT NULL,
                    Rate DECIMAL(10,2) NOT NULL DEFAULT 50.00,
                    IsAvailable BOOLEAN NOT NULL DEFAULT 1
                )";
            await createTableCommand.ExecuteNonQueryAsync();
        }
    }
}
