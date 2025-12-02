using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Input;
using System.Xml.Linq;
using System.Xml.Xsl;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Lab2.Services;
using Lab2.Services.Strategies;

namespace Lab2.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        public event Action<IEnumerable<string>>? OnSearchFinished;

        private string _selectedFilePath = string.Empty;
        private string? _selectedAttribute;
        private string _searchValue = string.Empty;
        private bool _showExitConfirm;

        private ObservableCollection<Dictionary<string, string>> _searchResults;
        private ObservableCollection<string> _attributesList;
        private XmlContext _context;
        public TopLevel? TopLevelContext { get; set; }

        public MainWindowViewModel()
        {
            _context = new XmlContext(new SaxAnalyzerStrategy());
            _attributesList = new ObservableCollection<string>();
            _searchResults = new ObservableCollection<Dictionary<string, string>>();

            OpenFileCommand = new RelayCommand(OpenFileAction);
            SearchCommand = new RelayCommand(_ => Search());
            ClearCommand = new RelayCommand(_ => Clear());
            TransformCommand = new RelayCommand(_ => TransformToHtml());
            
            ExitRequestCommand = new RelayCommand(_ => ShowExitConfirm = true);
            ConfirmExitCommand = new RelayCommand(_ => Environment.Exit(0));
            CancelExitCommand = new RelayCommand(_ => ShowExitConfirm = false);
        }

        public bool ShowExitConfirm { get => _showExitConfirm; set => RaiseAndSetIfChanged(ref _showExitConfirm, value); }
        public string SelectedFilePath { get => _selectedFilePath; set => RaiseAndSetIfChanged(ref _selectedFilePath, value); }
        public ObservableCollection<string> AttributesList { get => _attributesList; set => RaiseAndSetIfChanged(ref _attributesList, value); }
        public string? SelectedAttribute { get => _selectedAttribute; set => RaiseAndSetIfChanged(ref _selectedAttribute, value); }
        public string SearchValue { get => _searchValue; set => RaiseAndSetIfChanged(ref _searchValue, value); }
        
        public ObservableCollection<Dictionary<string, string>> SearchResults 
        { 
            get => _searchResults; 
            set => RaiseAndSetIfChanged(ref _searchResults, value); 
        }

        // Стратегії
        private bool _isSaxSelected = true;
        public bool IsSaxSelected { get => _isSaxSelected; set { if(RaiseAndSetIfChanged(ref _isSaxSelected, value) && value) _context.SetStrategy(new SaxAnalyzerStrategy()); } }
        private bool _isDomSelected;
        public bool IsDomSelected { get => _isDomSelected; set { if(RaiseAndSetIfChanged(ref _isDomSelected, value) && value) _context.SetStrategy(new DomAnalyzerStrategy()); } }
        private bool _isLinqSelected;
        public bool IsLinqSelected { get => _isLinqSelected; set { if(RaiseAndSetIfChanged(ref _isLinqSelected, value) && value) _context.SetStrategy(new LinqAnalyzerStrategy()); } }

        public ICommand OpenFileCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand TransformCommand { get; }
        public ICommand ExitRequestCommand { get; }
        public ICommand ConfirmExitCommand { get; }
        public ICommand CancelExitCommand { get; }

        private async void OpenFileAction(object? obj)
        {
            if (TopLevelContext == null) return;
            try 
            {
                var files = await TopLevelContext.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    AllowMultiple = false,
                    FileTypeFilter = new[] { new FilePickerFileType("XML Files") { Patterns = new[] { "*.xml" } } }
                });

                if (files.Count >= 1)
                {
                    var path = files[0].Path.LocalPath;
                    await Dispatcher.UIThread.InvokeAsync(() => 
                    {
                        SelectedFilePath = path;
                        LoadAttributes(path);
                        Search(); 
                    });
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }

        private void LoadAttributes(string path)
        {
            try
            {
                XDocument doc = XDocument.Load(path);
                if (doc.Root == null) return;
                var uniqueAttributes = doc.Root.Elements()
                                            .SelectMany(el => el.Attributes())
                                            .Select(a => a.Name.LocalName)
                                            .Distinct()
                                            .OrderBy(x => x)
                                            .ToList();
                AttributesList.Clear();
                foreach (var attr in uniqueAttributes) AttributesList.Add(attr);
            }
            catch { }
        }

        private void Search()
        {
            if (string.IsNullOrEmpty(SelectedFilePath)) return;

            var rawResults = _context.ExecuteSearch(SelectedFilePath, SelectedAttribute, SearchValue);
            SearchResults = new ObservableCollection<Dictionary<string, string>>(rawResults);

            var allKeys = rawResults.SelectMany(d => d.Keys).Distinct().ToList();
            OnSearchFinished?.Invoke(allKeys);
        }

        private void Clear()
        {
            SearchResults.Clear();
            SearchValue = string.Empty;
            SelectedAttribute = null;
            OnSearchFinished?.Invoke(new List<string>());
        }

        // --- ДИНАМІЧНА ГЕНЕРАЦІЯ HTML ---
        private void TransformToHtml()
        {
            if (SearchResults == null || SearchResults.Count == 0) return;

            try
            {
                // 1. Визначаємо, які колонки зараз є в результатах
                var allKeys = SearchResults.SelectMany(d => d.Keys).Distinct().ToList();

                // 2. Формуємо тимчасовий XML (дані)
                XDocument tempDoc = new XDocument(new XElement("Library"));
                if (tempDoc.Root != null)
                {
                    foreach (var row in SearchResults)
                    {
                        XElement book = new XElement("Book");
                        foreach (var kvp in row)
                        {
                            book.Add(new XAttribute(kvp.Key, kvp.Value ?? ""));
                        }
                        tempDoc.Root.Add(book);
                    }
                }
                string tempXmlPath = "temp_data.xml";
                tempDoc.Save(tempXmlPath);

                // 3. ГЕНЕРУЄМО XSLT ДИНАМІЧНО
                // Ми створюємо XSL файл, який містить лише ті колонки, які є в allKeys
                string tempXslPath = "temp_style.xsl";
                string xslContent = GenerateDynamicXsl(allKeys);
                File.WriteAllText(tempXslPath, xslContent);

                // 4. Трансформація
                XslCompiledTransform xslt = new XslCompiledTransform();
                xslt.Load(tempXslPath); // Завантажуємо наш динамічний стиль

                string htmlPath = Path.ChangeExtension(SelectedFilePath, ".html");
                xslt.Transform(tempXmlPath, htmlPath); // Трансформуємо наші дані
                
                // 5. Відкриваємо результат
                var process = new System.Diagnostics.Process();
                process.StartInfo = new System.Diagnostics.ProcessStartInfo(htmlPath) { UseShellExecute = true };
                process.Start();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("HTML Gen Error: " + ex.Message);
            }
        }

        // Метод для створення тексту XSLT файлу
        private string GenerateDynamicXsl(List<string> columns)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine("<xsl:stylesheet version=\"1.0\" xmlns:xsl=\"http://www.w3.org/1999/XSL/Transform\">");
            sb.AppendLine("<xsl:template match=\"/\">");
            sb.AppendLine("<html><body>");
            sb.AppendLine("<h2>Результати пошуку</h2>");
            sb.AppendLine("<table border=\"1\">");
            
            // Заголовки таблиці (динамічні)
            sb.AppendLine("<tr bgcolor=\"#9acd32\">");
            foreach (var col in columns)
            {
                sb.AppendLine($"<th>{col}</th>");
            }
            sb.AppendLine("</tr>");

            // Дані таблиці (динамічні)
            sb.AppendLine("<xsl:for-each select=\"Library/Book\">");
            sb.AppendLine("<tr>");
            foreach (var col in columns)
            {
                // select="@Author", select="@Year" і т.д.
                sb.AppendLine($"<td><xsl:value-of select=\"@{col}\"/></td>");
            }
            sb.AppendLine("</tr>");
            sb.AppendLine("</xsl:for-each>");

            sb.AppendLine("</table>");
            sb.AppendLine("</body></html>");
            sb.AppendLine("</xsl:template>");
            sb.AppendLine("</xsl:stylesheet>");

            return sb.ToString();
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        public RelayCommand(Action<object?> execute) { _execute = execute; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
        public event EventHandler? CanExecuteChanged;
    }
}