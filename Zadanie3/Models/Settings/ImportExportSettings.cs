using System.Collections.Generic;

namespace Zadanie3.Models.Settings
{
    public class ImportExportSettings
    {
        public ImportSettings Import { get; set; } = new ImportSettings();      // Import configuration
        public ExportSettings Export { get; set; } = new ExportSettings();      // Export configuration
        public UISettings UI { get; set; } = new UISettings();                  // UI configuration
    }

    public class ImportSettings
    {
        public int MaxFileSizeMB { get; set; } = 1024;                           // Maximum allowed file size
        public string DefaultEncoding { get; set; } = "UTF-8";                   // Default text encoding
        public List<string> DateFormats { get; set; } = new List<string> { "dd.MM.yyyy" };  // Supported date formats
        public string FieldSeparator { get; set; } = ";";                        // CSV field separator
        public bool SkipInvalidRows { get; set; } = true;                        // Skip invalid rows during import
        public bool LogImportErrors { get; set; } = true;                        // Enable import error logging
    }

    public class ExportSettings
    {
        public ExcelSettings Excel { get; set; } = new ExcelSettings();          // Excel export settings
        public XmlSettings Xml { get; set; } = new XmlSettings();                // XML export settings
        public int ChunkSize { get; set; } = 50000;                              // Data processing chunk size
    }

    public class ExcelSettings
    {
        public string DefaultFileName { get; set; } = "export_{datetime:yyyyMMdd_HHmmss}.xlsx";  // Default Excel filename pattern
        public int MaxRecordsPerFile { get; set; } = 1000000;                    // Maximum records per Excel file
        public bool IncludeHeaders { get; set; } = true;                         // Include column headers
    }

    public class XmlSettings
    {
        public string DefaultFileName { get; set; } = "export_{datetime:yyyyMMdd_HHmmss}.xml";   // Default XML filename pattern
        public int MaxRecordsPerFile { get; set; } = 1000000;                    // Maximum records per XML file
        public string RootElementName { get; set; } = "TestProgram";             // Root XML element name
        public string RecordElementName { get; set; } = "Record";                // Individual record element name
    }

    public class UISettings
    {
        public string Theme { get; set; } = "Default";                           // Application theme
        public string Language { get; set; } = "ru-RU";                          // Interface language
        public int ShowPreviewRecords { get; set; } = 100;                       // Number of records to show in preview
    }
}