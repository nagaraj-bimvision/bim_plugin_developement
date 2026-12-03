using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using BVD.RevitSecurity.Revit.Updaters;

namespace BVD.RevitSecurity.Revit.Application
{
    public class App :
        IExternalApplication
    {
        public Result OnStartup(
            UIControlledApplication application)
        {

            RibbonBuilder.CreateRibbon(
                application);

            RevitEventRegistrar.Register(
            application);

            UpdaterRegistrar.Register(
            application);



            return Result.Succeeded;
        }

        //private void OnDocumentChanged(object sender, DocumentChangedEventArgs e)
        //{
        //    var added = e.GetAddedElementIds();
        //    var modified = e.GetModifiedElementIds();
        //    var deleted = e.GetDeletedElementIds();

        //    // Light-weight processing here. For any document modifications, queue an ExternalEvent.
        //}

        public Result OnShutdown(
            UIControlledApplication application)
        {

            UpdaterRegistrar.Unregister();
            return Result.Succeeded;
        }
    }
}