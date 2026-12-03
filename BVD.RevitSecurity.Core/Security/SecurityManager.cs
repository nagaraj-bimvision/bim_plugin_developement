using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using BVD.RevitSecurity.Core.Constants;
using BVD.RevitSecurity.Core.Models;
using System;
using System.Diagnostics;

namespace BVD.RevitSecurity.Core.Security
{
    public static class SecurityManager
    {
        public static bool IsLocked(Document document)
        {
            SecurityData data = ReadData(document);

            return data != null && data.IsLocked;
        }

        public static void LockModel(
            Document document,
            string password)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            if (!LockFileStore.IsSupportedDocument(document))
                throw new InvalidOperationException("Only saved local, non-workshared RVT files can be locked.");

            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException(
                    "Password cannot be empty.",
                    nameof(password));

            string salt =
                PasswordHasher.GenerateSalt();

            string hash =
                PasswordHasher.Hash(
                    password,
                    salt);

            SaveData(document, true, hash, salt);
        }

        public static bool UnlockModel(
            Document document,
            string password)
        {
            if (document == null)
                return false;

            SecurityData data =
                ReadData(document);

            if (data == null)
                return false;

            if (!data.IsLocked)
                return true;

            if (string.IsNullOrWhiteSpace(password))
                return false;

            bool valid =
                PasswordHasher.Verify(
                    password,
                    data.Salt,
                    data.PasswordHash);

            if (!valid)
                return false;

            SaveData(
                document,
                false,
                data.PasswordHash,
                data.Salt);

            return true;
        }

        public static SecurityData GetSecurityData(
            Document document)
        {
            return ReadData(document);
        }

        public static bool SynchronizeLockFile(Document document)
        {
            if (!LockFileStore.IsSupportedDocument(document))
                return false;

            SecurityData data = ReadData(document);
            if (data == null)
                return false;

            if (data.IsLocked)
                LockFileStore.Write(document.PathName, data);
            else
                LockFileStore.Delete(document.PathName);

            return true;
        }

        private static SecurityData ReadData(
            Document document)
        {
            if (document == null)
                return null;

            // IMPORTANT:
            // Do not create a schema while reading.
            Schema schema =
                SecuritySchema.GetExisting();

            if (schema == null)
            {
                Debug.WriteLine($"[BVD Security] Schema {SecurityConstants.SchemaGuid} is not present in the Revit session while reading '{document.PathName}'.");
                return null;
            }

            Debug.WriteLine($"[BVD Security] Found schema {schema.SchemaName} ({schema.GUID}) while reading '{document.PathName}'.");

            // DataStorage is the canonical host for the security entity.
            FilteredElementCollector collector =
                new FilteredElementCollector(document).OfClass(typeof(DataStorage));

            foreach (DataStorage storage in collector)
            {
                try
                {
                    Entity entity = storage.GetEntity(schema);
                    Debug.WriteLine($"schemaentiry: ${storage.Id}");
                    Debug.WriteLine($"entity: ${entity.IsValid()}");
                    if (!entity.IsValid())
                        continue;

                    return new SecurityData
                    {
                        IsLocked =
                            entity.Get<bool>(
                                schema.GetField(
                                    SecurityConstants.IsLockedField)),

                        PasswordHash =
                            entity.Get<string>(
                                schema.GetField(
                                    SecurityConstants.PasswordHashField)),

                        Salt =
                            entity.Get<string>(
                                schema.GetField(
                                    SecurityConstants.SaltField))
                    };
                }
                catch
                {
                    // ignore read errors and continue
                }
            }

            // Read legacy data that earlier versions attached to ProjectInformation.
            Element projectInfo = document.ProjectInformation;
            if (projectInfo != null)
            {
                Entity legacyEntity = projectInfo.GetEntity(schema);
                Debug.WriteLine($"legacyEntity: ${legacyEntity.IsValid()}");
                if (legacyEntity.IsValid())
                    return ToSecurityData(legacyEntity, schema);
            }

            return null;
        }

        private static SecurityData ToSecurityData(
            Entity entity,
            Schema schema)
        {
            return new SecurityData
            {
                IsLocked = entity.Get<bool>(
                    schema.GetField(SecurityConstants.IsLockedField)),
                PasswordHash = entity.Get<string>(
                    schema.GetField(SecurityConstants.PasswordHashField)),
                Salt = entity.Get<string>(
                    schema.GetField(SecurityConstants.SaltField))
            };
        }

        private static void SaveData(
            Document document,
            bool isLocked,
            string passwordHash,
            string salt)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            Schema schema =
                SecuritySchema.GetOrCreate();

            using (Transaction transaction =
                new Transaction(
                    document,
                    "BVD Security"))
            {
                transaction.Start();

                Entity entity =
                    new Entity(schema);

                entity.Set(
                    schema.GetField(
                        SecurityConstants.IsLockedField),
                    isLocked);

                entity.Set(
                    schema.GetField(
                        SecurityConstants.PasswordHashField),
                    passwordHash);

                entity.Set(
                    schema.GetField(
                        SecurityConstants.SaltField),
                    salt);

                DataStorage storage = FindStorage(document, schema);
                if (storage == null)
                    storage = DataStorage.Create(document);

                storage.SetEntity(entity);

                TransactionStatus status = transaction.Commit();
                Debug.WriteLine($"Transaction committed: {status}");
                if (status != TransactionStatus.Committed)
                    throw new InvalidOperationException("Revit did not commit the model security transaction.");
            }
        }

        private static DataStorage FindStorage(
            Document document,
            Schema schema)
        {
            FilteredElementCollector collector =
                new FilteredElementCollector(document).OfClass(typeof(DataStorage));

            foreach (DataStorage storage in collector)
            {
                try
                {
                    Entity ent = storage.GetEntity(schema);
                    if (ent.IsValid())
                        return storage;
                }
                catch { }
            }

            return null;
        }
    }
}
