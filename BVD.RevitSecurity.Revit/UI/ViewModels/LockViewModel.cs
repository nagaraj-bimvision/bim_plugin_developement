using Autodesk.Revit.DB;
using BVD.RevitSecurity.Core.Security;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace BVD.RevitSecurity.Revit.UI.ViewModels
{
    public class LockViewModel :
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

        public LockViewModel(
            Document document)
        {
            _document = document;
        }
        public bool ExecuteLock()
        {
            if (string.IsNullOrWhiteSpace(Password))
            {
                MessageBox.Show(
                    "Please enter a password.",
                    "BVD Security",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (SecurityManager.IsLocked(_document))
            {
                MessageBox.Show(
                    "This model is already locked.",
                    "BVD Security",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return false;
            }

            try
            {
                SecurityManager.LockModel(
                    _document,
                    Password);

                global::DocumentOpenedHandler.AuthorizeCurrentSession(_document);

                var data = SecurityManager.GetSecurityData(_document);
                string info;
                if (data == null)
                {
                    info = "Lock applied but security data could not be read from the document.";
                }
                else
                {
                    info = $"Lock applied. IsLocked={data.IsLocked} PasswordHashPresent={!string.IsNullOrEmpty(data.PasswordHash)} SaltPresent={!string.IsNullOrEmpty(data.Salt)}";
                }

                MessageBox.Show(
                    info + "\nNow save the RVT.",
                    "BVD Security",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.ToString(),
                    "BVD Security - Lock Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return false;
            }
        }


        //public bool ExecuteLock()
        //{
        //    if (string.IsNullOrWhiteSpace(
        //            Password))
        //    {
        //        MessageBox.Show(
        //            "Please enter a password.",
        //            "BVD Security",
        //            MessageBoxButton.OK,
        //            MessageBoxImage.Warning);

        //        return false;
        //    }

        //    if (SecurityManager.IsLocked(
        //            _document))
        //    {
        //        MessageBox.Show(
        //            "This model is already locked.",
        //            "BVD Security",
        //            MessageBoxButton.OK,
        //            MessageBoxImage.Information);

        //        return false;
        //    }

        //    SecurityManager.LockModel(
        //        _document,
        //        Password);

        //    return true;
        //}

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