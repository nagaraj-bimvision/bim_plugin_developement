using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Collections.Generic;

namespace BVD.RevitSecurity.Revit.Updaters
{
    public static class UpdaterRegistrar
    {
        private static ModelLockUpdater _updater;

        public static void Register(
            UIControlledApplication application)
        {
            _updater =
                new ModelLockUpdater(
                    application.ActiveAddInId);

            if (!UpdaterRegistry.IsUpdaterRegistered(
                    _updater.GetUpdaterId()))
            {
                UpdaterRegistry.RegisterUpdater(
                    _updater);

                RegisterTriggers();
            }
        }

        private static void RegisterTriggers()
        {
            var filters = new List<ElementFilter>
            {
                new ElementCategoryFilter(BuiltInCategory.OST_Walls),
                new ElementCategoryFilter(BuiltInCategory.OST_Doors),
                new ElementCategoryFilter(BuiltInCategory.OST_Windows),
                new ElementCategoryFilter(BuiltInCategory.OST_Floors),
                new ElementCategoryFilter(BuiltInCategory.OST_Roofs),
                new ElementCategoryFilter(BuiltInCategory.OST_Levels),
                new ElementCategoryFilter(BuiltInCategory.OST_Sheets),
                new ElementCategoryFilter(BuiltInCategory.OST_Columns),
                new ElementCategoryFilter(BuiltInCategory.OST_StructuralColumns),
                new ElementCategoryFilter(BuiltInCategory.OST_StructuralFraming)
            };

            var modelFilter =
                new LogicalOrFilter(filters);

            UpdaterRegistry.AddTrigger(
                _updater.GetUpdaterId(),
                modelFilter,
                Element.GetChangeTypeAny());
        }

        public static void Unregister()
        {
            if (_updater == null)
                return;

            if (UpdaterRegistry.IsUpdaterRegistered(
                    _updater.GetUpdaterId()))
            {
                UpdaterRegistry.UnregisterUpdater(
                    _updater.GetUpdaterId());
            }
        }
    }
}