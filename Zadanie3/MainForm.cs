using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Zadanie3.Models;
using Zadanie3.Services;
using Zadanie3.Helpers;

namespace Zadanie3
{
    public partial class MainForm : Form
    {
        private readonly DatabaseContext _context;
        private readonly ICSVProcessor _csvProcessor;
        private readonly IExportService _exportService;
        private readonly IDatabaseService _databaseService;
        private readonly ExportHelper _exportHelper;

        private DataTable? _dataTable;
        private int _currentPage = 0;
        private const int PageSize = 1000; // Records per page
        private int _totalRecords = 0;

        public MainForm()
        {
            InitializeComponent();

            // Initialize services
            _context = new DatabaseContext();
            _databaseService = new DatabaseService(_context);
            _csvProcessor = new CSVProcessor(_databaseService);
            _exportService = new ExportService();
            _exportHelper = new ExportHelper(_exportService);


            _dataTable = new DataTable();
            InitializeDataTable();


            InitializeDatabase();


            ConnectEventHandlers();


            InitializePagination();
        }

        private void InitializeDataTable()
        {
            if (_dataTable == null) return;

            // Define columns matching Person model
            _dataTable.Columns.Add("Id", typeof(int));
            _dataTable.Columns.Add("Date", typeof(DateTime));
            _dataTable.Columns.Add("FirstName", typeof(string));
            _dataTable.Columns.Add("LastName", typeof(string));
            _dataTable.Columns.Add("MiddleName", typeof(string));
            _dataTable.Columns.Add("City", typeof(string));
            _dataTable.Columns.Add("Country", typeof(string));
            _dataTable.Columns.Add("CreatedAt", typeof(DateTime));

            dataGridView1.DataSource = _dataTable;  // Bind DataTable to DataGridView
        }

        private void InitializePagination()
        {
            // Add pagination controls
            var btnPrev = new Button { Text = "◀ Previous", Location = new System.Drawing.Point(16, 170), Size = new System.Drawing.Size(100, 30) };
            var btnNext = new Button { Text = "Next ▶", Location = new System.Drawing.Point(130, 170), Size = new System.Drawing.Size(100, 30) };
            var lblPageInfo = new Label { Location = new System.Drawing.Point(240, 175), Size = new System.Drawing.Size(200, 25), Text = "Page: 0" };

            // Pagination button click handlers
            btnPrev.Click += async (s, e) => await NavigateToPage(_currentPage - 1);
            btnNext.Click += async (s, e) => await NavigateToPage(_currentPage + 1);

            // Add controls to form
            this.Controls.Add(btnPrev);
            this.Controls.Add(btnNext);
            this.Controls.Add(lblPageInfo);

            // Adjust other control positions
            buttonImport.Location = new System.Drawing.Point(16, 210);
            buttonExportExcel.Location = new System.Drawing.Point(186, 210);
            buttonExportXml.Location = new System.Drawing.Point(356, 210);
            buttonClearDB.Location = new System.Drawing.Point(526, 210);
            progressBar1.Location = new System.Drawing.Point(720, 210);
            dataGridView1.Location = new System.Drawing.Point(16, 266);
        }

        // Initialize database and load initial data
        private async void InitializeDatabase()
        {
            try
            {
                SetStatus("Initializing database...");
                await _databaseService.InitializeDatabaseAsync();

                _totalRecords = await _databaseService.GetRecordCountAsync();
                SetStatus($"Database ready. Records: {_totalRecords:N0}");

                // Load first page of data
                await LoadPageAsync(0);
            }
            catch (Exception ex)
            {
                SetStatus($"Error: {ex.Message}");
                DialogHelper.ShowError($"Database error: {ex.Message}");
            }
        }

        // Connect all event handlers with null-forgiving operators
        private void ConnectEventHandlers()
        {
            // Text change handlers
            textBoxFirstName.TextChanged += textBoxFirstName_TextChanged!;
            textBoxLastName.TextChanged += textBoxLastName_TextChanged!;
            textBoxMiddleName.TextChanged += textBoxMiddleName_TextChanged!;
            textBoxCity.TextChanged += textBoxCity_TextChanged!;
            textBoxCountry.TextChanged += textBoxCountry_TextChanged!;

            // Key press handlers for input validation
            textBoxFirstName.KeyPress += TextBoxName_KeyPress!;
            textBoxLastName.KeyPress += TextBoxName_KeyPress!;
            textBoxMiddleName.KeyPress += TextBoxName_KeyPress!;
            textBoxCity.KeyPress += TextBoxCityCountry_KeyPress!;
            textBoxCountry.KeyPress += TextBoxCityCountry_KeyPress!;

            // Button click handlers
            buttonFilter.Click += buttonFilter_Click!;
            buttonReset.Click += buttonReset_Click!;
            buttonImport.Click += buttonImport_Click!;
            buttonExportExcel.Click += buttonExportExcel_Click!;
            buttonExportXml.Click += buttonExportXml_Click!;
            buttonClearDB.Click += buttonClearDB_Click!;
            checkBoxDate.CheckedChanged += checkBoxDate_CheckedChanged!;

            // Form closing handler
            this.FormClosing += MainForm_FormClosing!;
        }

        // Load specific page of data
        private async Task LoadPageAsync(int pageNumber)
        {
            try
            {
                SetStatus($"Loading page {pageNumber + 1}...");

                int skip = pageNumber * PageSize;
                var people = await _databaseService.GetAllPeopleAsync(skip, PageSize);

                _dataTable?.Clear();
                if (_dataTable != null)
                {
                    foreach (var person in people)
                    {
                        _dataTable.Rows.Add(
                            person.Id,
                            person.Date,
                            person.FirstName,
                            person.LastName,
                            person.MiddleName ?? (object)DBNull.Value,
                            person.City ?? (object)DBNull.Value,
                            person.Country ?? (object)DBNull.Value,
                            person.CreatedAt
                        );
                    }
                }

                _currentPage = pageNumber;
                SetStatus($"Loaded records: {people.Count}. Total records in DB: {_totalRecords:N0}");
                UpdatePaginationInfo();
            }
            catch (Exception ex)
            {
                SetStatus($"Load error: {ex.Message}");
                DialogHelper.ShowError($"Error loading data: {ex.Message}");
            }
        }

        // Navigate to specific page
        private async Task NavigateToPage(int pageNumber)
        {
            if (pageNumber < 0) return;

            int totalPages = (int)Math.Ceiling((double)_totalRecords / PageSize);
            if (pageNumber >= totalPages) return;

            await LoadPageAsync(pageNumber);
        }

        // Update pagination display
        private void UpdatePaginationInfo()
        {
            int totalPages = (int)Math.Ceiling((double)_totalRecords / PageSize);

            // Find and update page info label
            foreach (Control control in this.Controls)
            {
                if (control is Label label && label.Location.X == 240)
                {
                    label.Text = $"Page: {_currentPage + 1} of {totalPages}";
                    break;
                }
            }
        }

        // Load data with applied filters
        private async Task LoadDataAsync()
        {
            try
            {
                SetStatus("Loading data...");

                // Get filter values
                DateTime? filterDate = checkBoxDate.Checked ? dateTimePicker1.Value : null;
                string? filterFirstName = textBoxFirstName.Text.Trim();
                string? filterLastName = textBoxLastName.Text.Trim();
                string? filterMiddleName = textBoxMiddleName.Text.Trim();
                string? filterCity = textBoxCity.Text.Trim();
                string? filterCountry = textBoxCountry.Text.Trim();

                // Check if filters are applied
                bool hasFilters = filterDate.HasValue ||
                                 !string.IsNullOrWhiteSpace(filterFirstName) ||
                                 !string.IsNullOrWhiteSpace(filterLastName) ||
                                 !string.IsNullOrWhiteSpace(filterMiddleName) ||
                                 !string.IsNullOrWhiteSpace(filterCity) ||
                                 !string.IsNullOrWhiteSpace(filterCountry);

                if (hasFilters)
                {
                    // Use filtered search method
                    var people = await _databaseService.GetFilteredPeopleAsync(
                        filterDate,
                        filterFirstName,
                        filterLastName,
                        filterMiddleName,
                        filterCity,
                        filterCountry
                    );

                    _dataTable?.Clear();
                    if (_dataTable != null)
                    {
                        foreach (var person in people)
                        {
                            _dataTable.Rows.Add(
                                person.Id,
                                person.Date,
                                person.FirstName,
                                person.LastName,
                                person.MiddleName ?? (object)DBNull.Value,
                                person.City ?? (object)DBNull.Value,
                                person.Country ?? (object)DBNull.Value,
                                person.CreatedAt
                            );
                        }
                    }

                    SetStatus($"Records found: {people.Count}");
                }
                else
                {
                    // No filters - return to paginated view
                    _totalRecords = await _databaseService.GetRecordCountAsync();
                    await LoadPageAsync(0);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"Load error: {ex.Message}");
                DialogHelper.ShowError($"Error loading data: {ex.Message}");
            }
        }

        #region Input Validation

        private void textBoxFirstName_TextChanged(object sender, EventArgs e)
        {
            ValidateFilterInputs();
        }

        private void textBoxLastName_TextChanged(object sender, EventArgs e)
        {
            ValidateFilterInputs();
        }

        private void textBoxMiddleName_TextChanged(object sender, EventArgs e)
        {
            ValidateFilterInputs();
        }

        private void textBoxCity_TextChanged(object sender, EventArgs e)
        {
            ValidateFilterInputs();
        }

        private void textBoxCountry_TextChanged(object sender, EventArgs e)
        {
            ValidateFilterInputs();
        }

        // Validate name input 
        private void TextBoxName_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsLetter(e.KeyChar) &&
                e.KeyChar != '-' &&
                e.KeyChar != '\'' &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // Validate city/country input 
        private void TextBoxCityCountry_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsLetter(e.KeyChar) &&
                e.KeyChar != ' ' &&
                e.KeyChar != '-' &&
                e.KeyChar != '\'' &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // Validate all filter inputs
        private void ValidateFilterInputs()
        {
            bool hasErrors = false;

            // First name validation
            var firstNameResult = InputValidator.ValidateName(textBoxFirstName.Text, "First Name");
            if (!firstNameResult.IsValid)
            {
                hasErrors = true;
                errorProvider1.SetError(textBoxFirstName, firstNameResult.ErrorMessage ?? "Unknown error");
            }
            else
            {
                errorProvider1.SetError(textBoxFirstName, "");
            }

            // Last name validation
            var lastNameResult = InputValidator.ValidateName(textBoxLastName.Text, "Last Name");
            if (!lastNameResult.IsValid)
            {
                hasErrors = true;
                errorProvider1.SetError(textBoxLastName, lastNameResult.ErrorMessage ?? "Unknown error");
            }
            else
            {
                errorProvider1.SetError(textBoxLastName, "");
            }

            // Middle name validation
            var middleNameResult = InputValidator.ValidateName(textBoxMiddleName.Text, "Middle Name");
            if (!middleNameResult.IsValid)
            {
                hasErrors = true;
                errorProvider1.SetError(textBoxMiddleName, middleNameResult.ErrorMessage ?? "Unknown error");
            }
            else
            {
                errorProvider1.SetError(textBoxMiddleName, "");
            }

            // City validation
            var cityResult = InputValidator.ValidateCity(textBoxCity.Text);
            if (!cityResult.IsValid)
            {
                hasErrors = true;
                errorProvider1.SetError(textBoxCity, cityResult.ErrorMessage ?? "Unknown error");
            }
            else
            {
                errorProvider1.SetError(textBoxCity, "");
            }

            // Country validation
            var countryResult = InputValidator.ValidateCountry(textBoxCountry.Text);
            if (!countryResult.IsValid)
            {
                hasErrors = true;
                errorProvider1.SetError(textBoxCountry, countryResult.ErrorMessage ?? "Unknown error");
            }
            else
            {
                errorProvider1.SetError(textBoxCountry, "");
            }

            // Update filter button state
            buttonFilter.Enabled = !hasErrors;
        }

        #endregion

        #region Event Handlers

        // Import CSV file
        private async void buttonImport_Click(object sender, EventArgs e)
        {
            string? filePath = DialogHelper.ShowOpenFileDialog(
                "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                "Select CSV file to import");

            if (string.IsNullOrEmpty(filePath))
                return;

            try
            {
                SetStatus("Importing data...");
                buttonImport.Enabled = false;
                progressBar1.Visible = true;

                var progress = new Progress<int>(count =>
                {
                    SetStatus($"Imported: {count:N0} records");
                });

                int importedCount = await _csvProcessor.ProcessFileAsync(filePath, progress);
                SetStatus($"Import completed. Added: {importedCount:N0} records");

                // Update record count and load first page
                _totalRecords = await _databaseService.GetRecordCountAsync();
                await LoadPageAsync(0);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already been uploaded"))
            {
                SetStatus("Import error: file already uploaded");
                DialogHelper.ShowWarning("This file has already been uploaded");
            }
            catch (Exception ex)
            {
                SetStatus($"Import error: {ex.Message}");
                DialogHelper.ShowError($"Import error: {ex.Message}");
            }
            finally
            {
                buttonImport.Enabled = true;
                progressBar1.Visible = false;
            }
        }

        // Apply filters
        private async void buttonFilter_Click(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }

        // Reset all filters
        private void buttonReset_Click(object sender, EventArgs e)
        {
            // Clear all filters
            checkBoxDate.Checked = false;
            textBoxFirstName.Clear();
            textBoxLastName.Clear();
            textBoxMiddleName.Clear();
            textBoxCity.Clear();
            textBoxCountry.Clear();

            // Clear validation errors
            errorProvider1.Clear();
            buttonFilter.Enabled = true;

            SetStatus("Filters reset");

            // Return to paginated view
            _ = LoadPageAsync(0);
        }

        // Export to Excel
        private async void buttonExportExcel_Click(object sender, EventArgs e)
        {
            await ExportDataAsync("Excel", buttonExportExcel);
        }

        // Export to XML
        private async void buttonExportXml_Click(object sender, EventArgs e)
        {
            await ExportDataAsync("XML", buttonExportXml);
        }

        // General export method (экспорт ВСЕХ записей)
        private async Task ExportDataAsync(string format, Control button)
        {
            try
            {
                SetStatus($"Получение данных для экспорта в {format}...");

                // Сначала получаем только количество записей
                var totalCount = await _databaseService.GetRecordCountAsync();

                if (totalCount == 0)
                {
                    DialogHelper.ShowInformation("Нет данных для экспорта");
                    return;
                }

                // Предупреждение для большого объема данных
                if (totalCount > 100000) // Более 100к записей
                {
                    var result = DialogHelper.ShowConfirmation(
                        $"Вы собираетесь экспортировать {totalCount:N0} записей.\n" +
                        "Это может занять значительное время и потребовать много памяти.\n" +
                        "Продолжить?",
                        "Предупреждение о большом объеме данных");

                    if (result != DialogResult.Yes)
                        return;
                }

                button.Enabled = false;

                // Получаем ВСЕ записи (skip = 0, take = 0)
                SetStatus($"Загрузка {totalCount:N0} записей из базы данных...");
                var allPeople = await _databaseService.GetAllPeopleAsync(0, 0);

                SetStatus($"Загружено {allPeople.Count:N0} записей. Подготовка к экспорту...");

                await _exportHelper.ExportDataAsync(
                    allPeople,
                    format,
                    $"export_{DateTime.Now:yyyyMMdd_HHmmss}.{format.ToLower()}",
                    SetStatus,
                    enabled => button.Enabled = enabled
                );
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка экспорта: {ex.Message}");
                DialogHelper.ShowError($"Ошибка экспорта: {ex.Message}");
                button.Enabled = true;
            }
        }

        // Clear database
        private async void buttonClearDB_Click(object sender, EventArgs e)
        {
            var result = DialogHelper.ShowConfirmation(
                "Are you sure you want to clear the entire database?\nThis action cannot be undone.",
                "Confirm Clear");

            if (result == DialogResult.Yes)
            {
                try
                {
                    SetStatus("Clearing database...");
                    buttonClearDB.Enabled = false;

                    var deletedCount = await _databaseService.ClearDatabaseAsync();

                    _totalRecords = 0;
                    _currentPage = 0;

                    SetStatus($"Database cleared. Deleted records: {deletedCount:N0}");
                    await LoadPageAsync(0);

                    DialogHelper.ShowInformation(
                        $"Database successfully cleared. Deleted records: {deletedCount:N0}",
                        "Success");
                }
                catch (Exception ex)
                {
                    SetStatus($"Clear error: {ex.Message}");
                    DialogHelper.ShowError($"Database clear error: {ex.Message}");
                }
                finally
                {
                    buttonClearDB.Enabled = true;
                }
            }
        }

        #endregion

        #region Helper Methods

        // Update status bar
        private void SetStatus(string message)
        {
            toolStripStatusLabel1.Text = message;
        }

        // Toggle date picker enabled state
        private void checkBoxDate_CheckedChanged(object sender, EventArgs e)
        {
            dateTimePicker1.Enabled = checkBoxDate.Checked;
        }

        // Clean up resources on form close
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _context?.Dispose();
        }

        #endregion
    }
}