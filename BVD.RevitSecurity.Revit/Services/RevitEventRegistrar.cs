using Autodesk.Revit.UI;

public static class RevitEventRegistrar
{
    public static void Register(
        UIControlledApplication app)
    {
       
        app.ControlledApplication
           .DocumentOpening +=
           DocumentOpenedHandler.OnOpening;

        app.ControlledApplication
           .DocumentOpened +=
           DocumentOpenedHandler.OnOpened;

        app.ControlledApplication
           .DocumentSaved +=
           DocumentOpenedHandler.OnSaved;

    }
}