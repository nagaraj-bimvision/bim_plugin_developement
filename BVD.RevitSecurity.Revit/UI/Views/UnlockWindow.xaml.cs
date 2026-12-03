using System.Windows;
using Autodesk.Revit.DB;
using BVD.RevitSecurity.Revit.UI.ViewModels;

namespace BVD.RevitSecurity.Revit.UI.Views
{
    public partial class UnlockWindow : Window
    {
        private readonly UnlockViewModel _viewModel;

        public UnlockWindow(
            Document document)
        {
            InitializeComponent();

            _viewModel =
                new UnlockViewModel(document);

            DataContext = _viewModel;
        }

        private void Unlock_Click(
            object sender,
            RoutedEventArgs e)
        {
            _viewModel.Password =
                PasswordBox.Password;

            if (_viewModel.ExecuteUnlock())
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