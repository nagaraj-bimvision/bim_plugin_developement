using System.Windows;
using Autodesk.Revit.DB;
using BVD.RevitSecurity.Revit.UI.ViewModels;

namespace BVD.RevitSecurity.Revit.UI.Views
{
    public partial class LockWindow : Window
    {
        private readonly LockViewModel _viewModel;

        public LockWindow(
            Document document)
        {
            InitializeComponent();

            _viewModel =
                new LockViewModel(document);

            DataContext = _viewModel;
        }

        private void Lock_Click(
            object sender,
            RoutedEventArgs e)
        {
            _viewModel.Password =
                PasswordBox.Password;

            if (_viewModel.ExecuteLock())
            {
                DialogResult = true;
                Close();
            }
        }

        private void Cancel_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}