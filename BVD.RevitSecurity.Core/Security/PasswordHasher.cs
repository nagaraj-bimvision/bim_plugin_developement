using Autodesk.Revit.DB;
using BVD.RevitSecurity.Core.Models;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace BVD.RevitSecurity.Core.Security
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100_000;

        public static string GenerateSalt()
        {
            byte[] salt = new byte[SaltSize];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            return Convert.ToBase64String(salt);
        }

        public static string Hash(
            string password,
            string salt)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(
                        password,
                        Convert.FromBase64String(salt),
                        Iterations,
                        HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(HashSize);
                return Convert.ToBase64String(hash);
            }
        }

        public static bool Verify(
            string password,
            string salt,
            string storedHash)
        {
            string enteredHash = Hash(password, salt);
            return FixedTimeEquals(
                Convert.FromBase64String(enteredHash),
                Convert.FromBase64String(storedHash));
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            int diff = a.Length ^ b.Length;
            int length = Math.Max(a.Length, b.Length);
            for (int i = 0; i < length; i++)
            {
                byte ai = i < a.Length ? a[i] : (byte)0;
                byte bi = i < b.Length ? b[i] : (byte)0;
                diff |= ai ^ bi;
            }
            return diff == 0;
        }
    }

    public static class LockFileStore
    {
        private const string FileMarker = "BVD-REVIT-SECURITY-1";
        private const string FileSuffix = ".bvdlock";

        public static bool IsSupportedDocument(Document document)
        {
            return document != null &&
                   !document.IsWorkshared &&
                   !string.IsNullOrWhiteSpace(document.PathName) &&
                   Path.IsPathRooted(document.PathName) &&
                   File.Exists(document.PathName);
        }

        public static string GetSidecarPath(string modelPath)
        {
            if (string.IsNullOrWhiteSpace(modelPath) || !Path.IsPathRooted(modelPath))
                throw new ArgumentException("A local RVT file path is required.", nameof(modelPath));

            return Path.GetFullPath(modelPath) + FileSuffix;
        }

        public static bool Exists(string modelPath)
        {
            return File.Exists(GetSidecarPath(modelPath));
        }

        public static void Write(string modelPath, SecurityData data)
        {
            if (data == null || !data.IsLocked ||
                string.IsNullOrWhiteSpace(data.Salt) ||
                string.IsNullOrWhiteSpace(data.PasswordHash))
            {
                throw new ArgumentException("A locked model with a salt and password hash is required.", nameof(data));
            }

            string sidecarPath = GetSidecarPath(modelPath);
            string temporaryPath = sidecarPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                File.WriteAllLines(
                    temporaryPath,
                    new[] { FileMarker, data.Salt, data.PasswordHash },
                    new UTF8Encoding(false));

                if (File.Exists(sidecarPath))
                    File.Replace(temporaryPath, sidecarPath, null);
                else
                    File.Move(temporaryPath, sidecarPath);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }

        public static bool TryRead(
            string modelPath,
            out string salt,
            out string passwordHash)
        {
            salt = null;
            passwordHash = null;

            string sidecarPath = GetSidecarPath(modelPath);
            if (!File.Exists(sidecarPath))
                return false;

            string[] lines = File.ReadAllLines(sidecarPath);
            if (lines.Length != 3 || lines[0] != FileMarker ||
                string.IsNullOrWhiteSpace(lines[1]) ||
                string.IsNullOrWhiteSpace(lines[2]))
            {
                throw new InvalidDataException("The local model lock sidecar is invalid.");
            }

            salt = lines[1];
            passwordHash = lines[2];
            return true;
        }

        public static void Delete(string modelPath)
        {
            string sidecarPath = GetSidecarPath(modelPath);
            if (File.Exists(sidecarPath))
                File.Delete(sidecarPath);
        }
    }
}
