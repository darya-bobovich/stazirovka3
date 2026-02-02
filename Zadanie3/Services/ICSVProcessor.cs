using System.Threading.Tasks;

namespace Zadanie3.Services
{
    public interface ICSVProcessor
    {
        Task<int> ProcessFileAsync(string filePath, System.IProgress<int>? progress = null);
    }
}