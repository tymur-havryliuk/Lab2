using Avalonia.Controls;
using Avalonia.Data; // Потрібно для Binding
using Lab2.ViewModels;
using System.Collections.Generic;

namespace Lab2.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnDataContextChanged(System.EventArgs e)
        {
            base.OnDataContextChanged(e);
            
            if (DataContext is MainWindowViewModel vm)
            {
                vm.TopLevelContext = TopLevel.GetTopLevel(this);
                
                // Підписуємось на подію оновлення колонок
                vm.OnSearchFinished += UpdateColumns;
            }
        }

        private void UpdateColumns(IEnumerable<string> columnNames)
        {
            // Шукаємо DataGrid за іменем ResultsGrid
            var grid = this.FindControl<DataGrid>("ResultsGrid");
            if (grid == null) return;

            // Очищаємо старі колонки
            grid.Columns.Clear();

            // Додаємо нові
            foreach (var colName in columnNames)
            {
                grid.Columns.Add(new DataGridTextColumn
                {
                    Header = colName,
                    // !!! ВАЖЛИВО !!!
                    // Використовуємо індексатор словника: [Key]
                    // Це дозволяє DataGrid дістати значення зі словника
                    Binding = new Binding($"[{colName}]"), 
                    
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
            }
        }
    }
}