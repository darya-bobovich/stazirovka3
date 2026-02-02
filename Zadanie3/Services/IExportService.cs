using System.Collections.Generic;
using System.Threading.Tasks;
using Zadanie3.Models;

namespace Zadanie3.Services
{
    public interface IExportService
    {
        Task ExportToExcelAsync(IEnumerable<Person> data, string filePath);
        Task ExportToXmlAsync(IEnumerable<Person> data, string filePath);
    }
}
