#region Imports

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using H.CLI.Converters;
using H.CLI.Handlers;
using H.CLI.UserInput;
using H.Core;
using H.Core.Calculators.Carbon;
using H.Core.Calculators.Nitrogen;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Providers.Feed;
using H.Core.Services.LandManagement;
using H.Core.Test;
using Microsoft.VisualStudio.TestTools.UnitTesting;

#endregion

namespace H.CLI.Test.Handlers
{
    /// <summary>
    /// Characterization baselines for the input files the CLI writes from a farm exported by the GUI: the settings file
    /// and one file per component. Each baseline holds every file written for a farm, in English or French.
    /// Regenerate with HOLOS_UPDATE_BASELINES=1.
    /// </summary>
    [TestClass]
    public class ExportedFarmsHandlerTest : UnitTestBase
    {
        #region Tests

        [TestMethod]
        [Ignore]
        public void PromptUserForLocationOfExportedFarms()
        {
        }

        [TestMethod]
        public void Baseline_Farm1_InputFiles_English()
        {
            this.RunBaseline("Farm1.en-CA.input-files.baseline.txt", "en-CA", () => this.BuildFarmSnapshot("Farm1.json"));
        }

        [TestMethod]
        public void Baseline_Farm1_InputFiles_French()
        {
            this.RunBaseline("Farm1.fr-CA.input-files.baseline.txt", "fr-CA", () => this.BuildFarmSnapshot("Farm1.json"));
        }

        [TestMethod]
        public void Baseline_Farm2_InputFiles_English()
        {
            this.RunBaseline("Farm2.en-CA.input-files.baseline.txt", "en-CA", () => this.BuildFarmSnapshot("Farm2.json"));
        }

        [TestMethod]
        public void Baseline_Farm2_InputFiles_French()
        {
            this.RunBaseline("Farm2.fr-CA.input-files.baseline.txt", "fr-CA", () => this.BuildFarmSnapshot("Farm2.json"));
        }

        [TestMethod]
        public void Baseline_Farm3_InputFiles_English()
        {
            this.RunBaseline("Farm3.en-CA.input-files.baseline.txt", "en-CA", () => this.BuildFarmSnapshot("Farm3.json"));
        }

        [TestMethod]
        public void Baseline_Farm3_InputFiles_French()
        {
            this.RunBaseline("Farm3.fr-CA.input-files.baseline.txt", "fr-CA", () => this.BuildFarmSnapshot("Farm3.json"));
        }

        /// <summary>
        /// The fixture farms hold beef, dairy and field components only. This covers the input file of every animal type,
        /// with a different value in every numeric column so that a column written in the wrong place changes the output.
        /// </summary>
        [TestMethod]
        public void Baseline_EveryAnimalType_InputFiles_English()
        {
            this.RunBaseline("AnimalTypes.en-CA.input-files.baseline.txt", "en-CA", this.BuildAnimalTypesSnapshot);
        }

        [TestMethod]
        public void Baseline_EveryAnimalType_InputFiles_French()
        {
            this.RunBaseline("AnimalTypes.fr-CA.input-files.baseline.txt", "fr-CA", this.BuildAnimalTypesSnapshot);
        }

        #endregion

        #region Private Methods

        private void RunBaseline(string baselineFileName, string cultureName, Func<string> buildSnapshot)
        {
            var thread = Thread.CurrentThread;
            var previousCulture = thread.CurrentCulture;
            var previousUiCulture = thread.CurrentUICulture;
            var previousCliCulture = CLILanguageConstants.culture;
            var previousDelimiter = CLILanguageConstants.Delimiter;
            var previousLanguageAddOn = CLILanguageConstants.OutputLanguageAddOn;
            var previousDataSeparator = CLILanguageConstants.DisplayDataSeparator;
            var previousMeasurementSystem = CLIUnitsOfMeasurementConstants.measurementSystem;

            string snapshot;
            try
            {
                // The CLI takes its language from the culture of the machine it runs on
                var culture = CultureInfo.GetCultureInfo(cultureName);
                thread.CurrentCulture = culture;
                thread.CurrentUICulture = culture;
                CLILanguageConstants.SetCulture(culture);
                CLIUnitsOfMeasurementConstants.measurementSystem = MeasurementSystemType.Metric;

                snapshot = buildSnapshot();
            }
            finally
            {
                thread.CurrentCulture = previousCulture;
                thread.CurrentUICulture = previousUiCulture;
                CLILanguageConstants.culture = previousCliCulture;
                CLILanguageConstants.Delimiter = previousDelimiter;
                CLILanguageConstants.OutputLanguageAddOn = previousLanguageAddOn;
                CLILanguageConstants.DisplayDataSeparator = previousDataSeparator;
                CLIUnitsOfMeasurementConstants.measurementSystem = previousMeasurementSystem;
            }

            var baselinePath = GetBaselineFilePath(baselineFileName);

            var updating = Environment.GetEnvironmentVariable("HOLOS_UPDATE_BASELINES") == "1";
            if (updating || File.Exists(baselinePath) == false)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(baselinePath));
                File.WriteAllText(baselinePath, snapshot);
                Assert.Inconclusive($"Baseline written to {baselinePath}. Commit it, then run again without HOLOS_UPDATE_BASELINES.");
                return;
            }

            var expected = File.ReadAllText(baselinePath).Replace("\r\n", "\n");
            var actual = snapshot.Replace("\r\n", "\n");
            if (expected == actual)
            {
                return;
            }

            var expectedLines = expected.Split('\n');
            var actualLines = actual.Split('\n');
            var differences = new StringBuilder();
            var shown = 0;
            for (var i = 0; i < Math.Max(expectedLines.Length, actualLines.Length) && shown < 25; i++)
            {
                var expectedLine = i < expectedLines.Length ? expectedLines[i] : "<missing>";
                var actualLine = i < actualLines.Length ? actualLines[i] : "<missing>";
                if (expectedLine != actualLine)
                {
                    differences.AppendLine($"  line {i + 1}: baseline [{expectedLine}]  current [{actualLine}]");
                    shown++;
                }
            }

            File.WriteAllText(baselinePath + ".actual", snapshot);
            Assert.Fail($"The input files differ from the baseline ({baselineFileName}).\n" +
                        $"Full current output at {baselinePath}.actual.\nFirst differences:\n{differences}");
        }

        /// <summary>
        /// Writes the input files of a fixture farm the way the CLI does for a farm exported from the GUI, and returns
        /// every file written, by relative path, in one string.
        /// </summary>
        private string BuildFarmSnapshot(string fixtureFileName)
        {
            var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath(fixtureFileName)).Single();

            var n2OEmissionFactorCalculator = new N2OEmissionFactorCalculator(_climateProvider);
            var iCbmSoilCarbonCalculator = new ICBMSoilCarbonCalculator(_climateProvider, n2OEmissionFactorCalculator);
            var ipccSoilCarbonCalculator = new IPCCTier2SoilCarbonCalculator(_climateProvider, n2OEmissionFactorCalculator);
            var fieldResultsService = new FieldResultsService(iCbmSoilCarbonCalculator, ipccSoilCarbonCalculator, n2OEmissionFactorCalculator, _initializationService);
            var handler = new ExportedFarmsHandler(fieldResultsService, _climateProvider, new Storage());

            var farmsDirectory = Path.Combine(Path.GetTempPath(), "holos-input-files-baseline", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(farmsDirectory);

            try
            {
                handler.CreateInputFilesForFarm(farmsDirectory, farm, null);

                var snapshot = new StringBuilder();
                var files = Directory.GetFiles(farmsDirectory, "*", SearchOption.AllDirectories)
                    .Select(x => new { FullPath = x, RelativePath = x.Substring(farmsDirectory.Length + 1).Replace('\\', '/') })
                    .OrderBy(x => x.RelativePath, StringComparer.Ordinal);

                foreach (var file in files)
                {
                    snapshot.AppendLine($"===== {file.RelativePath} =====");
                    snapshot.AppendLine(File.ReadAllText(file.FullPath).TrimEnd('\r', '\n'));
                }

                return snapshot.ToString();
            }
            finally
            {
                Directory.Delete(farmsDirectory, true);
            }
        }

        private string BuildAnimalTypesSnapshot()
        {
            var cases = new List<Tuple<AnimalConverterBase, string, string>>()
            {
                Tuple.Create<AnimalConverterBase, string, string>(new BeefConverter(), "CowCalfComponent", "Beef"),
                Tuple.Create<AnimalConverterBase, string, string>(new DairyConverter(), "DairyComponent", "Dairy"),
                Tuple.Create<AnimalConverterBase, string, string>(new SwineConverter(), "FarrowToFinishComponent", "Swine"),
                Tuple.Create<AnimalConverterBase, string, string>(new SheepConverter(), "EwesAndLambsComponent", "Ewe"),
                Tuple.Create<AnimalConverterBase, string, string>(new PoultryConverter(), "PoultryDucksComponent", "Duck"),
                Tuple.Create<AnimalConverterBase, string, string>(new OtherLiveStockConverter(), "BisonComponent", "Bison"),
            };

            var snapshot = new StringBuilder();
            foreach (var item in cases)
            {
                var component = BuildAnimalComponent(item.Item2, item.Item3);

                snapshot.AppendLine($"===== {item.Item1.GetType().Name} / {item.Item2} =====");
                snapshot.AppendLine(item.Item1.SetTemplateCSVFileBasedOnExportedFarm(path: null, component: component, writeToPath: false).TrimEnd('\r', '\n'));
            }

            return snapshot.ToString();
        }

        /// <summary>
        /// Builds a component with two groups of two management periods each. Every numeric input of a management period,
        /// its diet, its housing and its manure handling gets a value no other input has.
        /// </summary>
        private static AnimalComponentBase BuildAnimalComponent(string componentTypeName, string animalTypeNameContains)
        {
            var componentType = typeof(AnimalComponentBase).Assembly.GetTypes().Single(x => x.Name == componentTypeName);
            var component = (AnimalComponentBase)Activator.CreateInstance(componentType);
            component.Name = "Test " + componentTypeName;

            var animalType = Enum.GetValues(typeof(AnimalType)).Cast<AnimalType>()
                .First(x => x.ToString().IndexOf(animalTypeNameContains, StringComparison.OrdinalIgnoreCase) >= 0);

            var nextValue = 1;
            for (var groupNumber = 1; groupNumber <= 2; groupNumber++)
            {
                var group = new AnimalGroup()
                {
                    Name = "Group " + groupNumber,
                    GroupType = animalType,
                    GroupPairingNumber = groupNumber,
                };

                for (var periodNumber = 1; periodNumber <= 2; periodNumber++)
                {
                    var managementPeriod = new ManagementPeriod();
                    if (managementPeriod.SelectedDiet == null)
                    {
                        managementPeriod.SelectedDiet = new Diet();
                    }

                    if (managementPeriod.HousingDetails == null)
                    {
                        managementPeriod.HousingDetails = new HousingDetails();
                    }

                    if (managementPeriod.ManureDetails == null)
                    {
                        managementPeriod.ManureDetails = new ManureDetails();
                    }

                    nextValue = SetDistinctNumbers(managementPeriod, nextValue);
                    nextValue = SetDistinctNumbers(managementPeriod.SelectedDiet, nextValue);
                    nextValue = SetDistinctNumbers(managementPeriod.HousingDetails, nextValue);
                    nextValue = SetDistinctNumbers(managementPeriod.ManureDetails, nextValue);

                    managementPeriod.Name = "Period " + periodNumber;
                    managementPeriod.SelectedDiet.Name = "Diet " + periodNumber;
                    managementPeriod.AnimalType = animalType;
                    managementPeriod.Start = new DateTime(2020, periodNumber * 3, 1);
                    managementPeriod.End = new DateTime(2020, periodNumber * 3 + 2, 15);

                    group.ManagementPeriods.Add(managementPeriod);
                }

                component.Groups.Add(group);
            }

            return component;
        }

        /// <summary>
        /// Gives every writable number of an object its own value, in the order of the property names.
        /// </summary>
        private static int SetDistinctNumbers(object target, int nextValue)
        {
            var properties = target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(x => x.CanRead && x.CanWrite && x.GetSetMethod() != null && x.GetIndexParameters().Length == 0)
                .OrderBy(x => x.Name, StringComparer.Ordinal);

            foreach (var property in properties)
            {
                try
                {
                    if (property.PropertyType == typeof(double))
                    {
                        property.SetValue(target, nextValue + 0.25);
                        nextValue++;
                    }
                    else if (property.PropertyType == typeof(int))
                    {
                        property.SetValue(target, nextValue);
                        nextValue++;
                    }
                }
                catch (TargetInvocationException)
                {
                    // A property that refuses the value keeps its default
                    nextValue++;
                }
            }

            return nextValue;
        }

        private static string GetBaselineFilePath(string fileName, [CallerFilePath] string thisFile = "")
        {
            return Path.Combine(Path.GetDirectoryName(thisFile), "Baselines", fileName);
        }

        private static string GetFixtureFarmFilePath(string fileName, [CallerFilePath] string thisFile = "")
        {
            var repositoryDirectory = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile), "..", ".."));

            return Path.Combine(repositoryDirectory, "H.Core.Test", "Services", "Animals", "Baselines", fileName);
        }

        #endregion
    }
}
