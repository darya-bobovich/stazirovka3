using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace Zadanie3.Models
{
    public class DatabaseContext : DbContext
    {
        // DbSet properties represent database tables
        public DbSet<Person> People { get; set; }              
        public DbSet<ProcessedFile> ProcessedFiles { get; set; }  

        // Configure database connection and provider settings
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // Check if configuration hasn't been set already 
            if (!optionsBuilder.IsConfigured)
            {
                // Build configuration from appsettings.json file
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())  
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .Build();

                
                var connectionString = configuration.GetConnectionString("DefaultConnection");

                // Configure SQL Server provider with advanced options
                optionsBuilder.UseSqlServer(
                    connectionString,
                    sqlServerOptions =>
                    {
                        // Enable automatic retry on transient failures (network issues, etc.)
                        sqlServerOptions.EnableRetryOnFailure(
                            maxRetryCount: 5,                              // Try up to 5 times
                            maxRetryDelay: TimeSpan.FromSeconds(30),       // Max 30 seconds between retries
                            errorNumbersToAdd: null);                      // Additional SQL error codes to retry

                        sqlServerOptions.CommandTimeout(600);               // 10 minute timeout for long operations
                    });
            }
        }

        // Configure database schema, relationships, and constraints
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);  

            // Configuration for Person entity
            modelBuilder.Entity<Person>(entity =>
            {
                entity.ToTable("People");  // Explicit table name mapping

                // prevents duplicate records based on these fields
                entity.HasIndex(p => new
                {
                    p.Date,
                    p.FirstName,
                    p.LastName,
                    p.MiddleName,
                    p.City,
                    p.Country
                })
                .HasDatabaseName("IX_People_Unique")  // Custom index name in database
                .IsUnique();                          // Enforces uniqueness constraint

                // Additional indexes for query optimization 
                entity.HasIndex(p => p.Date)
                    .HasDatabaseName("IX_People_Date");        

                entity.HasIndex(p => p.LastName)
                    .HasDatabaseName("IX_People_LastName");    

                entity.HasIndex(p => p.City)
                    .HasDatabaseName("IX_People_City");        

                entity.HasIndex(p => p.Country)
                    .HasDatabaseName("IX_People_Country");     
            });

            // Configuration for ProcessedFile entity
            modelBuilder.Entity<ProcessedFile>(entity =>
            {
                entity.ToTable("ProcessedFiles");  // Explicit table name mapping

                // Index on FileHash to prevent duplicate file processing
                entity.HasIndex(p => p.FileHash)
                    .HasDatabaseName("IX_ProcessedFiles_FileHash")
                    .IsUnique();  // Ensures FileHash is unique across all records
            });
        }
    }
}