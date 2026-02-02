using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Zadanie3.Models;

namespace Zadanie3.Services
{
    public class ExportService : IExportService
    {
        // Export data to Excel format using OpenXML
        public async Task ExportToExcelAsync(IEnumerable<Person> data, string filePath)
        {
            await Task.Run(() =>
            {
                using (var spreadsheet = SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook))
                {
                    var workbookPart = spreadsheet.AddWorkbookPart();
                    workbookPart.Workbook = new Workbook();

                    var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                    var sheetData = new SheetData();
                    worksheetPart.Worksheet = new Worksheet(sheetData);

                    // Create workbook sheets
                    var sheets = spreadsheet.WorkbookPart!.Workbook.AppendChild(new Sheets());
                    var sheet = new Sheet()
                    {
                        Id = spreadsheet.WorkbookPart.GetIdOfPart(worksheetPart),
                        SheetId = 1,
                        Name = "Data"  // Sheet name
                    };
                    sheets.Append(sheet);

                    // Headers row
                    var headerRow = new Row();
                    headerRow.Append(
                        CreateCell("Date"),
                        CreateCell("First Name"),
                        CreateCell("Last Name"),
                        CreateCell("Middle Name"),
                        CreateCell("City"),
                        CreateCell("Country")
                    );
                    sheetData.AppendChild(headerRow);

                    // Data rows
                    foreach (var person in data)
                    {
                        if (person == null) continue;

                        var row = new Row();
                        row.Append(
                            CreateCell(person.Date.ToString("dd.MM.yyyy")),
                            CreateCell(person.FirstName ?? string.Empty),
                            CreateCell(person.LastName ?? string.Empty),
                            CreateCell(person.MiddleName ?? string.Empty),
                            CreateCell(person.City ?? string.Empty),
                            CreateCell(person.Country ?? string.Empty)
                        );
                        sheetData.AppendChild(row);
                    }

                    workbookPart.Workbook.Save();
                }
            });
        }

        // Helper method to create Excel cell with text
        private Cell CreateCell(string text)
        {
            return new Cell()
            {
                CellValue = new CellValue(text),
                DataType = CellValues.String
            };
        }

        // Export data to XML format
        public async Task ExportToXmlAsync(IEnumerable<Person> data, string filePath)
        {
            await Task.Run(() =>
            {
                var xmlDocument = new XDocument(
                    new XElement("TestProgram",  // Root element
                        data.Select((person, index) =>
                        {
                            if (person == null) return null;

                            // Create XML record for each person
                            return new XElement("Record",
                                new XAttribute("id", index + 1),  // Sequential ID
                                new XElement("Date", person.Date.ToString("dd.MM.yyyy")),
                                new XElement("FirstName", person.FirstName ?? string.Empty),
                                new XElement("LastName", person.LastName ?? string.Empty),
                                new XElement("SurName", person.MiddleName ?? string.Empty),  // Note: SurName for MiddleName
                                new XElement("City", person.City ?? string.Empty),
                                new XElement("Country", person.Country ?? string.Empty)
                            );
                        })
                        .Where(x => x != null)  // Filter out null records
                    )
                );

                xmlDocument.Save(filePath);  // Save XML to file
            });
        }
    }
}