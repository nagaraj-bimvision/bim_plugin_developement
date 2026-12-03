using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using Autodesk.Revit.DB;
using BVD.RevitSecurity.Core.Security;

namespace BVD.RevitSecurity.Revit.UI.ViewModels
{
    public class UnlockViewModel :
        INotifyPropertyChanged
    {
        private readonly Document _document;

        private string _password;

        public string Password
        {
            get => _password;
            set
            {
                _password = value;
                OnPropertyChanged();
            }
        }

        public UnlockViewModel(
            Document document)
        {
            _document = document;
        }

        public bool ExecuteUnlock()
        {
            if (string.IsNullOrWhiteSpace(
                    Password))
            {
                MessageBox.Show(
                    "Please enter your password.",
                    "BVD Security",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (!SecurityManager.IsLocked(
                    _document))
            {
                MessageBox.Show(
                    "This model is already unlocked.",
                    "BVD Security",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return false;
            }

            bool success =
                SecurityManager.UnlockModel(
                    _document,
                    Password);

            if (!success)
            {
                MessageBox.Show(
                    "Invalid password.",
                    "BVD Security",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return false;
            }

            return true;
        }

        public event PropertyChangedEventHandler
            PropertyChanged;

        protected void OnPropertyChanged(
            [CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    propertyName));
        }
    }
}