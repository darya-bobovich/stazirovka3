using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Zadanie3.Models;

namespace Zadanie3.Services
{
    public class DatabaseService : IDatabaseService
    {
        private readonly DatabaseContext _context;
        private const int MaxRecordsToShow = 1000000;  // Maximum records to display

        public DatabaseService(DatabaseContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // Initialize database and create necessary indexes
        public async Task InitializeDatabaseAsync()
        {
            try
            {
                await _context.Database.EnsureCreatedAsync();  // Create database if not exists
                await CreateIndexesAsync();                     // Create indexes for performance
            }
            catch (Exception ex)
            {
                throw new Exception($"Database initialization error: {ex.Message}", ex);
            }
        }

        // Create database indexes using raw SQL commands
        private async Task CreateIndexesAsync()
        {
            var sql = @"
            -- First create indexes for People table if they don't exist
            IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_People_Unique' AND object_id = OBJECT_ID('People'))
            BEGIN
                CREATE UNIQUE INDEX IX_People_Unique ON People(Date, FirstName, LastName, MiddleName, City, Country);
            END
            
            IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_People_Date' AND object_id = OBJECT_ID('People'))
            BEGIN
                CREATE INDEX IX_People_Date ON People(Date);
            END
            
            IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_People_LastName' AND object_id = OBJECT_ID('People'))
            BEGIN
                CREATE INDEX IX_People_LastName ON People(LastName);
            END
            
            IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_People_City' AND object_id = OBJECT_ID('People'))
            BEGIN
                CREATE INDEX IX_People_City ON People(City);
            END
            
            IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_People_Country' AND object_id = OBJECT_ID('People'))
            BEGIN
                CREATE INDEX IX_People_Country ON People(Country);
            END

            -- Wait for ProcessedFiles table to be created by Entity Framework
            -- Index for ProcessedFiles will be created via OnModelCreating
            -- Remove SQL index creation for ProcessedFiles from here";

            await _context.Database.ExecuteSqlRawAsync(sql);
        }

        // Get total number of records in People table
        public async Task<int> GetRecordCountAsync()
        {
            return await _context.People.CountAsync();
        }

        // Get filtered people records with optional search criteria
        public async Task<List<Person>> GetFilteredPeopleAsync(
            DateTime? date,
            string? firstName,
            string? lastName,
            string? middleName,
            string? city,
            string? country)
        {
            var query = _context.People.AsQueryable();

            if (date.HasValue)
            {
                query = query.Where(p => p.Date.Date == date.Value.Date);
            }

            if (!string.IsNullOrWhiteSpace(firstName))
            {
                query = query.Where(p => p.FirstName.Contains(firstName));
            }

            if (!string.IsNullOrWhiteSpace(lastName))
            {
                query = query.Where(p => p.LastName.Contains(lastName));
            }

            if (!string.IsNullOrWhiteSpace(middleName))
            {
                query = query.Where(p => p.MiddleName != null && p.MiddleName.Contains(middleName));
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                query = query.Where(p => p.City != null && p.City.Contains(city));
            }

            if (!string.IsNullOrWhiteSpace(country))
            {
                query = query.Where(p => p.Country != null && p.Country.Contains(country));
            }

            // If no filters applied, show all records with pagination
            if (!date.HasValue &&
                string.IsNullOrWhiteSpace(firstName) &&
                string.IsNullOrWhiteSpace(lastName) &&
                string.IsNullOrWhiteSpace(middleName) &&
                string.IsNullOrWhiteSpace(city) &&
                string.IsNullOrWhiteSpace(country))
            {
                // For displaying all records, use pagination
                return await query
                    .OrderBy(p => p.CreatedAt)
                    .Take(MaxRecordsToShow)
                    .ToListAsync();
            }
            else
            {
                // If filters applied, show limited number of results
                return await query
                    .OrderBy(p => p.CreatedAt)
                    .Take(10000) // Limit for filtered search
                    .ToListAsync();
            }
        }

        // Get all people with pagination support 
        public async Task<List<Person>> GetAllPeopleAsync(int skip = 0, int take = 1000)
        {
            var query = _context.People.OrderBy(p => p.CreatedAt);

            if (skip > 0)
            {
                query = (IOrderedQueryable<Person>)query.Skip(skip);
            }

            if (take > 0)
            {
                query = (IOrderedQueryable<Person>)query.Take(take);
            }

            return await query.ToListAsync();
        }

        public async Task<List<Person>> GetAllPeopleAsync2(int skip = 0, int take = 1000)
        {
            IQueryable<Person> query = _context.People.OrderBy(p => p.CreatedAt);

            if (skip > 0)
            {
                query = query.Skip(skip);
            }

            if (take > 0)
            {
                query = query.Take(take);
            }

            return await query.ToListAsync();
        }

        // Bulk insert using SqlBulkCopy for high-performance data insertion
        public async Task<int> BulkInsertAsync(IEnumerable<Person> people)
        {
            var connectionString = _context.Database.GetConnectionString();
            if (string.IsNullOrEmpty(connectionString))
                throw new InvalidOperationException("Connection string is not configured");

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var transaction = connection.BeginTransaction())
                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = "People";
                    bulkCopy.BatchSize = 10000;          // Records per batch
                    bulkCopy.BulkCopyTimeout = 300;      // 5 minute timeout

                    // Map source columns to destination columns
                    bulkCopy.ColumnMappings.Add("Date", "Date");
                    bulkCopy.ColumnMappings.Add("FirstName", "FirstName");
                    bulkCopy.ColumnMappings.Add("LastName", "LastName");
                    bulkCopy.ColumnMappings.Add("MiddleName", "MiddleName");
                    bulkCopy.ColumnMappings.Add("City", "City");
                    bulkCopy.ColumnMappings.Add("Country", "Country");
                    bulkCopy.ColumnMappings.Add("CreatedAt", "CreatedAt");

                    var dataTable = CreateDataTable(people);

                    try
                    {
                        await bulkCopy.WriteToServerAsync(dataTable);
                        await transaction.CommitAsync();
                        return dataTable.Rows.Count;     // Return number of inserted records
                    }
                    catch (SqlException ex)
                    {
                        await transaction.RollbackAsync();
                        // Handle unique constraint violations (duplicate records)
                        if (ex.Number == 2601 || ex.Number == 2627) // Unique index errors
                        {
                            return 0; // Return 0 as duplicates weren't inserted
                        }
                        throw new Exception($"Error inserting data: {ex.Message}", ex);
                    }
                    catch (Exception)
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }
            }
        }

        // Create DataTable from Person collection for bulk insert
        private DataTable CreateDataTable(IEnumerable<Person> people)
        {
            var dataTable = new DataTable();

            // Define columns matching database schema
            dataTable.Columns.Add("Id", typeof(int));
            dataTable.Columns.Add("Date", typeof(DateTime));
            dataTable.Columns.Add("FirstName", typeof(string));
            dataTable.Columns.Add("LastName", typeof(string));
            dataTable.Columns.Add("MiddleName", typeof(string));
            dataTable.Columns.Add("City", typeof(string));
            dataTable.Columns.Add("Country", typeof(string));
            dataTable.Columns.Add("CreatedAt", typeof(DateTime));

            // Add rows from Person collection
            foreach (var person in people)
            {
                dataTable.Rows.Add(
                    DBNull.Value,                     // Auto-increment ID will be generated
                    person.Date,
                    person.FirstName,
                    person.LastName,
                    person.MiddleName ?? (object)DBNull.Value,  // Handle null values
                    person.City ?? (object)DBNull.Value,
                    person.Country ?? (object)DBNull.Value,
                    DateTime.UtcNow                   // Set current timestamp
                );
            }

            return dataTable;
        }

        // Clear all records from database tables
        public async Task<int> ClearDatabaseAsync()
        {
            try
            {
                var count = await _context.People.CountAsync();

                // Truncate both tables (faster than Delete)
                await _context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE People");
                await _context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE ProcessedFiles");

                return count;  // Return number of records cleared
            }
            catch (Exception ex)
            {
                throw new Exception($"Error clearing database: {ex.Message}", ex);
            }
        }

        // Check if file has already been processed by comparing hash
        public async Task<bool> IsFileAlreadyProcessedAsync(string fileHash)
        {
            return await _context.ProcessedFiles
                .AnyAsync(pf => pf.FileHash == fileHash);
        }

        // Mark file as processed to prevent duplicate imports
        public async Task MarkFileAsProcessedAsync(string fileName, string fileHash, int recordCount)
        {
            var processedFile = new ProcessedFile
            {
                FileName = fileName,
                FileHash = fileHash,
                RecordCount = recordCount,
                UploadedAt = DateTime.UtcNow
            };

            _context.ProcessedFiles.Add(processedFile);
            await _context.SaveChangesAsync();
        }
    }
}