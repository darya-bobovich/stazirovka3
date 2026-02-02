using System.Windows.Forms;

namespace Zadanie3.Helpers
{
    public static class DialogHelper
    {
        // Show confirmation dialog
        public static DialogResult ShowConfirmation(string message, string title = "Confirmation")
        {
            return MessageBox.Show(
                message,
                title,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
        }

        // Show information message
        public static void ShowInformation(string message, string title = "Information")
        {
            MessageBox.Show(
                message,
                title,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // Show warning message
        public static void ShowWarning(string message, string title = "Warning")
        {
            MessageBox.Show(
                message,
                title,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        // Show error message
        public static void ShowError(string message, string title = "Error")
        {
            MessageBox.Show(
                message,
                title,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        // Show open file dialog
        public static string? ShowOpenFileDialog(string filter = "All files (*.*)|*.*", string title = "Select file")
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = filter;
                dialog.Title = title;
                dialog.Multiselect = false;
                dialog.CheckFileExists = true;
                dialog.CheckPathExists = true;

                return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
            }
        }

        // Show save file dialog
        public static string? ShowSaveFileDialog(string defaultFileName, string filter, string title = "Save file")
        {
            using (var dialog = new SaveFileDialog())
            {
                dialog.FileName = defaultFileName;
                dialog.Filter = filter;
                dialog.Title = title;
                dialog.OverwritePrompt = true;
                dialog.AddExtension = true;

                return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
            }
        }
    }
}