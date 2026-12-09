using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.Animals.Beef;
using H.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace H.Core.Test.Models.Animals
{
    /// <summary>
    /// Saved farms must open with every management period's dates exactly as saved. A period's number of days and
    /// duration are worked out from its dates, so a saved day count that disagrees with them gives way to them; the
    /// saved count is used only when the saved end date can't be.
    /// </summary>
    [TestClass]
    public class ManagementPeriodLoadingTest
    {
        #region Fields

        private string _folder;

        #endregion

        #region Initialization

        [TestInitialize]
        public void TestInitialize()
        {
            _folder = Path.Combine(Path.GetTempPath(), "holos-management-period-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            try
            {
                if (Directory.Exists(_folder))
                {
                    Directory.Delete(_folder, recursive: true);
                }
            }
            catch (IOException)
            {
                // A leftover temp folder is not worth failing a test over
            }
        }

        #endregion

        #region A single saved period

        /// <summary>
        /// A farm saved before the day count was worked out from the dates can hold a count and duration that disagree
        /// with them. The dates are what the user sees, so they win.
        /// </summary>
        [TestMethod]
        public void LoadingAPeriodWhoseDayCountDisagreesWithItsDatesKeepsTheDates()
        {
            var managementPeriod = Load("{\"Start\":\"2024-01-01T00:00:00\",\"End\":\"2024-01-31T00:00:00\",\"Duration\":\"20.00:00:00\",\"NumberOfDays\":25}");

            AssertDates(managementPeriod, new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
        }

        [TestMethod]
        public void LoadingAPeriodWithTheDayCountBeforeTheEndDateKeepsTheDates()
        {
            var managementPeriod = Load("{\"Start\":\"2024-01-01T00:00:00\",\"NumberOfDays\":25,\"End\":\"2024-01-31T00:00:00\"}");

            AssertDates(managementPeriod, new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
        }

        /// <summary>
        /// A new period starts on January 1 of the current year. The saved dates are read one at a time, so a saved
        /// date must not be checked against that placeholder: an end date from an earlier year listed before its start
        /// date would otherwise be refused and lost.
        /// </summary>
        [DataTestMethod]
        [DataRow(2015, true)]
        [DataRow(2015, false)]
        [DataRow(2040, true)]
        [DataRow(2040, false)]
        public void LoadingAPeriodKeepsItsSavedDatesWhateverTheYearAndWhicheverDateIsListedFirst(int year, bool startListedFirst)
        {
            var start = "\"Start\":\"" + year + "-04-01T00:00:00\"";
            var end = "\"End\":\"" + year + "-06-30T00:00:00\"";
            var json = "{" + (startListedFirst ? start + "," + end : end + "," + start) + "}";

            var managementPeriod = Load(json);

            AssertDates(managementPeriod, new DateTime(year, 4, 1), new DateTime(year, 6, 30));
            Assert.AreEqual(91, managementPeriod.NumberOfDays);
        }

        /// <summary>
        /// The defaults used to give January 1 to January 31 a count of 30. Opened now, such a period counts the 31 days
        /// its dates cover.
        /// </summary>
        [TestMethod]
        public void LoadingAPeriodBuiltFromTheOldDefaultsCountsEveryDayItsDatesCover()
        {
            var managementPeriod = Load("{\"Start\":\"2024-01-01T00:00:00\",\"End\":\"2024-01-31T00:00:00\",\"Duration\":\"30.00:00:00\",\"NumberOfDays\":30}");

            Assert.AreEqual(31, managementPeriod.NumberOfDays);
            Assert.AreEqual(TimeSpan.FromDays(31), managementPeriod.Duration);
        }

        [TestMethod]
        public void LoadingAOneDayPeriodKeepsItAtOneDay()
        {
            var managementPeriod = Load("{\"Start\":\"2024-05-15T00:00:00\",\"End\":\"2024-05-15T00:00:00\",\"NumberOfDays\":0}");

            AssertDates(managementPeriod, new DateTime(2024, 5, 15), new DateTime(2024, 5, 15));
            Assert.AreEqual(1, managementPeriod.NumberOfDays);
        }

        /// <summary>
        /// With no end date saved there is nothing for the dates to win with, so the day count sets the end date.
        /// </summary>
        [TestMethod]
        public void LoadingAPeriodWithNoEndDateTakesTheEndDateFromTheDayCount()
        {
            var managementPeriod = Load("{\"Start\":\"2024-01-01T00:00:00\",\"NumberOfDays\":10}");

            AssertDates(managementPeriod, new DateTime(2024, 1, 1), new DateTime(2024, 1, 10));
        }

        /// <summary>
        /// A saved end date before the start date can't be used, so the saved day count decides the length, as it did
        /// before the count was worked out from the dates.
        /// </summary>
        [TestMethod]
        public void LoadingAPeriodWhoseEndDateIsBeforeItsStartDateTakesTheEndDateFromTheDayCount()
        {
            var managementPeriod = Load("{\"Start\":\"2024-03-01T00:00:00\",\"End\":\"2024-02-01T00:00:00\",\"NumberOfDays\":10}");

            AssertDates(managementPeriod, new DateTime(2024, 3, 1), new DateTime(2024, 3, 10));
        }

        [TestMethod]
        public void LoadingAPeriodWithNeitherAnEndDateNorADayCountLeavesItWithNoDays()
        {
            var managementPeriod = Load("{\"Start\":\"2024-01-01T00:00:00\"}");

            Assert.AreEqual(default(DateTime), managementPeriod.End);
            Assert.AreEqual(0, managementPeriod.NumberOfDays);
            Assert.AreEqual(TimeSpan.Zero, managementPeriod.Duration);
        }

        /// <summary>
        /// Once loaded, the period checks its dates again: loading must not leave the checks switched off.
        /// </summary>
        [TestMethod]
        public void ALoadedPeriodStillRefusesAnEndDateBeforeItsStartDate()
        {
            var managementPeriod = Load("{\"Start\":\"2024-03-01T00:00:00\",\"End\":\"2024-03-31T00:00:00\"}");

            managementPeriod.End = new DateTime(2024, 2, 1);
            managementPeriod.Start = new DateTime(2024, 4, 1);

            AssertDates(managementPeriod, new DateTime(2024, 3, 1), new DateTime(2024, 3, 31));
        }

        #endregion

        #region Saving

        [TestMethod]
        public void ASavedPeriodLoadsWithTheSameDatesAndDays()
        {
            var saved = new ManagementPeriod { Start = new DateTime(2019, 11, 15) };
            saved.End = new DateTime(2020, 2, 29);

            var loaded = Load(Save(saved));

            AssertDates(loaded, saved.Start, saved.End);
            Assert.AreEqual(107, loaded.NumberOfDays);
        }

        /// <summary>
        /// The day count and duration are still written to the file, matching the dates, so an earlier version of Holos
        /// opening the file works with the same length.
        /// </summary>
        [TestMethod]
        public void ASavedFileHoldsADayCountAndDurationThatMatchTheDates()
        {
            var saved = new ManagementPeriod { Start = new DateTime(2024, 1, 1) };
            saved.End = new DateTime(2024, 1, 31);

            var json = JObject.Parse(Save(saved));

            Assert.AreEqual(31, json.Value<int>(nameof(ManagementPeriod.NumberOfDays)));
            Assert.AreEqual(TimeSpan.FromDays(31), TimeSpan.Parse(json.Value<string>(nameof(ManagementPeriod.Duration))));
        }

        #endregion

        #region A saved animal group

        /// <summary>
        /// Moving a period's neighbours is for edits the user makes. Opening a farm must not move periods that were saved
        /// with a gap between them or overlapping.
        /// </summary>
        [TestMethod]
        public void LoadingAGroupLeavesGapsAndOverlapsBetweenItsPeriodsAsSaved()
        {
            var group = new AnimalGroup();
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31)));
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2024, 3, 1), new DateTime(2024, 3, 31)));
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2024, 3, 15), new DateTime(2024, 4, 30)));

            var loaded = Load<AnimalGroup>(Save(group));

            Assert.AreEqual(3, loaded.ManagementPeriods.Count);
            AssertDates(loaded.ManagementPeriods[0], new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
            AssertDates(loaded.ManagementPeriods[1], new DateTime(2024, 3, 1), new DateTime(2024, 3, 31));
            AssertDates(loaded.ManagementPeriods[2], new DateTime(2024, 3, 15), new DateTime(2024, 4, 30));
        }

        [TestMethod]
        public void AfterLoadingAGroupLengtheningAPeriodStillMovesTheNextOneAlong()
        {
            var group = new AnimalGroup();
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31)));
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2024, 2, 1), new DateTime(2024, 2, 29)));

            var loaded = Load<AnimalGroup>(Save(group));
            loaded.ManagementPeriods[0].End = new DateTime(2024, 2, 10);

            Assert.AreEqual(new DateTime(2024, 2, 11), loaded.ManagementPeriods[1].Start);
        }

        #endregion

        #region Through Storage

        /// <summary>
        /// The same path Holos takes: <see cref="Storage.Save"/> to the data file, then <see cref="Storage.Load"/>.
        /// </summary>
        [TestMethod]
        public void SavingAndOpeningAFarmKeepsEveryPeriodsDates()
        {
            var group = new AnimalGroup { Name = "Cows" };
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2019, 1, 1), new DateTime(2019, 4, 30)));
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2019, 5, 1), new DateTime(2019, 10, 31)));
            group.ManagementPeriods.Add(BuildPeriod(new DateTime(2019, 11, 1), new DateTime(2020, 2, 29)));

            var animalComponent = new CowCalfComponent { Name = "Cow-calf" };
            animalComponent.Groups.Add(group);

            var farm = new Farm { Name = "Farm" };
            farm.Components.Add(animalComponent);

            var saving = new RedirectedStorage(_folder) { ApplicationData = new ApplicationData() };
            saving.ApplicationData.Farms.Add(farm);
            saving.ApplicationData.GlobalSettings.ActiveFarm = farm;
            saving.Save();

            var opening = new RedirectedStorage(_folder);
            opening.Load();

            Assert.IsTrue(opening.IsDataLoaded, "Storage reported the data was not loaded");
            var periods = opening.ApplicationData.Farms.Single().AnimalComponents.Single().Groups.Single().ManagementPeriods;
            AssertDates(periods[0], new DateTime(2019, 1, 1), new DateTime(2019, 4, 30));
            AssertDates(periods[1], new DateTime(2019, 5, 1), new DateTime(2019, 10, 31));
            AssertDates(periods[2], new DateTime(2019, 11, 1), new DateTime(2020, 2, 29));
        }

        #endregion

        #region Copying

        /// <summary>
        /// Copying a component copies its periods onto new ones, which start out on January 1 of the current year.
        /// </summary>
        [TestMethod]
        public void CopyingAPeriodFromAnEarlierYearKeepsItsDatesAndDays()
        {
            var original = BuildPeriod(new DateTime(2015, 3, 1), new DateTime(2015, 8, 31));

            var copy = new AnimalComponentHelper().ReplicateManagementPeriod(original);

            AssertDates(copy, original.Start, original.End);
            Assert.AreEqual(184, copy.NumberOfDays);
        }

        #endregion

        #region Farm files

        /// <summary>
        /// The farms the golden-file tests use were saved by earlier versions of Holos; most of their periods hold a day
        /// count one short of their dates. Every period must open with the dates in the file.
        /// </summary>
        [DataTestMethod]
        [DataRow("Farm1.json")]
        [DataRow("Farm2.json")]
        [DataRow("Farm3.json")]
        [DataRow("Farm4.json")]
        public void EveryPeriodInASavedTestFarmOpensWithTheDatesInTheFile(string fileName)
        {
            var checkedPeriods = AssertFarmFileOpensWithSavedDates(GetFixtureFilePath(fileName));

            Assert.IsTrue(checkedPeriods > 0, "the file should contain management periods");
        }

        /// <summary>
        /// Opening a farm saved by an earlier version settles its day counts on its dates. Saving it again and reopening
        /// it must give back every period exactly as it was first opened.
        /// </summary>
        [DataTestMethod]
        [DataRow("Farm1.json")]
        [DataRow("Farm2.json")]
        [DataRow("Farm3.json")]
        [DataRow("Farm4.json")]
        public void ASavedTestFarmSavedAgainAndReopenedKeepsEveryPeriodAsItWasFirstOpened(string fileName)
        {
            var opened = new Storage().GetFarmsFromExportFile(GetFixtureFilePath(fileName)).ToList();
            var firstOpening = GetPeriods(opened).ToDictionary(x => x.Guid, x => (x.Start, x.End, x.NumberOfDays, x.Duration));

            // As the GUI's Export Farm writes the file
            var path = Path.Combine(_folder, fileName);
            using (var writer = File.CreateText(path))
            {
                new JsonSerializer { TypeNameHandling = TypeNameHandling.Auto }.Serialize(writer, opened, typeof(Farm));
            }

            var reopened = GetPeriods(new Storage().GetFarmsFromExportFile(path)).ToList();

            Assert.IsTrue(firstOpening.Count > 0, "the file should contain management periods");
            Assert.AreEqual(firstOpening.Count, reopened.Count, "every period should come back");
            foreach (var managementPeriod in reopened)
            {
                Assert.IsTrue(firstOpening.TryGetValue(managementPeriod.Guid, out var first), $"{managementPeriod.Name} was not in the farm first opened");
                Assert.AreEqual(first, (managementPeriod.Start, managementPeriod.End, managementPeriod.NumberOfDays, managementPeriod.Duration), managementPeriod.Name);
            }
        }

        /// <summary>
        /// Runs the same check over a folder of real farm files. Set HOLOS_FARM_FILES_TO_CHECK to the folder; files are
        /// searched in its subfolders too. Not run otherwise, since the files are not part of the repository.
        /// </summary>
        [TestMethod]
        public void EveryPeriodInEachFarmFileInAFolderOpensWithTheDatesInTheFile()
        {
            var folder = Environment.GetEnvironmentVariable("HOLOS_FARM_FILES_TO_CHECK");
            if (string.IsNullOrWhiteSpace(folder) || Directory.Exists(folder) == false)
            {
                Assert.Inconclusive("Set HOLOS_FARM_FILES_TO_CHECK to a folder of farm files to run this check.");
            }

            const long largestFileToCheck = 100L * 1024 * 1024;
            var report = new List<string>();
            var failures = new List<string>();

            foreach (var path in Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories))
            {
                if (new FileInfo(path).Length > largestFileToCheck)
                {
                    report.Add($"skipped (over 100 MB): {path}");
                    continue;
                }

                try
                {
                    report.Add($"{AssertFarmFileOpensWithSavedDates(path)} periods: {path}");
                }
                catch (AssertFailedException e)
                {
                    failures.Add($"{path}: {e.Message}");
                }
                catch (Exception e)
                {
                    report.Add($"not a farm export ({e.GetType().Name}): {path}");
                }
            }

            Console.WriteLine(string.Join(Environment.NewLine, report));
            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Opens a farm export the way Holos does and compares every management period with its entry in the file,
        /// matched by its Guid. Returns how many periods were compared.
        /// </summary>
        private static int AssertFarmFileOpensWithSavedDates(string path)
        {
            var savedDates = ReadSavedPeriodDates(path);
            var farms = new Storage().GetFarmsFromExportFile(path).ToList();
            if (farms.Count == 0)
            {
                throw new InvalidDataException("no farms in the file");
            }

            var checkedPeriods = 0;
            foreach (var managementPeriod in GetPeriods(farms))
            {
                var name = $"{Path.GetFileName(path)}, {managementPeriod.Name} ({managementPeriod.Guid})";
                Assert.IsTrue(savedDates.TryGetValue(managementPeriod.Guid, out var saved), $"{name} is not in the file");

                Assert.AreEqual(saved.Start, managementPeriod.Start, $"{name}: start date");
                if (saved.End.HasValue && saved.End.Value >= saved.Start)
                {
                    Assert.AreEqual(saved.End.Value, managementPeriod.End, $"{name}: end date");
                }

                AssertDaysMatchDates(managementPeriod, name);
                checkedPeriods++;
            }

            return checkedPeriods;
        }

        private static IEnumerable<ManagementPeriod> GetPeriods(IEnumerable<Farm> farms)
        {
            return farms.SelectMany(farm => farm.AnimalComponents).SelectMany(component => component.Groups).SelectMany(group => group.ManagementPeriods);
        }

        /// <summary>
        /// The dates of every period saved in an animal group's list of periods, read straight from the file.
        /// </summary>
        private static Dictionary<Guid, (DateTime Start, DateTime? End)> ReadSavedPeriodDates(string path)
        {
            JContainer root;
            using (var reader = new JsonTextReader(new StreamReader(path)))
            {
                root = (JContainer)JToken.ReadFrom(reader);
            }

            var result = new Dictionary<Guid, (DateTime Start, DateTime? End)>();
            foreach (var property in root.Descendants().OfType<JProperty>().Where(x => x.Name == nameof(AnimalGroup.ManagementPeriods)))
            {
                var items = property.Value is JObject wrapper ? wrapper["$values"] : property.Value;
                foreach (var period in items?.Children<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var guid = period.Value<string>(nameof(ManagementPeriod.Guid));
                    if (guid == null || period[nameof(ManagementPeriod.Start)] == null)
                    {
                        continue;
                    }

                    var start = period.Value<DateTime>(nameof(ManagementPeriod.Start));
                    var end = period[nameof(ManagementPeriod.End)] == null ? (DateTime?)null : period.Value<DateTime>(nameof(ManagementPeriod.End));
                    result[Guid.Parse(guid)] = (start, end);
                }
            }

            return result;
        }

        private static string Save(object value)
        {
            // As Storage writes the data file
            var serializer = new JsonSerializer { TypeNameHandling = TypeNameHandling.Auto };
            using (var writer = new StringWriter())
            {
                serializer.Serialize(writer, value);
                return writer.ToString();
            }
        }

        private static ManagementPeriod Load(string json)
        {
            return Load<ManagementPeriod>(json);
        }

        private static T Load<T>(string json)
        {
            // As Storage reads the data file
            var serializer = new JsonSerializer { TypeNameHandling = TypeNameHandling.Auto };
            using (var reader = new JsonTextReader(new StringReader(json)))
            {
                return serializer.Deserialize<T>(reader);
            }
        }

        private static ManagementPeriod BuildPeriod(DateTime start, DateTime end)
        {
            var managementPeriod = new ManagementPeriod { Start = start };
            managementPeriod.End = end;

            return managementPeriod;
        }

        private static void AssertDates(ManagementPeriod managementPeriod, DateTime start, DateTime end)
        {
            Assert.AreEqual(start, managementPeriod.Start, "start date");
            Assert.AreEqual(end, managementPeriod.End, "end date");
            AssertDaysMatchDates(managementPeriod, "the period");
        }

        private static void AssertDaysMatchDates(ManagementPeriod managementPeriod, string name)
        {
            var daysSpanned = (managementPeriod.End.Date - managementPeriod.Start.Date).TotalDays + 1;

            Assert.AreEqual(daysSpanned, managementPeriod.NumberOfDays, $"{name}: the number of days does not match the dates");
            Assert.AreEqual(daysSpanned, managementPeriod.Duration.TotalDays, $"{name}: the duration does not match the dates");
        }

        private static string GetFixtureFilePath(string fileName, [CallerFilePath] string thisFile = "")
        {
            return Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Services", "Animals", "Baselines", fileName);
        }

        /// <summary>
        /// Storage writing to a throwaway folder instead of the user's own data folder.
        /// </summary>
        private class RedirectedStorage : Storage
        {
            private readonly string _folder;
            private readonly string _backupFolder = "backups-" + Guid.NewGuid().ToString("N");

            public RedirectedStorage(string folder)
            {
                _folder = folder;
            }

            protected override string GetUserFolderPath(bool isBackupFolder = false)
            {
                return isBackupFolder ? Path.Combine(_folder, _backupFolder) : _folder;
            }
        }

        #endregion
    }
}
