using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zadanie3.Models
{
    public class Person
    {
        [Key]  // Marks this as the primary key
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]  
        public int Id { get; set; }

        [Required]  // Field is mandatory
        public DateTime Date { get; set; }

        [Required]
        [MaxLength(100)]  // Maximum length constraint for database column
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? MiddleName { get; set; }  

        [MaxLength(100)]
        public string? City { get; set; }  

        [MaxLength(100)]
        public string? Country { get; set; } 

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;  // Auto-set timestamp
    }

    public class ProcessedFile
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(500)]  // Maximum filename length
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]  
        public string FileHash { get; set; } = string.Empty;  // For duplicate detection

        [Required]
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;  // Upload timestamp

        public int RecordCount { get; set; }  // Number of records imported from file
    }
}