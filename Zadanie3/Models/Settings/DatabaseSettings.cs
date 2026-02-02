namespace Zadanie3.Models.Settings
{
    public class DatabaseSettings
    {
        public int BatchSize { get; set; } = 10000;              // Default batch size for operations
        public int CommandTimeout { get; set; } = 600;           // SQL command timeout in seconds
        public bool EnableRetryOnFailure { get; set; } = true;   // Enable retry on database failures
        public int MaxRetryCount { get; set; } = 5;              // Maximum number of retry attempts
        public int MaxRetryDelaySeconds { get; set; } = 30;      // Maximum delay between retries
        public bool UseBulkInsert { get; set; } = true;          // Use bulk insert for better performance
        public int BulkInsertBatchSize { get; set; } = 50000;    // Batch size for bulk insert operations
    }
}