using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BVD.RevitSecurity.Revit.UI.Views;

namespace BVD.RevitSecurity.Revit.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class UnlockModelCommand :
        IExternalCommand
    {
        public Result Execute(    
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            Document document =
                commandData
                    .Application
                    .ActiveUIDocument
                    .Document;

            var window =
                new UnlockWindow(document);

            bool? result =
                window.ShowDialog();

            return result == true
                ? Result.Succeeded
                : Result.Cancelled;
        }
    }
}