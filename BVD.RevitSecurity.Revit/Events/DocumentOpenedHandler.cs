using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using BVD.RevitSecurity.Core.Security;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

public static class DocumentOpenedHandler
{
    private static readonly HashSet<string> PendingAuthorization =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> AuthorizedDocuments =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public static void OnOpening(
        object sender,
        DocumentOpeningEventArgs e)
    {
        string modelPath = e.PathName;
        if (string.IsNullOrWhiteSpace(modelPath) || !Path.IsPathRooted(modelPath))
            return;

        string salt;
        string passwordHash;

        try
        {
            string normalizedPath = NormalizePath(modelPath);
            PendingAuthorization.Remove(normalizedPath);
            AuthorizedDocuments.Remove(normalizedPath);

            if (!LockFileStore.TryRead(modelPath, out salt, out passwordHash))
                return;

            var prompt = new OpenPasswordDialog();
            if (prompt.ShowDialog() != true ||
                !PasswordHasher.Verify(prompt.Password, salt, passwordHash))
            {
                e.Cancel();
                TaskDialog.Show("BVD Security", "The model was not opened because the password was cancelled or invalid.");
                return;
            }

            PendingAuthorization.Add(NormalizePath(modelPath));
        }
        catch (Exception ex)
        {
            e.Cancel();
            TaskDialog.Show("BVD Security", "The model was not opened because its local lock information could not be verified.\n\n" + ex.Message);
        }
    }

internal sealed class OpenPasswordDialog : Window
{
    private readonly PasswordBox _passwordBox;

    public string Password => _passwordBox.Password;

    public OpenPasswordDialog()
    {
        Title = "BVD Security - Open Locked Model";
        Width = 360;
        Height = 160;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = "Enter the model password to continue opening:",
            Margin = new Thickness(0, 0, 0, 8)
        });

        _passwordBox = new PasswordBox { Margin = new Thickness(0, 0, 0, 12) };
        panel.Children.Add(_passwordBox);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var openButton = new Button
        {
            Content = "Open",
            IsDefault = true,
            MinWidth = 75,
            Margin = new Thickness(0, 0, 8, 0)
        };
        openButton.Click += (sender, args) => DialogResult = true;
        var cancelButton = new Button
        {
            Content = "Cancel",
            IsCancel = true,
            MinWidth = 75
        };
        buttons.Children.Add(openButton);
        buttons.Children.Add(cancelButton);
        panel.Children.Add(buttons);

        Content = panel;
    }
}

    public static void OnOpened(
        object sender,
        DocumentOpenedEventArgs e)
    {
        var document = e?.Document;
        if (document == null)
        {
            Debug.WriteLine("[BVD Security] DocumentOpened event had no Document; skipping post-open checks.");
            return;
        }

        string documentPath = document.PathName;
        string modelPath = string.IsNullOrWhiteSpace(documentPath)
            ? null
            : NormalizePath(documentPath);
        bool authorized = modelPath != null && PendingAuthorization.Remove(modelPath);
        bool isLocked = SecurityManager.IsLocked(document);

        if (authorized && isLocked)
            AuthorizedDocuments.Add(modelPath);

        if (!isLocked)
            return;

        if (authorized)
            return;


        if (!LockFileStore.IsSupportedDocument(document))
        {
            TaskDialog.Show(
                "BVD Security",
                "Pre-open password enforcement is supported only for saved local, non-workshared RVT files.");
            return;
        }

        if (!LockFileStore.Exists(documentPath))
        {
            try
            {
                SecurityManager.SynchronizeLockFile(document);
                TaskDialog.Show(
                    "BVD Security",
                    "This model uses the previous lock format. Its pre-open password check is now initialized. Close and reopen the model to require the password before opening.");
            }
            catch (System.Exception ex)
            {
                TaskDialog.Show("BVD Security", "Could not initialize pre-open protection: " + ex.Message);
            }

            return;
        }

        TaskDialog.Show("BVD Security", "This locked model was opened without pre-open authorization. Close it and reopen it through Revit's normal Open command.");
    }

    public static void OnSaved(
        object sender,
        DocumentSavedEventArgs e)
    {
        try
        {
            bool synchronized = SecurityManager.SynchronizeLockFile(e.Document);
            Debug.WriteLine($"[BVD Security] Saved lock sidecar for '{e.Document.PathName}': {synchronized}.");
        }
        catch (System.Exception ex)
        {
            Debug.WriteLine($"[BVD Security] Failed to synchronize lock sidecar for '{e.Document.PathName}': {ex}");
            TaskDialog.Show("BVD Security", "Could not synchronize the model's pre-open lock file. Keep this document open and save again after resolving the file access issue.\n\n" + ex.Message);
        }
    }

    public static bool IsAuthorized(Autodesk.Revit.DB.Document document)
    {
        return document != null &&
               !string.IsNullOrWhiteSpace(document.PathName) &&
               AuthorizedDocuments.Contains(NormalizePath(document.PathName));
    }

    public static void AuthorizeCurrentSession(Autodesk.Revit.DB.Document document)
    {
        if (document != null && !string.IsNullOrWhiteSpace(document.PathName))
            AuthorizedDocuments.Add(NormalizePath(document.PathName));
    }

    private static string NormalizePath(string path)
    {
        return Path.GetFullPath(path);
    }
}