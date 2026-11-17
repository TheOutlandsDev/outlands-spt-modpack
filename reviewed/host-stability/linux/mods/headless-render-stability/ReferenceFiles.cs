using System;
using System.IO;

namespace Outlands.HeadlessRenderStability
{
    internal static class ReferenceFiles
    {
        internal static bool TryResolve(string managedRoot, string pluginsRoot, string fikaLocation,
            out string gameFile, out string fikaFile, out string refusal)
        {
            gameFile = fikaFile = null;
            refusal = "canonical frozen reference paths are missing or unsafe";
            try
            {
                if (String.IsNullOrWhiteSpace(managedRoot)) { refusal = "managed reference root is empty"; return false; }
                if (String.IsNullOrWhiteSpace(pluginsRoot)) { refusal = "plugin reference root is empty"; return false; }
                if (String.IsNullOrWhiteSpace(fikaLocation)) { refusal = "registered Fika location is empty"; return false; }
                if (!Path.IsPathRooted(managedRoot) || !Path.IsPathRooted(pluginsRoot) || !Path.IsPathRooted(fikaLocation))
                { refusal = "canonical reference input is relative"; return false; }
                var managed = Path.GetFullPath(managedRoot);
                var plugins = Path.GetFullPath(pluginsRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var game = Path.GetFullPath(Path.Combine(managed, "Assembly-CSharp.dll"));
                var fika = Path.GetFullPath(fikaLocation);
                var comparison = Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                if (!fika.StartsWith(plugins, comparison)) { refusal = "registered Fika location is outside the plugin root"; return false; }
                if (!String.Equals(Path.GetFileName(fika), "Fika.Headless.dll", comparison)) { refusal = "registered Fika filename is unexpected"; return false; }
                string detail;
                if (!SafeFile(game, managed, 32 * 1024 * 1024, comparison, out detail)) { refusal = "game reference " + detail; return false; }
                if (!SafeFile(fika, plugins.TrimEnd(Path.DirectorySeparatorChar), 4 * 1024 * 1024, comparison, out detail)) { refusal = "Fika reference " + detail; return false; }
                gameFile = game;
                fikaFile = fika;
                return true;
            }
            catch (ArgumentException) { refusal = "canonical reference path is invalid"; return false; }
            catch (NotSupportedException) { refusal = "canonical reference path syntax is unsupported"; return false; }
            catch (IOException) { refusal = "canonical reference file I/O is unavailable"; return false; }
            catch (UnauthorizedAccessException) { refusal = "canonical reference file access is unavailable"; return false; }
        }

        private static bool SafeFile(string path, string trustedRoot, long maximumBytes, StringComparison comparison, out string detail)
        {
            detail = "file is missing";
            if (!File.Exists(path)) return false;
            var file = new FileInfo(path);
            if (file.Length <= 0 || file.Length > maximumBytes) { detail = "file size is outside the frozen reference bound"; return false; }
            if ((file.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) { detail = "file is a link or directory"; return false; }
            var root = trustedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            for (var directory = file.Directory; directory != null; directory = directory.Parent)
            {
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) { detail = "has a linked directory inside its trusted root"; return false; }
                // BepInEx supplies the trusted canonical roots. Wine maps drive
                // ancestors (Z: -> /) using reparse points; they are not links
                // introduced inside either managed/plugin reference tree.
                if (String.Equals(directory.FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), root, comparison)) return true;
            }
            detail = "did not resolve beneath its trusted root";
            return false;
        }
    }
}
