using System;
using System.IO;
using NUnit.Framework;
using Tide.View;

namespace Tide.Tests
{
    /// <summary>
    /// The save survives the game being killed in the middle of writing it (Android does this when the player
    /// swipes the game away). Each test uses its own temporary folder and deletes it afterwards.
    /// </summary>
    public class SaveTests
    {
        string _dir;
        string MainFile => Path.Combine(_dir, "tide_save.json");

        [SetUp]
        public void PointTheSaveAtATempFolder()
        {
            _dir = Path.Combine(Path.GetTempPath(), "tide-save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            TideSave.FolderOverride = _dir;
        }

        [TearDown]
        public void PutTheSaveBack()
        {
            TideSave.FolderOverride = null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void Load_MainFileCutOffMidWrite_RecoversTheLastGoodSave()
        {
            // Arrange: two good saves, then the main file is cut in half as if the phone died while writing it
            TideSave.Data.RecordWin(1, 3);
            TideSave.Save();
            TideSave.Data.RecordWin(2, 2);
            TideSave.Save();
            string text = File.ReadAllText(MainFile);
            File.WriteAllText(MainFile, text.Substring(0, text.Length / 2));

            // Act: the next start of the game loads the save again
            TideSave.FolderOverride = _dir;
            var loaded = TideSave.Data;

            // Assert: the progress of the last good save is still there, not a brand new save
            Assert.AreEqual(3, loaded.StarsFor(1));
        }

        [Test]
        public void Load_GameKilledBetweenTheTwoStepsOfASave_UsesTheFinishedTempFile()
        {
            // Arrange: a finished temp file and no main file (killed after the old save was removed, before the
            // new one was moved into its place)
            TideSave.Data.RecordWin(1, 2);
            TideSave.Save();
            File.Move(MainFile, MainFile + ".tmp");

            // Act
            TideSave.FolderOverride = _dir;
            var loaded = TideSave.Data;

            // Assert
            Assert.AreEqual(2, loaded.StarsFor(1));
        }
    }
}
