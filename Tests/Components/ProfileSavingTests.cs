using System;
using System.IO;
using GdUnit4;
using Godot;
using MessagePack;
using static ComponentTestBase;

/// <summary>Saving never costs the file that was there, and a damaged one is told apart from a good one.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class ProfileSavingTests
{
    const string Folder = "user://ProfileSavingTests";
    const string Path = Folder + "/Profile1.dat";

    // What a run that was stopped left behind
    [BeforeTest]
    public void ClearOld() => Clear();

    [AfterTest]
    public void Clear()
    {
        var folder = ProjectSettings.GlobalizePath(Folder);
        if(Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    [TestCase]
    public void ASaveReplacesTheOldFile()
    {
        MessagePackData.Save(Path, new Profile { Name = "A much longer first name" });
        MessagePackData.Save(Path, new Profile { Name = "Second" });
        Same("Second", MessagePackData.Load<Profile>(Path).Name, "the saved name");
        Same(1, Directory.GetFiles(ProjectSettings.GlobalizePath(Folder)).Length, "files left in the folder");
    }

    [TestCase]
    public void AFailedSaveKeepsTheOldFile()
    {
        MessagePackData.Save(Path, new Profile { Name = "Kept" });
        // Nothing can be written where the new file goes
        Directory.CreateDirectory(ProjectSettings.GlobalizePath(Path + ".tmp"));
        var failed = false;
        try { MessagePackData.Save(Path, new Profile { Name = "Lost" }); }
        catch(IOException) { failed = true; }
        Check(failed, "the save that couldn't be written didn't say so");
        Same("Kept", MessagePackData.Load<Profile>(Path).Name, "the name after a failed save");
    }

    [TestCase]
    public void ADamagedProfileIsNoProfile()
    {
        var files = new RevDataManager();
        try
        {
            var profiles = new PlayerProfiles(files);
            var slot = new SaveSlot(0, Path, DateTime.Now);
            MessagePackData.Save(Path, new Profile { Name = "Good" });
            Same("Good", profiles.TryRead(slot)?.Name, "a good profile");

            var file = ProjectSettings.GlobalizePath(Path);
            var whole = File.ReadAllBytes(file);
            foreach(var length in new[] { 0, whole.Length / 2 })
            {
                File.WriteAllBytes(file, whole[..length]);
                Check(profiles.TryRead(slot) is null, $"a profile cut to {length} of {whole.Length} bytes was read");
            }
        }
        finally
        {
            files.Free();
        }
    }
}
