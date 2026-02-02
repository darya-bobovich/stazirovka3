using Microsoft.Extensions.Configuration;
using System;
using System.IO;

namespace Zadanie3.Configuration
{
    public static class ConfigurationManager
    {
        private static IConfiguration _configuration; // Stores configuration instance

        // initializes config once
        static ConfigurationManager()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            _configuration = builder.Build(); // Build and store configuration
        }

        // Public property to access entire configuration
        public static IConfiguration Configuration => _configuration;

        // Gets connection string 
        public static string? GetConnectionString(string name = "DefaultConnection")
        {
            return _configuration.GetConnectionString(name);
        }

        // Gets section as strongly-typed object
        public static T? GetSection<T>(string sectionName) where T : class, new()
        {
            return _configuration.GetSection(sectionName).Get<T>();
        }

        // Gets simple setting value by key
        public static string? GetSetting(string key)
        {
            return _configuration[key];
        }
    }
}