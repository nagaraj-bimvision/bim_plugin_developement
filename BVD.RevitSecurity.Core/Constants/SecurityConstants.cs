using System;

namespace BVD.RevitSecurity.Core.Constants
{
    public static class SecurityConstants
    {
        public static readonly Guid SchemaGuid =
            new Guid("5D0A3D2C-CAB8-4B6A-AE1A-11B4C15B1234");

        public const string SchemaName =
            "BVD_RevitSecurity";

        public const string IsLockedField =
            "IsLocked";

        public const string PasswordHashField =
            "PasswordHash";

        public const string SaltField =
            "Salt";
    }
}