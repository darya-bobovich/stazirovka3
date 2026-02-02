using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Zadanie3.Models;

namespace Zadanie3.Services
{
    public interface IDatabaseService
    {
        // Initialize database schema and indexes
        Task InitializeDatabaseAsync();

        // High-performance bulk insert for large datasets
        Task<int> BulkInsertAsync(IEnumerable<Person> people);

        // Get total number of records in database
        Task<int> GetRecordCountAsync();

        // Get filtered records with optional search criteria
        Task<List<Person>> GetFilteredPeopleAsync(
            DateTime? date,         
            string firstName,      
            string lastName,         
            string middleName,      
            string city,             
            string country);         

        // Get all records with pagination support
        Task<List<Person>> GetAllPeopleAsync(int skip = 0, int take = 1000);

        // Clear all records from database tables
        Task<int> ClearDatabaseAsync();

        // File processing tracking methods
        Task<bool> IsFileAlreadyProcessedAsync(string fileHash);          // Check if file already processed
        Task MarkFileAsProcessedAsync(string fileName, string fileHash, int recordCount);  // Track processed files
    }
}