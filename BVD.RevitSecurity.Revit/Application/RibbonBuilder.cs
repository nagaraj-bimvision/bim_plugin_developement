
using Autodesk.Revit.UI;
using System;
using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BVD.RevitSecurity.Revit.Application
{
    public static class RibbonBuilder
    {
        public static void CreateRibbon(
            UIControlledApplication application)
        {
            const string tabName = "BVD Tools";

            try
            {
                application.CreateRibbonTab(tabName);
            }
            catch
            {
                // Tab already exists.
            }

            const string panelName = "BVD Automation Tools";

            RibbonPanel panel = null;

            foreach (RibbonPanel existingPanel in
                     application.GetRibbonPanels(tabName))
            {
                if (existingPanel.Name == panelName)
                {
                    panel = existingPanel;
                    break;
                }
            }

            if (panel != null)
            {
                return;
            }

            panel = application.CreateRibbonPanel(
                tabName,
                panelName);

            string assemblyPath =
                Assembly.GetExecutingAssembly().Location;

            string assemblyFolder =
                Path.GetDirectoryName(assemblyPath);

            string imageFolder =
                Path.Combine(assemblyFolder, "Images");

            // Find Missing Tags Button
            PushButtonData findMissingTagsButton =
                new PushButtonData(
                    "BVDFindMissingTags",
                    "Find Missing\nTags",
                    assemblyPath,
                    "BVD.RevitSecurity.Revit.Commands.FindMissingTagsCommand");

            PushButton findTags =
                panel.AddItem(findMissingTagsButton) as PushButton;

            if (findTags != null)
            {
                findTags.Image =
                    LoadImage(Path.Combine(imageFolder, "find.png"));

            }

            // Lock Button
            PushButtonData lockButton =
                new PushButtonData(
                    "BVDLockModel",
                    "Lock1",
                    assemblyPath,
                    "BVD.RevitSecurity.Revit.Commands.LockModelCommand");

            PushButton lockModel =
                panel.AddItem(lockButton) as PushButton;

            if (lockModel != null)
            {
                lockModel.Image =
                    LoadImage(Path.Combine(imageFolder, "lock.png"));
               
            }

            // Unlock Button
            PushButtonData unlockButton =
                new PushButtonData(
                    "BVDUnlockModel",
                    "Unlock",
                    assemblyPath,
                    "BVD.RevitSecurity.Revit.Commands.UnlockModelCommand");

            PushButton unlockModel =
                panel.AddItem(unlockButton) as PushButton;

            if (unlockModel != null)
            {
                unlockModel.Image =
                    LoadImage(Path.Combine(imageFolder, "unlock.png"));

              
            }
        }

        // Load PNG image
        private static ImageSource LoadImage(string imagePath)
        {
            if (!File.Exists(imagePath))
            {
                return null;
            }

            BitmapImage image = new BitmapImage();

            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(imagePath);
            image.EndInit();

            image.Freeze();

            return image;
        }
    }
}
