using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using KKManager.Properties;
using KKManager.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests.Functions
{
    [TestClass]
    public class ZipmodToolsTests
    {
        private const string Modpack = @"mods\Sideloader Modpack";
        private const string OtherMods = @"mods\MyMods";

        private DirectoryInfo _root;

        [TestInitialize]
        public void Initialize()
        {
            // Don't fill the recycle bin with test files
            Settings.Default.DeleteToRecycleBin = false;
            _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        }

        [TestCleanup]
        public void Cleanup() => _root.Delete(true);

        [TestMethod]
        public void KeepsNewerVersionOutsideOfModpack()
        {
            AddZipmod(Modpack, "old.zipmod", "1.0", 2);
            var newer = AddZipmod(OtherMods, "new.zipmod", "1.1", 1);

            AssertOnlyRemaining(newer);
        }

        [TestMethod]
        public void KeepsNewerVersionInsideOfModpack()
        {
            var newer = AddZipmod(Modpack, "new.zipmod", "1.10", 1);
            AddZipmod(OtherMods, "old.zipmod", "1.9", 2);

            AssertOnlyRemaining(newer);
        }

        [TestMethod]
        public void PrefersModpackIfVersionsAreEqual()
        {
            var modpack = AddZipmod(Modpack, "a.zipmod", "1.0", 1);
            AddZipmod(OtherMods, "a longer name.zipmod", "v1.0", 2);

            AssertOnlyRemaining(modpack);
        }

        [TestMethod]
        public void KeepsLastWrittenIfVersionIsMissing()
        {
            AddZipmod(OtherMods, "old.zipmod", "1.0", 1);
            var newer = AddZipmod(OtherMods, "new.zipmod", "", 2);

            AssertOnlyRemaining(newer);
        }

        private string AddZipmod(string directory, string fileName, string version, int writeDay)
        {
            var path = Path.Combine(_root.CreateSubdirectory(directory).FullName, fileName);
            using (var zip = new ZipArchive(File.Create(path), ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("manifest.xml").Open()))
                writer.Write($"<manifest schema-ver=\"1\"><guid>test.mod</guid><name>Test</name><version>{version}</version></manifest>");
            File.SetLastWriteTimeUtc(path, new DateTime(2020, 1, writeDay));
            return path;
        }

        private void AssertOnlyRemaining(string expected)
        {
            ZipmodTools.RemoveDuplicateZipmodsInDir(_root, false);
            CollectionAssert.AreEqual(new[] { expected }, _root.GetFiles("*", SearchOption.AllDirectories).Select(x => x.FullName).ToArray());
        }
    }
}
