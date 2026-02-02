using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Zadanie3.Models;

namespace Zadanie3.Services
{
    public class CSVProcessor : ICSVProcessor
    {
        private readonly IDatabaseService _databaseService;
        private const int BatchSize = 10000;  // Records per batch for bulk insert

        public CSVProcessor(IDatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
        }

        public async Task<int> ProcessFileAsync(string filePath, IProgress<int>? progress = null)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}", filePath);

            // File size validation (max 100 MB)
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length > 100 * 1024 * 1024) // 100 MB
                throw new InvalidOperationException($"File too large. Maximum size: 100 MB. Current size: {fileInfo.Length / (1024 * 1024)} MB");

            // File extension validation
            if (!Path.GetExtension(filePath).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Only .csv files are supported");

            // Calculate file hash for duplicate detection
            string fileHash = CalculateFileHash(filePath);
            string fileName = Path.GetFileName(filePath);

            // Check if file has already been processed
            if (await _databaseService.IsFileAlreadyProcessedAsync(fileHash))
            {
                throw new InvalidOperationException($"File '{fileName}' has already been uploaded.");
            }

            var peopleBatch = new List<Person>(BatchSize);
            int totalProcessed = 0;
            int lineNumber = 0;
            int skippedDuplicates = 0;
            int errorLines = 0;
            StringBuilder errorLog = new StringBuilder();

            using (var reader = new StreamReader(filePath, Encoding.UTF8))
            {
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    lineNumber++;

                    try
                    {
                        // Skip empty lines
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        // Skip comment lines (starting with #)
                        if (line.TrimStart().StartsWith("#"))
                            continue;

                        var person = ParseLine(line, lineNumber);
                        if (person != null)
                        {
                            peopleBatch.Add(person);
                        }

                        // Batch insert when batch size is reached
                        if (peopleBatch.Count >= BatchSize)
                        {
                            var inserted = await ProcessBatchAsync(peopleBatch);
                            totalProcessed += inserted;
                            skippedDuplicates += (peopleBatch.Count - inserted);
                            peopleBatch.Clear();
                            progress?.Report(totalProcessed);
                        }
                    }
                    catch (Exception ex)
                    {
                        errorLines++;
                        errorLog.AppendLine($"Line {lineNumber}: {ex.Message}");
                        Console.WriteLine($"Error on line {lineNumber}: {ex.Message}");

                        // Stop processing if too many errors
                        if (errorLines > 100)
                        {
                            throw new InvalidOperationException(
                                $"Too many errors in file. First 100 errors:\n{errorLog.ToString().Substring(0, Math.Min(errorLog.Length, 2000))}");
                        }
                    }
                }

                // Process remaining records in the last batch
                if (peopleBatch.Any())
                {
                    var inserted = await ProcessBatchAsync(peopleBatch);
                    totalProcessed += inserted;
                    skippedDuplicates += (peopleBatch.Count - inserted);
                    progress?.Report(totalProcessed);
                }
            }

            // Mark file as processed if successful
            if (totalProcessed > 0)
            {
                await _databaseService.MarkFileAsProcessedAsync(fileName, fileHash, totalProcessed);
            }

            // Log processing statistics
            if (skippedDuplicates > 0)
            {
                Console.WriteLine($"Skipped duplicates: {skippedDuplicates}");
            }

            if (errorLines > 0)
            {
                Console.WriteLine($"Lines with errors: {errorLines}");
            }

            if (totalProcessed == 0 && errorLines == 0)
            {
                throw new InvalidOperationException("File contains no valid data for import.");
            }

            return totalProcessed;
        }

        private async Task<int> ProcessBatchAsync(List<Person> batch)
        {
            try
            {
                return await _databaseService.BulkInsertAsync(batch);
            }
            catch (Exception ex)
            {
                // Additional error handling for insert failures
                throw new InvalidOperationException($"Error inserting batch: {ex.Message}", ex);
            }
        }

        private string CalculateFileHash(string filePath)
        {
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(filePath))
            {
                var hashBytes = md5.ComputeHash(stream);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();  // Convert to hex string
            }
        }

        private Person? ParseLine(string line, int lineNumber)
        {
            if (string.IsNullOrWhiteSpace(line))
                return null;

            var parts = line.Split(';');  // CSV delimiter
            if (parts.Length != 6)
                throw new FormatException($"Expected 6 semicolon-separated fields. Got {parts.Length} fields");

            var dateStr = parts[0].Trim();
            var firstName = parts[1].Trim();
            var lastName = parts[2].Trim();
            var middleName = parts[3].Trim();
            var city = parts[4].Trim();
            var country = parts[5].Trim();

            // Required fields validation
            if (string.IsNullOrWhiteSpace(firstName))
                throw new ArgumentException("First name cannot be empty");

            if (string.IsNullOrWhiteSpace(lastName))
                throw new ArgumentException("Last name cannot be empty");

            // Field length validation (matching database schema)
            if (firstName.Length > 100)
                throw new ArgumentException($"First name too long. Max 100 characters. Current: {firstName.Length}");

            if (lastName.Length > 100)
                throw new ArgumentException($"Last name too long. Max 100 characters. Current: {lastName.Length}");

            if (middleName.Length > 100)
                throw new ArgumentException($"Middle name too long. Max 100 characters. Current: {middleName.Length}");

            if (city.Length > 100)
                throw new ArgumentException($"City name too long. Max 100 characters. Current: {city.Length}");

            if (country.Length > 100)
                throw new ArgumentException($"Country name too long. Max 100 characters. Current: {country.Length}");

            // Date format validation (dd.MM.yyyy)
            if (!DateTime.TryParseExact(dateStr, "dd.MM.yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                throw new FormatException($"Invalid date format '{dateStr}'. Expected DD.MM.YYYY");
            }

            // Date range validation
            if (date > DateTime.Now)
                throw new ArgumentException($"Date cannot be in the future: {date:dd.MM.yyyy}");

            if (date.Year < 1900)
                throw new ArgumentException($"Date cannot be before 1900: {date:dd.MM.yyyy}");

            return new Person
            {
                Date = date,
                FirstName = firstName,
                LastName = lastName,
                MiddleName = string.IsNullOrWhiteSpace(middleName) ? null : middleName,
                City = string.IsNullOrWhiteSpace(city) ? null : city,
                Country = string.IsNullOrWhiteSpace(country) ? null : country
            };
        }
    }
}