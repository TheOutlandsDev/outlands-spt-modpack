using System;
using System.Security.Cryptography;

namespace Outlands.HeadlessRenderStability
{
    internal static class NativePins
    {
        internal const string Game = "faef6f0b9f142f9d047495ec3dccfd5d6974ac048368dc7045955cf54b117982";
        internal const string Fika = "91f3830609a659a0b54ea90c9f5dd2929807ce72c2edb3cc2b07992f74048dd3";
        // Loaded by the reviewed SPT prepatch profile: metadata tokens change,
        // while normalized opcodes/resolved operands/control flow are equal.
        internal const string Method = "91212f98ae0965473efff2a23da7e5e1709963e8fa9f3bd624f61d707dff3329";
        internal const string DiskMethod = "8e47334a7a182ceb238d318626fb86efaea1dabac3ace436e01178712746a43e";
        internal static string Digest(byte[] bytes)
        {
            using (var algorithm = SHA256.Create())
                return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        internal static bool Matches(string game, string fika, string method)
        {
            return String.Equals(game, Game, StringComparison.Ordinal) &&
                String.Equals(fika, Fika, StringComparison.Ordinal) &&
                String.Equals(method, Method, StringComparison.Ordinal);
        }
    }
}
