using System.Windows;
using WpfSqliteSample.ViewModels;

namespace WpfSqliteSample.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}