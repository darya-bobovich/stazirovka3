using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Zadanie3.Services
{
    public static class InputValidator
    {
        // Validate person name fields 
        public static ValidationResult ValidateName(string? name, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(name))
                return ValidationResult.Valid();

            if (name.Length > 100)
                return ValidationResult.Error($"{fieldName} cannot exceed 100 characters");

            return ValidationResult.Valid();
        }

        // Validate city name
        public static ValidationResult ValidateCity(string? city)
        {
            if (string.IsNullOrWhiteSpace(city))
                return ValidationResult.Valid();

            if (city.Length > 100)
                return ValidationResult.Error("City name cannot exceed 100 characters");

            return ValidationResult.Valid();
        }

        // Validate country name
        public static ValidationResult ValidateCountry(string? country)
        {
            if (string.IsNullOrWhiteSpace(country))
                return ValidationResult.Valid();

            if (country.Length > 100)
                return ValidationResult.Error("Country name cannot exceed 100 characters");

            return ValidationResult.Valid();
        }

        // Validate date format (dd.MM.yyyy) and range
        public static ValidationResult ValidateDate(string? dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return ValidationResult.Valid();

            if (!DateTime.TryParseExact(dateString, "dd.MM.yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                return ValidationResult.Error("Invalid date format. Use DD.MM.YYYY");
            }

            if (date > DateTime.Now)
                return ValidationResult.Error("Date cannot be in the future");

            if (date.Year < 1900)
                return ValidationResult.Error("Date cannot be before 1900");

            return ValidationResult.Valid();
        }

        // Validate filename 
        public static ValidationResult ValidateFileName(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return ValidationResult.Error("File name cannot be empty");

            var invalidChars = Path.GetInvalidFileNameChars();
            if (fileName.Any(c => invalidChars.Contains(c)))
                return ValidationResult.Error($"File name contains invalid characters");

            return ValidationResult.Valid();
        }

        // Validate file path exists and has correct extension
        public static ValidationResult ValidateFilePath(string? filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return ValidationResult.Error("File path cannot be empty");

            if (!File.Exists(filePath))
                return ValidationResult.Error("File does not exist");

            var extension = Path.GetExtension(filePath).ToLower();
            if (extension != ".csv")
                return ValidationResult.Error("Only CSV files are supported");

            return ValidationResult.Valid();
        }
    }

    // Result class for validation operations
    public class ValidationResult
    {
        public bool IsValid { get; }          // Whether validation passed
        public string? ErrorMessage { get; }  // Error message if validation failed

        private ValidationResult(bool isValid, string? errorMessage = null)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static ValidationResult Valid() => new ValidationResult(true);  // Success result
        public static ValidationResult Error(string message) => new ValidationResult(false, message);  // Error result
    }
}