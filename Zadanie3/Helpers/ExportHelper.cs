using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Zadanie3.Models;
using Zadanie3.Services;

namespace Zadanie3.Helpers
{
    public class ExportHelper
    {
        private readonly IExportService _exportService;

        public ExportHelper(IExportService exportService)
        {
            _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
        }

        // Universal export method
        public async Task<bool> ExportDataAsync(
            List<Person> data,
            string format, // "Excel" or "XML"
            string defaultFileName,
            Action<string> setStatusAction,
            Action<bool>? setButtonEnabledAction = null)
        {
            // Check if there is data to export
            if (data == null || data.Count == 0)
            {
                DialogHelper.ShowInformation("No data to export");
                return false;
            }

            using (var dialog = new SaveFileDialog())
            {
                ConfigureSaveDialog(dialog, format, defaultFileName);

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    return await PerformExportOperationAsync(
                        data,
                        dialog.FileName,
                        format,
                        setStatusAction,
                        setButtonEnabledAction);
                }
            }

            return false;
        }

        // Configure save file dialog
        private void ConfigureSaveDialog(SaveFileDialog dialog, string format, string defaultFileName)
        {
            switch (format.ToLower())
            {
                case "excel":
                    dialog.Filter = "Excel files (*.xlsx)|*.xlsx|All files (*.*)|*.*";
                    dialog.DefaultExt = "xlsx";
                    break;
                case "xml":
                    dialog.Filter = "XML files (*.xml)|*.xml|All files (*.*)|*.*";
                    dialog.DefaultExt = "xml";
                    break;
                default:
                    throw new ArgumentException($"Unsupported format: {format}");
            }

            dialog.FileName = string.IsNullOrEmpty(defaultFileName)
                ? $"export_{DateTime.Now:yyyyMMdd_HHmmss}.{format.ToLower()}"
                : defaultFileName;
            dialog.OverwritePrompt = true;
            dialog.Title = $"Export data to {format.ToUpper()}";
            dialog.AddExtension = true;
        }

        // Execute export operation
        private async Task<bool> PerformExportOperationAsync(
            List<Person> data,
            string filePath,
            string format,
            Action<string>? setStatusAction,
            Action<bool>? setButtonEnabledAction)
        {
            try
            {
                setStatusAction?.Invoke($"Exporting to {format}...");
                setButtonEnabledAction?.Invoke(false);

                await PerformExportAsync(data, filePath, format);

                setStatusAction?.Invoke($"Export to {format} completed");
                ShowSuccessMessage(filePath, format);
                return true;
            }
            catch (Exception ex)
            {
                setStatusAction?.Invoke($"Export error: {ex.Message}");
                DialogHelper.ShowError($"Error exporting to {format}: {ex.Message}");
                return false;
            }
            finally
            {
                setButtonEnabledAction?.Invoke(true);
            }
        }

        // Execute specific export type
        private async Task PerformExportAsync(List<Person> data, string filePath, string format)
        {
            switch (format.ToLower())
            {
                case "excel":
                    await _exportService.ExportToExcelAsync(data, filePath);
                    break;
                case "xml":
                    await _exportService.ExportToXmlAsync(data, filePath);
                    break;
                default:
                    throw new ArgumentException($"Unsupported export format: {format}");
            }
        }

        // Show success message
        private void ShowSuccessMessage(string filePath, string format)
        {
            DialogHelper.ShowInformation(
                $"Data successfully exported to {format} file:\n{Path.GetFileName(filePath)}",
                "Export completed");
        }
    }
}