using System;
using System.IO;
using System.Reflection;
using Outlands.HeadlessRenderStability;

class TestReferenceFiles
{
    static int Checks;
    static void Require(bool pass, string message) { Checks++; if (!pass) throw new Exception(message); }
    static void Main(string[] args)
    {
        var root = Path.Combine(Path.GetFullPath(args[0]), Guid.NewGuid().ToString("N"));
        var managed = Path.Combine(root, "Managed");
        var plugins = Path.Combine(root, "plugins");
        var fikaDir = Path.Combine(plugins, "Fika");
        Directory.CreateDirectory(managed); Directory.CreateDirectory(fikaDir);
        var game = Path.Combine(managed, "Assembly-CSharp.dll");
        var fika = Path.Combine(fikaDir, "Fika.Headless.dll");
        var bytes = File.ReadAllBytes(typeof(TestReferenceFiles).Assembly.Location);
        File.WriteAllBytes(game, bytes); File.WriteAllBytes(fika, bytes);

        // Reproduce the actual BepInEx prepatch loading mode. The assembly is
        // real managed PE loaded from bytes, not an object with a fake Location.
        var inMemory = Assembly.Load(bytes);
        Require(inMemory.Location == String.Empty, "Fixture did not reproduce an in-memory assembly");
        bool oldPathFailed = false;
        try { File.ReadAllBytes(inMemory.Location); }
        catch (ArgumentException) { oldPathFailed = true; }
        Require(oldPathFailed, "Old Location-based regression was not reproduced");
        string canonicalGame, canonicalFika, refusal;
        Require(ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Canonical references rejected for an in-memory assembly");
        Require(NativePins.Digest(File.ReadAllBytes(canonicalGame)) == NativePins.Digest(bytes), "Canonical game bytes differ");
        Require(NativePins.Digest(File.ReadAllBytes(canonicalFika)) == NativePins.Digest(bytes), "Canonical Fika bytes differ");
        Require(AssemblyName.GetAssemblyName(canonicalGame).FullName == inMemory.GetName().FullName, "Loaded/disk identity comparison failed");

        Require(!ReferenceFiles.TryResolve("", plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Empty managed root accepted");
        Require(!ReferenceFiles.TryResolve(managed, "", fika, out canonicalGame, out canonicalFika, out refusal), "Empty plugin root accepted");
        Require(!ReferenceFiles.TryResolve(managed, plugins, "", out canonicalGame, out canonicalFika, out refusal), "Empty plugin location accepted");
        Require(!ReferenceFiles.TryResolve("relative", plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Relative managed root accepted");
        Require(!ReferenceFiles.TryResolve(managed, plugins, "Fika.Headless.dll", out canonicalGame, out canonicalFika, out refusal), "Relative plugin file accepted");
        var outside = Path.Combine(root, "Fika.Headless.dll"); File.WriteAllBytes(outside, bytes);
        Require(!ReferenceFiles.TryResolve(managed, plugins, outside, out canonicalGame, out canonicalFika, out refusal), "Plugin outside registered plugin root accepted");
        var sibling = Path.Combine(root, "plugins-sibling"); Directory.CreateDirectory(sibling);
        var siblingFile = Path.Combine(sibling, "Fika.Headless.dll"); File.WriteAllBytes(siblingFile, bytes);
        Require(!ReferenceFiles.TryResolve(managed, plugins, siblingFile, out canonicalGame, out canonicalFika, out refusal), "Sibling with matching prefix accepted");
        var wrongName = Path.Combine(fikaDir, "other.dll"); File.WriteAllBytes(wrongName, bytes);
        Require(!ReferenceFiles.TryResolve(managed, plugins, wrongName, out canonicalGame, out canonicalFika, out refusal), "Unexpected plugin filename accepted");
        File.Delete(fika);
        Require(!ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Missing plugin file accepted");
        Directory.CreateDirectory(fika);
        Require(!ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Directory accepted as assembly");
        Directory.Delete(fika); File.WriteAllBytes(fika, new byte[0]);
        Require(!ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Empty assembly file accepted");
        using (var stream = new FileStream(fika, FileMode.Create)) stream.SetLength(4 * 1024 * 1024 + 1);
        Require(!ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Oversized assembly accepted");
        File.Delete(fika); File.CreateSymbolicLink(fika, outside);
        Require(!ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Linked assembly accepted");
        File.Delete(fika); File.WriteAllBytes(fika, bytes);
        var linked = Path.Combine(root, "linked-managed"); Directory.CreateSymbolicLink(linked, managed);
        Require(!ReferenceFiles.TryResolve(linked, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Linked ancestor accepted");
        var physicalDrive = Path.Combine(root, "physical-drive");
        var driveManaged = Path.Combine(physicalDrive, "Managed");
        Directory.CreateDirectory(driveManaged);
        File.WriteAllBytes(Path.Combine(driveManaged, "Assembly-CSharp.dll"), bytes);
        var mappedDrive = Path.Combine(root, "mapped-drive"); Directory.CreateSymbolicLink(mappedDrive, physicalDrive);
        Require(ReferenceFiles.TryResolve(Path.Combine(mappedDrive, "Managed"), plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Trusted managed tree beneath a mapped drive was rejected");
        Require(NativePins.Digest(File.ReadAllBytes(canonicalGame)) == NativePins.Digest(bytes), "Mapped drive reference bytes were not pinned");
        Require(ReferenceFiles.TryResolve(managed, plugins, fika, out canonicalGame, out canonicalFika, out refusal), "Valid references no longer pass after negative fixtures");
        Console.WriteLine("Real in-memory assembly and canonical reference path tests: " + Checks + " checks passed.");
    }
}
