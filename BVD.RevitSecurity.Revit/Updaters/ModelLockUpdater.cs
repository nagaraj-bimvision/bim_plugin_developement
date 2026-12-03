using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BVD.RevitSecurity.Core.Security;
using System;
using System.Collections.Generic;

namespace BVD.RevitSecurity.Revit.Updaters
{
    public class ModelLockUpdater : IUpdater
    {
        private readonly UpdaterId _updaterId;

        public ModelLockUpdater(AddInId addInId)
        {
            _updaterId = new UpdaterId(
                addInId,
                new Guid("C7E5D1F3-1234-4D56-ABCD-987654321001"));
        }

        public void Execute(UpdaterData data)
        {
            Document document =
                data.GetDocument();

            if (!SecurityManager.IsLocked(document) ||
                global::DocumentOpenedHandler.IsAuthorized(document))
                return;

            ICollection<ElementId> added =
                data.GetAddedElementIds();

            ICollection<ElementId> modified =
                data.GetModifiedElementIds();

            ICollection<ElementId> deleted =
                data.GetDeletedElementIds();

            string message =
                $"Locked Model Change Detected\n\n" +
                $"Added: {added.Count}\n" +
                $"Modified: {modified.Count}\n" +
                $"Deleted: {deleted.Count}";

            TaskDialog.Show(
                "BVD Security",
                message);

            // Future:
            // AuditService.Log(...)
            // Store violations
            // Notify admin
        }

        public string GetUpdaterName()
        {
            return "BVD Model Lock Updater";
        }

        public string GetAdditionalInformation()
        {
            return "Detects changes in locked models.";
        }

        public ChangePriority GetChangePriority()
        {
            return ChangePriority.Annotations;
        }

        public UpdaterId GetUpdaterId()
        {
            return _updaterId;
        }
    }
}