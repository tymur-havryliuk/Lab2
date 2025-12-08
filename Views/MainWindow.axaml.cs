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
                
                vm.OnSearchFinished += UpdateColumns;
            }
        }

        private void UpdateColumns(IEnumerable<string> columnNames)
        {
            var grid = this.FindControl<DataGrid>("ResultsGrid");
            if (grid == null) return;

            grid.Columns.Clear();

            foreach (var colName in columnNames)
            {
                grid.Columns.Add(new DataGridTextColumn
                {
                    Header = colName,
                    Binding = new Binding($"[{colName}]"), 
                    
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
            }
        }
    }
}