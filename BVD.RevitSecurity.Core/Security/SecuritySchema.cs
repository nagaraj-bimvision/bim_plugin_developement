using Autodesk.Revit.DB.ExtensibleStorage;
using BVD.RevitSecurity.Core.Constants;
using System.Diagnostics;

namespace BVD.RevitSecurity.Core.Security
{
    public static class SecuritySchema
    {
        public static Schema GetOrCreate()
        {
            Schema existing =
                Schema.Lookup(
                    SecurityConstants.SchemaGuid);
            Debug.WriteLine("Existing schema: " + (existing != null ? existing.SchemaName : "null"));
            if (existing != null)
                return existing;

            SchemaBuilder builder =
                new SchemaBuilder(
                    SecurityConstants.SchemaGuid);

            builder.SetSchemaName(
                SecurityConstants.SchemaName);

            builder.SetReadAccessLevel(
                AccessLevel.Public);

            builder.SetWriteAccessLevel(
                AccessLevel.Public);

            builder.AddSimpleField(
                SecurityConstants.IsLockedField,
                typeof(bool));

            builder.AddSimpleField(
                SecurityConstants.PasswordHashField,
                typeof(string));

            builder.AddSimpleField(
                SecurityConstants.SaltField,
                typeof(string));

            return builder.Finish();
        }

        public static Schema GetExisting()
        {            
            return Schema.Lookup(
                SecurityConstants.SchemaGuid);
        }
    }
}
