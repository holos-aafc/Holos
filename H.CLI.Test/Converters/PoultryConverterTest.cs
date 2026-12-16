using H.CLI.TemporaryComponentStorage;
using H.Core.Services.InputFiles;
using H.Core.Enumerations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using H.CLI.Converters;
using H.CLI.FileAndDirectoryAccessors;
using H.CLI.Interfaces;
using H.CLI.UserInput;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.Animals.Poultry;
using H.Core.Models.Animals.Poultry.Chicken;

namespace H.CLI.Test.Converters
{
    [TestClass]
    public class PoultryConverterTest
    {
        private DirectoryHandler directoryHandler = new DirectoryHandler();
        private ComponentConverterHandler componentConverterHandler = new ComponentConverterHandler();

        [TestInitialize]
        public void Initialize()
        {
            CLILanguageConstants.SetCulture(CultureInfo.CreateSpecificCulture("en-CA"));
        }

        [TestMethod]
        public void PoultryConverter_ExpectPoultryComponentsInFarm()
        {
            var allPoultryTemporaryInputs = new List<List<IComponentTemporaryInput>>();
            var tempPoultryRow1 = new PoultryTemporaryInput()
            {
                Name = "Poultry1",
                GroupName = "LDG1",
                GroupType = AnimalType.LayersDryPoultry,
                ComponentType = typeof(ChickenEggProductionComponent),
                NumberOfAnimals = 60,
                ManagementPeriodStartDate = Convert.ToDateTime("04/25/1996"),
                ManagementPeriodDays = 60,
                N2ODirectEmissionFactor = 10,
                VolatilizationFraction = 10,
                YearlyManureMethaneRate = 10,
                YearlyEntericMethaneRate = 10,
                YearlyNitrogenExcretionRate = 10,
            };

            var tempPoultryRow2 = new PoultryTemporaryInput()
            {
                Name = "Poultry1",
                GroupName = "LDG1",
                GroupType = AnimalType.LayersDryPoultry,
                ComponentType = typeof(ChickenEggProductionComponent),
                NumberOfAnimals = 60,
                ManagementPeriodStartDate = Convert.ToDateTime("04/25/1996"),
                ManagementPeriodDays = 60,
                N2ODirectEmissionFactor = 10,
                VolatilizationFraction = 10,
                YearlyManureMethaneRate = 10,
                YearlyEntericMethaneRate = 10,
                YearlyNitrogenExcretionRate = 10,
            };

            var tempPoultryRow3 = new PoultryTemporaryInput()
            {
                Name = "Poultry1",
                GroupName = "LDG2",
                GroupType = AnimalType.LayersDryPoultry,
                ComponentType = typeof(ChickenEggProductionComponent),
                NumberOfAnimals = 60,
                ManagementPeriodStartDate = Convert.ToDateTime("04/25/1996"),
                ManagementPeriodDays = 60,
                N2ODirectEmissionFactor = 10,
                VolatilizationFraction = 10,
                YearlyManureMethaneRate = 10,
                YearlyEntericMethaneRate = 10,
                YearlyNitrogenExcretionRate = 10,
            };

            var poultryList = new List<IComponentTemporaryInput>()
            {
                tempPoultryRow1,
                tempPoultryRow2,
                tempPoultryRow3
            };

            allPoultryTemporaryInputs.Add(poultryList);
            var farm = new Farm();
            var poultryListGuidSet = componentConverterHandler.SetComponentListGuid(allPoultryTemporaryInputs);
            var poultryComponents = componentConverterHandler.StartComponentConversion("Poultry", farm, allPoultryTemporaryInputs);
            var castedPoultryComponents = poultryComponents.Cast<ChickenEggProductionComponent>().ToList();

            //Poultry
            Assert.AreEqual(castedPoultryComponents[0].Name, "Poultry1");

            //Poultry Groups - There are only two distinct groups, group 1 should have 2 management periods
            Assert.AreEqual(castedPoultryComponents[0].Groups.Count(), 2);

           //Group 1
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].Name, "LDG1");
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].GroupType, AnimalType.LayersDryPoultry);
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods.Count(), 2);

            //Group 1, Management Period 1
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods[0].NumberOfAnimals, 60);
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods[0].Start, new DateTime(1996, 4, 25));
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods[0].NumberOfDays, 60);

            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods[0].ManureDetails.YearlyEntericMethaneRate, 10);
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods[0].ManureDetails.YearlyManureMethaneRate, 10);
            Assert.AreEqual(castedPoultryComponents[0].Groups[0].ManagementPeriods[0].ManureDetails.NitrogenExretionRate, 10);


        }

        /// <summary>
        /// A turkey group's daily manure methane rate is written to the CLI file and read back. A file without the column,
        /// such as one exported by an earlier version, gives turkeys the default rate, and a file read after it keeps its own.
        /// </summary>
        [TestMethod]
        public void TheTurkeyManureMethaneRateIsWrittenAndReadBackAndDefaultsWhenTheColumnIsMissing()
        {
            CLILanguageConstants.SetCulture(CultureInfo.CreateSpecificCulture("en-CA"));
            CLIUnitsOfMeasurementConstants.measurementSystem = MeasurementSystemType.Metric;

            var managementPeriod = new ManagementPeriod
            {
                Name = "Growing",
                AnimalType = AnimalType.TurkeyHen,
                Start = new DateTime(2024, 1, 1),
                End = new DateTime(2024, 3, 31),
                NumberOfAnimals = 100,
            };
            managementPeriod.ManureDetails.DailyManureMethaneEmissionRate = 0.0005;
            var animalGroup = new AnimalGroup { Name = "Hens", GroupType = AnimalType.TurkeyHen };
            animalGroup.ManagementPeriods.Add(managementPeriod);
            var component = new PoultryTurkeysComponent { Name = "Turkeys" };
            component.Groups.Add(animalGroup);

            var directory = Path.Combine("H.CLI.TestFiles", "TestTurkeyManureMethaneRate");
            Directory.CreateDirectory(directory);
            new PoultryConverter().SetTemplateCSVFileBasedOnExportedFarm(directory, component);
            var withTheColumn = Path.Combine(directory, "Turkeys.csv");

            // The same file without the column
            var rateColumn = new PoultryKeys().Keys.Keys.ToList().IndexOf(H.Core.Properties.Resources.Key_DailyManureMethaneEmissionRate);
            var withoutTheColumn = Path.Combine(directory, "TurkeysWithoutTheRate.csv");
            File.WriteAllLines(withoutTheColumn, File.ReadAllLines(withTheColumn)
                .Where(line => string.IsNullOrWhiteSpace(line) == false)
                .Select(line => string.Join(CLILanguageConstants.Delimiter, line.Split(new[] { CLILanguageConstants.Delimiter }, StringSplitOptions.None).Where((value, column) => column != rateColumn))));

            var parser = new Parser.Parser
            {
                ComponentKey = new PoultryKeys(),
                ComponentTemporaryInput = new PoultryTemporaryInput(),
            };
            var results = parser.Parse(new[] { withoutTheColumn, withTheColumn });

            var fromTheFileWithoutTheColumn = (PoultryTemporaryInput)results[0].Single();
            var fromTheFileWithTheColumn = (PoultryTemporaryInput)results[1].Single();
            Assert.AreEqual(0.00036, fromTheFileWithoutTheColumn.DailyManureMethaneEmissionRate, 1e-9, "the default turkey rate");
            Assert.AreEqual(0.0005, fromTheFileWithTheColumn.DailyManureMethaneEmissionRate, 1e-9, "the rate written to the file");
        }
    }
}
