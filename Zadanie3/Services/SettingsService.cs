using Zadanie3.Configuration;
using Zadanie3.Models.Settings;
using System;

namespace Zadanie3.Services
{
    public class SettingsService
    {
        // Get general application settings from configuration
        public AppSettings? GetAppSettings()
        {
            return ConfigurationManager.GetSection<AppSettings>("AppSettings");
        }

        // Get database-related settings from configuration
        public DatabaseSettings? GetDatabaseSettings()
        {
            return ConfigurationManager.GetSection<DatabaseSettings>("DatabaseSettings");
        }

        // Get import/export specific settings from configuration
        public ImportExportSettings? GetImportExportSettings()
        {
            return ConfigurationManager.GetSection<ImportExportSettings>("ImportExportSettings");
        }

        // Generate export filename based on format and configuration
        public string GetExportFileName(string format)
        {
            var settings = GetImportExportSettings();
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");  // Current timestamp

            return format.ToLower() switch
            {
                "excel" => settings?.Export?.Excel?.DefaultFileName?.Replace("{datetime}", timestamp)
                    ?? $"export_{timestamp}.xlsx",  // Default if not configured
                "xml" => settings?.Export?.Xml?.DefaultFileName?.Replace("{datetime}", timestamp)
                    ?? $"export_{timestamp}.xml",   // Default if not configured
                _ => $"export_{timestamp}.{format.ToLower()}"  // Fallback for other formats
            };
        }
    }
}