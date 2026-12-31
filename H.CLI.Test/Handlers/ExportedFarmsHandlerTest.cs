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
using H.Core.Models.LandManagement.Fields;
using H.Core.Providers.Feed;
using H.Core.Services.InputFiles;
using H.Core.Services.LandManagement;
using H.Core.Test;
using H.Infrastructure;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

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

        /// <summary>
        /// The tables of a farm's inputs: the settings, the fields, and one table for each type of animal, each holding
        /// every component of that type.
        /// </summary>
        [TestMethod]
        public void Baseline_Farm1_ExportedInputs_English()
        {
            this.RunBaseline("Farm1.en-CA.exported-inputs.baseline.txt", "en-CA", () => this.BuildInputTablesSnapshot("Farm1.json"));
        }

        [TestMethod]
        public void Baseline_Farm1_ExportedInputs_French()
        {
            this.RunBaseline("Farm1.fr-CA.exported-inputs.baseline.txt", "fr-CA", () => this.BuildInputTablesSnapshot("Farm1.json"));
        }

        [TestMethod]
        public void Baseline_Farm2_ExportedInputs_English()
        {
            this.RunBaseline("Farm2.en-CA.exported-inputs.baseline.txt", "en-CA", () => this.BuildInputTablesSnapshot("Farm2.json"));
        }

        [TestMethod]
        public void Baseline_Farm2_ExportedInputs_French()
        {
            this.RunBaseline("Farm2.fr-CA.exported-inputs.baseline.txt", "fr-CA", () => this.BuildInputTablesSnapshot("Farm2.json"));
        }

        [TestMethod]
        public void Baseline_Farm3_ExportedInputs_English()
        {
            this.RunBaseline("Farm3.en-CA.exported-inputs.baseline.txt", "en-CA", () => this.BuildInputTablesSnapshot("Farm3.json"));
        }

        [TestMethod]
        public void Baseline_Farm3_ExportedInputs_French()
        {
            this.RunBaseline("Farm3.fr-CA.exported-inputs.baseline.txt", "fr-CA", () => this.BuildInputTablesSnapshot("Farm3.json"));
        }

        /// <summary>
        /// The table of a type of component starts with the columns of a component's input file, and has a row for each
        /// line of each component's file that starts with the same values. The settings table holds the settings of the
        /// CLI's settings file.
        /// </summary>
        [TestMethod]
        public void ExportedInputs_Farm3_HoldTheValuesOfEachComponentsInputFile_English()
        {
            this.RunInCulture("en-CA", () => this.AssertInputTablesMatchComponentInputFiles("Farm3.json"));
        }

        [TestMethod]
        public void ExportedInputs_Farm3_HoldTheValuesOfEachComponentsInputFile_French()
        {
            this.RunInCulture("fr-CA", () => this.AssertInputTablesMatchComponentInputFiles("Farm3.json"));
        }

        [TestMethod]
        public void ExportedInputs_Farm2_HoldTheValuesOfEachComponentsInputFile_English()
        {
            this.RunInCulture("en-CA", () => this.AssertInputTablesMatchComponentInputFiles("Farm2.json"));
        }

        /// <summary>
        /// A farm in multi-year mode that does not hold the view items of its fields' years gets them while its tables
        /// are built only
        /// </summary>
        [TestMethod]
        public void ExportedInputs_FarmWithoutYearlyViewItems_HoldTheYearsAndLeaveTheFarmWithoutThem()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                farm.StageStates.RemoveAll(x => x is FieldSystemDetailsStageState);

                var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                var fieldsTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Fields);

                Assert.IsTrue(fieldsTable.Rows.Count > farm.FieldSystemComponents.Count(), $"The fields table has {fieldsTable.Rows.Count} rows");
                Assert.IsFalse(farm.StageStates.OfType<FieldSystemDetailsStageState>().Any());
            });
        }

        /// <summary>
        /// A farm that holds the view items of its fields' years keeps them
        /// </summary>
        [TestMethod]
        public void ExportedInputs_FarmWithYearlyViewItems_KeepsThem()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                var stageState = farm.StageStates.OfType<FieldSystemDetailsStageState>().Single();
                var viewItemsBefore = stageState.DetailsScreenViewCropViewItems.ToList();

                Assert.IsTrue(viewItemsBefore.Any());

                new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                Assert.AreSame(stageState, farm.StageStates.OfType<FieldSystemDetailsStageState>().Single());
                CollectionAssert.AreEqual(viewItemsBefore, stageState.DetailsScreenViewCropViewItems.ToList());
            });
        }

        /// <summary>
        /// Numbers, true or false values and dates are held as themselves, not as text, whatever the language
        /// </summary>
        [TestMethod]
        public void ExportedInputs_HoldNumbersAndDatesAsThemselves_French()
        {
            this.RunInCulture("fr-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();

                var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                var beefTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Beef);
                var beefRow = beefTable.Rows.First();
                Assert.IsInstanceOfType(GetValue(beefTable, beefRow, H.Core.Properties.Resources.Key_StartWeight), typeof(double));
                Assert.IsInstanceOfType(GetValue(beefTable, beefRow, H.Core.Properties.Resources.Key_ManagementPeriodStartDate), typeof(DateTime));
                Assert.IsInstanceOfType(GetValue(beefTable, beefRow, H.Core.Properties.Resources.Key_NumberOfAnimals), typeof(int));
                Assert.IsInstanceOfType(GetValue(beefTable, beefRow, H.Core.Properties.Resources.Key_Name), typeof(string));

                var fieldsTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Fields);
                var fieldRow = fieldsTable.Rows.First();
                Assert.IsInstanceOfType(GetValue(fieldsTable, fieldRow, H.Core.Properties.Resources.Key_Area), typeof(double));
                Assert.IsInstanceOfType(GetValue(fieldsTable, fieldRow, H.Core.Properties.Resources.Key_IsIrrigated), typeof(string));

                var settingsTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_FarmSettings);
                var latitudeRow = settingsTable.Rows.Single(x => (string)x[1] == H.Core.Properties.Resources.Settings_Latitude);
                Assert.AreEqual(farm.Latitude, (double)latitudeRow[2], 1e-9);
            });
        }

        /// <summary>
        /// Every entry made on a field is listed, where a field's input file holds one fertilizer application and one
        /// manure application for a year
        /// </summary>
        [TestMethod]
        public void ExportedInputs_ListEveryEntryMadeOnAField()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                var fields = farm.FieldSystemComponents.ToList();
                var field = fields[0];
                var otherField = fields[1];
                var crop = field.CropViewItems.First();

                crop.FertilizerApplicationViewItems.Clear();
                crop.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem() { AmountOfBlendedProductApplied = 100, AmountOfNitrogenApplied = 46 });
                crop.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem() { AmountOfBlendedProductApplied = 50, AmountOfNitrogenApplied = 17 });
                crop.HarvestViewItems.Add(new HarvestViewItem() { Start = new DateTime(crop.Year, 8, 3), TotalNumberOfBalesHarvested = 120, BaleWeight = 500 });
                crop.HayImportViewItems.Add(new HayImportViewItem() { Date = new DateTime(crop.Year, 1, 15), NumberOfBales = 30, BaleWeight = 450, FieldSourceGuid = otherField.Guid });

                var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                var fertilizerTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_FertilizerApplications);
                Assert.AreEqual(2, fertilizerTable.Rows.Count);
                foreach (var row in fertilizerTable.Rows)
                {
                    Assert.AreEqual(field.Name, GetValue(fertilizerTable, row, H.Core.Properties.Resources.InputColumn_Field));
                    Assert.AreEqual(crop.Year, GetValue(fertilizerTable, row, H.Core.Properties.Resources.InputColumn_Year));
                    Assert.AreEqual(crop.CropType.ToString(), GetValue(fertilizerTable, row, H.Core.Properties.Resources.InputColumn_Crop));
                }

                CollectionAssert.AreEqual(new object[] { 100d, 50d }, fertilizerTable.Rows.Select(x => GetValue(fertilizerTable, x, H.Core.Properties.Resources.InputColumn_AmountOfBlendedProductApplied)).ToArray());
                CollectionAssert.AreEqual(new object[] { 46d, 17d }, fertilizerTable.Rows.Select(x => GetValue(fertilizerTable, x, H.Core.Properties.Resources.InputColumn_NitrogenApplied)).ToArray());

                var harvestTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_HayHarvests);
                var harvestRow = harvestTable.Rows.Single();
                Assert.AreEqual(new DateTime(crop.Year, 8, 3), GetValue(harvestTable, harvestRow, H.Core.Properties.Resources.InputColumn_Date));
                Assert.AreEqual(120, GetValue(harvestTable, harvestRow, H.Core.Properties.Resources.InputColumn_NumberOfBales));
                Assert.AreEqual(500d, GetValue(harvestTable, harvestRow, H.Core.Properties.Resources.InputColumn_BaleWeight));

                var hayImportTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_HayImports);
                var hayImportRow = hayImportTable.Rows.Single();
                Assert.AreEqual(field.Name, GetValue(hayImportTable, hayImportRow, H.Core.Properties.Resources.InputColumn_Field));
                Assert.AreEqual(otherField.Name, GetValue(hayImportTable, hayImportRow, H.Core.Properties.Resources.InputColumn_SourceField));
                Assert.AreEqual(30, GetValue(hayImportTable, hayImportRow, H.Core.Properties.Resources.InputColumn_NumberOfBales));

                // The fixture farm has four manure applications
                Assert.AreEqual(4, tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_ManureApplications).Rows.Count);
            });
        }

        [TestMethod]
        public void ExportedInputs_ListTheEntriesOfACoverCrop()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                var field = farm.FieldSystemComponents.First();
                var coverCrop = new CropViewItem() { Year = field.CropViewItems.First().Year, CropType = CropType.Oats };
                coverCrop.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem() { AmountOfBlendedProductApplied = 25 });
                field.CoverCrops.Add(coverCrop);

                var table = new FieldEntryTablesBuilder().Build(farm).Single(x => x.Name == H.Core.Properties.Resources.InputTableName_FertilizerApplications);

                var row = table.Rows.Single(x => (string)GetValue(table, x, H.Core.Properties.Resources.InputColumn_Crop) == CropType.Oats.ToString());
                Assert.AreEqual(25d, GetValue(table, row, H.Core.Properties.Resources.InputColumn_AmountOfBlendedProductApplied));
            });
        }

        /// <summary>
        /// A table is built only for a kind of entry the farm has
        /// </summary>
        [TestMethod]
        public void ExportedInputs_HaveNoTableForAKindOfEntryTheFarmDoesNotHave()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm1.json")).Single();

                var tableNames = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm).Select(x => x.Name).ToList();

                CollectionAssert.Contains(tableNames, H.Core.Properties.Resources.InputTableName_ManureApplications);
                CollectionAssert.DoesNotContain(tableNames, H.Core.Properties.Resources.InputTableName_FertilizerApplications);
                CollectionAssert.DoesNotContain(tableNames, H.Core.Properties.Resources.InputTableName_HayHarvests);
                CollectionAssert.DoesNotContain(tableNames, H.Core.Properties.Resources.InputTableName_HayImports);
            });
        }

        /// <summary>
        /// An animal component without a group, and a field without a crop, have nothing to list
        /// </summary>
        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ExportedInputs_HaveNoTableForComponentsWithoutRows(bool enableCarbonModelling)
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Farm() { EnableCarbonModelling = enableCarbonModelling };
                farm.Components.Add(new FieldSystemComponent() { Name = "Field without a crop" });
                farm.Components.Add(new H.Core.Models.Animals.Beef.CowCalfComponent() { Name = "Herd without a group" });

                var tableNames = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm).Select(x => x.Name).ToList();

                CollectionAssert.AreEqual(new[] { H.Core.Properties.Resources.InputTableName_FarmSettings }, tableNames);
            });
        }

        /// <summary>
        /// Each crop of a field holds every period animals graze the field. A period is listed with the crop of its year,
        /// with the utilization entered on that crop.
        /// </summary>
        [TestMethod]
        public void GrazingPeriods_AreListedWithTheCropOfTheirYear()
        {
            this.RunInCulture("en-CA", () =>
            {
                var groupGuid = Guid.NewGuid();
                var firstPeriodGuid = Guid.NewGuid();
                var secondPeriodGuid = Guid.NewGuid();

                var field = new FieldSystemComponent() { Name = "Pasture" };
                foreach (var year in new[] { 2024, 2025 })
                {
                    var crop = new CropViewItem() { Year = year, CropType = CropType.TameGrass };
                    crop.GrazingViewItems.Add(new GrazingViewItem() { AnimalGroupGuid = groupGuid, ManagementPeriodGuid = firstPeriodGuid, ManagementPeriodName = "Summer 2024", Start = new DateTime(2024, 6, 1), End = new DateTime(2024, 9, 30), Utilization = year == 2024 ? 40 : 99 });
                    crop.GrazingViewItems.Add(new GrazingViewItem() { AnimalGroupGuid = groupGuid, ManagementPeriodGuid = secondPeriodGuid, ManagementPeriodName = "Summer 2025", Start = new DateTime(2025, 6, 1), End = new DateTime(2025, 9, 30), Utilization = year == 2025 ? 55 : 99 });
                    field.CropViewItems.Add(crop);
                }

                var farm = new Farm();
                farm.Components.Add(field);

                var table = new FieldEntryTablesBuilder().Build(farm).Single();

                Assert.AreEqual(H.Core.Properties.Resources.InputTableName_GrazingPeriods, table.Name);
                Assert.AreEqual(2, table.Rows.Count);
                Assert.AreEqual(2024, GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Year));
                Assert.AreEqual("Summer 2024", GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_ManagementPeriod));
                Assert.AreEqual(40d, GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Utilization));
                Assert.AreEqual(2025, GetValue(table, table.Rows[1], H.Core.Properties.Resources.InputColumn_Year));
                Assert.AreEqual("Summer 2025", GetValue(table, table.Rows[1], H.Core.Properties.Resources.InputColumn_ManagementPeriod));
                Assert.AreEqual(55d, GetValue(table, table.Rows[1], H.Core.Properties.Resources.InputColumn_Utilization));
            });
        }

        /// <summary>
        /// A period that runs into the next year is calculated with the year it starts in, and is listed with that year only.
        /// </summary>
        [TestMethod]
        public void GrazingPeriods_RunningIntoTheNextYear_AreListedWithTheYearTheyStartIn()
        {
            this.RunInCulture("en-CA", () =>
            {
                var groupGuid = Guid.NewGuid();
                var periodGuid = Guid.NewGuid();

                var field = new FieldSystemComponent() { Name = "Pasture" };
                foreach (var year in new[] { 2024, 2025 })
                {
                    var crop = new CropViewItem() { Year = year, CropType = CropType.TameGrass };
                    crop.GrazingViewItems.Add(new GrazingViewItem() { AnimalGroupGuid = groupGuid, ManagementPeriodGuid = periodGuid, ManagementPeriodName = "Winter", Start = new DateTime(2024, 11, 1), End = new DateTime(2025, 2, 28), Utilization = year == 2024 ? 45 : 99 });
                    field.CropViewItems.Add(crop);
                }

                var farm = new Farm();
                farm.Components.Add(field);

                var table = new FieldEntryTablesBuilder().Build(farm).Single();

                Assert.AreEqual(1, table.Rows.Count);
                Assert.AreEqual(2024, GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Year));
                Assert.AreEqual(45d, GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Utilization));
                Assert.AreEqual(new DateTime(2025, 2, 28), GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_EndDate));
            });
        }

        [TestMethod]
        public void GrazingPeriods_OutsideTheYearsOfTheCrops_AreListedOnce()
        {
            this.RunInCulture("en-CA", () =>
            {
                var groupGuid = Guid.NewGuid();
                var periodGuid = Guid.NewGuid();

                var field = new FieldSystemComponent() { Name = "Pasture" };
                foreach (var year in new[] { 2024, 2025 })
                {
                    var crop = new CropViewItem() { Year = year, CropType = CropType.TameGrass };
                    crop.GrazingViewItems.Add(new GrazingViewItem() { AnimalGroupGuid = groupGuid, ManagementPeriodGuid = periodGuid, ManagementPeriodName = "Summer 2030", Start = new DateTime(2030, 6, 1), End = new DateTime(2030, 9, 30), Utilization = 35 });
                    field.CropViewItems.Add(crop);
                }

                var farm = new Farm();
                farm.Components.Add(field);

                var table = new FieldEntryTablesBuilder().Build(farm).Single();

                Assert.AreEqual(1, table.Rows.Count);
                Assert.AreEqual(2024, GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Year));
                Assert.AreEqual(new DateTime(2030, 6, 1), GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_StartDate));
            });
        }

        /// <summary>
        /// A main crop and a cover crop of the same year can both hold an entry for a period. The period is listed once,
        /// with the entry of the main crop.
        /// </summary>
        [TestMethod]
        public void GrazingPeriods_HeldByTheMainCropAndTheCoverCropOfAYear_AreListedOnce()
        {
            this.RunInCulture("en-CA", () =>
            {
                var groupGuid = Guid.NewGuid();
                var periodGuid = Guid.NewGuid();

                var mainCrop = new CropViewItem() { Year = 2024, CropType = CropType.TameGrass };
                mainCrop.GrazingViewItems.Add(new GrazingViewItem() { AnimalGroupGuid = groupGuid, ManagementPeriodGuid = periodGuid, ManagementPeriodName = "Summer 2024", Start = new DateTime(2024, 6, 1), End = new DateTime(2024, 9, 30), Utilization = 40 });

                var coverCrop = new CropViewItem() { Year = 2024, CropType = CropType.Oats };
                coverCrop.GrazingViewItems.Add(new GrazingViewItem() { AnimalGroupGuid = groupGuid, ManagementPeriodGuid = periodGuid, ManagementPeriodName = "Summer 2024", Start = new DateTime(2024, 6, 1), End = new DateTime(2024, 9, 30), Utilization = 99 });

                var field = new FieldSystemComponent() { Name = "Pasture" };
                field.CropViewItems.Add(mainCrop);
                field.CoverCrops.Add(coverCrop);

                var farm = new Farm();
                farm.Components.Add(field);

                var table = new FieldEntryTablesBuilder().Build(farm).Single();

                Assert.AreEqual(1, table.Rows.Count);
                Assert.AreEqual(CropType.TameGrass.ToString(), GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Crop));
                Assert.AreEqual(40d, GetValue(table, table.Rows[0], H.Core.Properties.Resources.InputColumn_Utilization));
            });
        }

        /// <summary>
        /// A field of a farm in single year mode has a row for its crop, and a row for a cover crop entered for that year
        /// </summary>
        [TestMethod]
        public void ExportedInputs_SingleYearMode_ListTheCoverCropOfTheYear()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                farm.EnableCarbonModelling = false;

                var fields = farm.FieldSystemComponents.ToList();
                foreach (var fieldSystemComponent in fields)
                {
                    fieldSystemComponent.CoverCrops.Clear();
                }

                var field = fields[0];
                var otherField = fields[1];
                var year = field.GetSingleYearViewItem().Year;

                field.CoverCrops.Add(new CropViewItem() { Year = year, CropType = CropType.Oats });

                // A cover crop of another year, and a year without a cover crop, have no row
                field.CoverCrops.Add(new CropViewItem() { Year = year - 1, CropType = CropType.Oats });
                otherField.CoverCrops.Add(new CropViewItem() { Year = otherField.GetSingleYearViewItem().Year, CropType = CropType.None });

                var table = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm).Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Fields);

                var rowsOfField = table.Rows.Where(x => (string)GetValue(table, x, H.Core.Properties.Resources.Key_Name) == field.Name).ToList();
                CollectionAssert.AreEqual(new object[] { false, true }, rowsOfField.Select(x => GetValue(table, x, H.Core.Properties.Resources.InputColumn_IsCoverCrop)).ToArray());
                CollectionAssert.AreEqual(new[] { year, year }, rowsOfField.Select(x => Convert.ToInt32(GetValue(table, x, H.Core.Properties.Resources.Key_CropYear))).ToArray());

                Assert.AreEqual(1, table.Rows.Count(x => (string)GetValue(table, x, H.Core.Properties.Resources.Key_Name) == otherField.Name));
                Assert.AreEqual(fields.Count + 1, table.Rows.Count);
            });
        }

        /// <summary>
        /// The rows of a field are the years of the field itself, whatever historical and projected components its
        /// timeline has
        /// </summary>
        [TestMethod]
        public void ExportedInputs_LeaveOutTheHistoricalAndProjectedComponentsOfATimeline()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                farm.StageStates.RemoveAll(x => x is FieldSystemDetailsStageState);

                var field = farm.FieldSystemComponents.First();
                var builder = new FarmInputTablesBuilder(this.BuildFieldResultsService());

                Func<List<int>> getYearsOfField = () =>
                {
                    var table = builder.Build(farm).Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Fields);

                    return table.Rows
                        .Where(x => (string)GetValue(table, x, H.Core.Properties.Resources.Key_Name) == field.Name)
                        .Select(x => Convert.ToInt32(GetValue(table, x, H.Core.Properties.Resources.Key_CropYear)))
                        .ToList();
                };

                var yearsWithoutATimeline = getYearsOfField();
                Assert.IsTrue(yearsWithoutATimeline.Any());

                var fieldComponentHelper = new H.Core.Services.FieldComponentHelper();

                var historicalComponent = fieldComponentHelper.Replicate(field);
                historicalComponent.TimePeriodCategory = TimePeriodCategory.Past;
                historicalComponent.CurrentPeriodComponentGuid = field.Guid;
                historicalComponent.StartYear = field.StartYear - 3;
                historicalComponent.EndYear = field.StartYear - 1;
                field.HistoricalComponents.Add(historicalComponent);

                var projectedComponent = fieldComponentHelper.Replicate(field);
                projectedComponent.TimePeriodCategory = TimePeriodCategory.Future;
                projectedComponent.CurrentPeriodComponentGuid = field.Guid;
                projectedComponent.StartYear = field.EndYear + 1;
                projectedComponent.EndYear = field.EndYear + 3;
                field.ProjectedComponents.Add(projectedComponent);

                CollectionAssert.AreEqual(yearsWithoutATimeline, getYearsOfField());
            });
        }

        /// <summary>
        /// A whole number of any type is held as a number
        /// </summary>
        [TestMethod]
        public void InputCells_HoldUnsignedWholeNumbersAsNumbers()
        {
            foreach (var value in new object[] { (ushort)3, (uint)4, (ulong)5, (sbyte)-6 })
            {
                var cell = InputCell.From(value);

                Assert.AreEqual(value, cell.Value);
                Assert.AreEqual(value.GetType(), cell.Value.GetType());
            }
        }

        /// <summary>
        /// A farm that does not hold the view items of its fields' years is left without them when they cannot all be
        /// built
        /// </summary>
        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ExportedInputs_WhenTheYearlyViewItemsCannotBeBuilt_LeaveTheFarmWithoutThem(bool farmHasAStageState)
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                farm.StageStates.RemoveAll(x => x is FieldSystemDetailsStageState);
                if (farmHasAStageState)
                {
                    farm.StageStates.Add(new FieldSystemDetailsStageState());
                }

                // Builds the view item of one year, then fails
                var fieldResultsService = this.BuildFieldResultsService();
                var failingFieldResultsService = new Mock<IFieldResultsService>();
                failingFieldResultsService.Setup(x => x.GetStageState(farm)).Returns(() => fieldResultsService.GetStageState(farm));
                failingFieldResultsService.Setup(x => x.InitializeStageState(farm)).Callback(() =>
                {
                    fieldResultsService.GetStageState(farm).DetailsScreenViewCropViewItems.Add(new CropViewItem());

                    throw new InvalidOperationException();
                });

                Assert.ThrowsException<InvalidOperationException>(() => new FarmInputTablesBuilder(failingFieldResultsService.Object).Build(farm));

                var stageStates = farm.StageStates.OfType<FieldSystemDetailsStageState>().ToList();
                Assert.AreEqual(farmHasAStageState ? 1 : 0, stageStates.Count);
                Assert.IsFalse(stageStates.Any(x => x.DetailsScreenViewCropViewItems.Any()));
                Assert.IsFalse(stageStates.Any(x => x.IsInitialized));
            });
        }

        /// <summary>
        /// The nitrogen, carbon and phosphorus of manure are percentages of wet weight. Every animal table names them
        /// with that unit, also where the column is one of the animal's input file.
        /// </summary>
        [DataTestMethod]
        [DataRow("en-CA")]
        [DataRow("fr-CA")]
        public void ExportedInputs_NameTheCompositionOfManureWithItsUnit(string cultureName)
        {
            this.RunInCulture(cultureName, () =>
            {
                var sheepComponent = BuildAnimalComponent("EwesAndLambsComponent", "Ewe");
                var poultryComponent = BuildAnimalComponent("PoultryDucksComponent", "Duck");
                var beefComponent = BuildAnimalComponent("CowCalfComponent", "Beef");

                var farm = new Farm();
                farm.Components.Add(sheepComponent);
                farm.Components.Add(poultryComponent);
                farm.Components.Add(beefComponent);

                var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                var namesWithAUnit = new[]
                {
                    H.Core.Properties.Resources.InputColumn_FractionOfNitrogenInManure,
                    H.Core.Properties.Resources.InputColumn_FractionOfCarbonInManure,
                    H.Core.Properties.Resources.InputColumn_FractionOfPhosphorusInManure,
                };

                var namesOfAnInputFile = new[]
                {
                    H.Core.Properties.Resources.Key_FractionOfNitrogenInManure.Trim(),
                    H.Core.Properties.Resources.Key_FractionOfCarbonInManure.Trim(),
                };

                foreach (var name in namesWithAUnit)
                {
                    StringAssert.EndsWith(name, "(" + H.Core.Properties.Resources.PercentageWetWeight + ")");
                }

                var components = new Dictionary<string, AnimalComponentBase>()
                {
                    { H.Core.Properties.Resources.InputTableName_Sheep, sheepComponent },
                    { H.Core.Properties.Resources.InputTableName_Poultry, poultryComponent },
                    { H.Core.Properties.Resources.InputTableName_Beef, beefComponent },
                };

                foreach (var pair in components)
                {
                    var table = tables.Single(x => x.Name == pair.Key);
                    foreach (var name in namesWithAUnit)
                    {
                        Assert.AreEqual(1, table.ColumnNames.Count(x => x == name), $"{pair.Key}: {name}");
                    }

                    Assert.IsFalse(table.ColumnNames.Intersect(namesOfAnInputFile).Any(), pair.Key);

                    var manureDetails = pair.Value.Groups.First().ManagementPeriods.First().ManureDetails;
                    var row = table.Rows.First();
                    Assert.AreEqual(manureDetails.FractionOfNitrogenInManure, Convert.ToDouble(GetValue(table, row, namesWithAUnit[0])), 1e-9, pair.Key);
                    Assert.AreEqual(manureDetails.FractionOfCarbonInManure, Convert.ToDouble(GetValue(table, row, namesWithAUnit[1])), 1e-9, pair.Key);
                    Assert.AreEqual(manureDetails.FractionOfPhosphorusInManure, Convert.ToDouble(GetValue(table, row, namesWithAUnit[2])), 1e-9, pair.Key);
                }
            });
        }

        /// <summary>
        /// A view item without a tillage factor has the calculated factor in its row, and is itself left without one
        /// </summary>
        [TestMethod]
        public void ExportedInputs_HoldTheTillageFactorOfAViewItemWithoutOne_AndLeaveTheViewItemAsItWas()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                var field = farm.FieldSystemComponents.First();
                var stageState = farm.StageStates.OfType<FieldSystemDetailsStageState>().Single();

                var viewItemsOfField = stageState.DetailsScreenViewCropViewItems.Where(x => x.FieldSystemComponentGuid == field.Guid).ToList();
                var viewItem = viewItemsOfField.First();
                viewItem.TillageFactor = 0;

                var fieldResultsService = this.BuildFieldResultsService();
                var calculatedTillageFactor = fieldResultsService.CalculateTillageFactor(viewItem, farm);
                Assert.IsTrue(calculatedTillageFactor > 0);

                var table = new FarmInputTablesBuilder(fieldResultsService).Build(farm).Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Fields);

                var row = table.Rows.Where(x => (string)GetValue(table, x, H.Core.Properties.Resources.Key_Name) == field.Name).ElementAt(viewItemsOfField.IndexOf(viewItem));
                Assert.AreEqual(calculatedTillageFactor, Convert.ToDouble(GetValue(table, row, H.Core.Properties.Resources.Key_TillageFactor)), 1e-9);
                Assert.AreEqual(0d, viewItem.TillageFactor);
            });
        }

        /// <summary>
        /// The fields table, the animal tables and the settings table hold the inputs an input file does not
        /// </summary>
        [TestMethod]
        public void ExportedInputs_HoldTheInputsAnInputFileDoesNot()
        {
            this.RunInCulture("en-CA", () =>
            {
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath("Farm3.json")).Single();
                farm.Comments = "Checked with the producer";
                var field = farm.FieldSystemComponents.First();

                var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                var settingsTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_FarmSettings);
                Assert.AreEqual(farm.Name, settingsTable.Rows.Single(x => (string)x[1] == H.Core.Properties.Resources.InputSetting_FarmName)[2]);
                Assert.AreEqual("Checked with the producer", settingsTable.Rows.Single(x => (string)x[1] == H.Core.Properties.Resources.InputSetting_Comments)[2]);
                Assert.AreEqual(12, settingsTable.Rows.Count(x => (string)x[0] == H.Core.Properties.Resources.InputSection_BarnTemperatures));
                Assert.AreEqual(12, settingsTable.Rows.Count(x => (string)x[0] == H.Core.Properties.Resources.InputSection_SoilN2OBreakdown));
                Assert.AreEqual(farm.Defaults.DefaultSupplementalFeedingLossPercentage, settingsTable.Rows.Single(x => (string)x[1] == H.Core.Properties.Resources.InputSetting_SupplementalFeedingLoss)[2]);

                // Each setting is in the section it belongs to
                Func<string, object> sectionOf = setting => settingsTable.Rows.Single(x => (string)x[1] == setting.Trim())[0];
                Assert.AreEqual(H.Core.Properties.Resources.InputSection_Farm, sectionOf(H.Core.Properties.Resources.Settings_Latitude));
                Assert.AreEqual(H.Core.Properties.Resources.InputSection_Defaults, sectionOf(H.Core.Properties.Resources.Settings_EmergenceDay));
                Assert.AreEqual("Fodder Corn", sectionOf(H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForFodderCorn));
                Assert.AreEqual(H.Core.Properties.Resources.InputSection_CarbonAndNitrogenModelling, sectionOf(H.Core.Properties.Resources.Settings_DecompositionRateConstantYoungPool));
                Assert.AreEqual(H.Core.Properties.Resources.InputSection_CarbonAndNitrogenModelling, sectionOf(H.Core.Properties.Resources.Settings_CarbonModellingStrategy));
                Assert.AreEqual(H.Core.Properties.Resources.InputSection_CarbonAndNitrogenModelling, sectionOf(H.Core.Properties.Resources.Settings_RunInPeriodYears));
                Assert.AreEqual("ICBM/Climate", sectionOf(H.Core.Properties.Resources.Settings_HumificationCoefficientAboveGround));

                var fieldsTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Fields);
                var fieldRow = fieldsTable.Rows.First(x => (string)GetValue(fieldsTable, x, H.Core.Properties.Resources.Key_Name) == field.Name);
                Assert.AreEqual(field.StartYear, GetValue(fieldsTable, fieldRow, H.Core.Properties.Resources.InputColumn_FieldStartYear));
                Assert.AreEqual(field.EndYear, GetValue(fieldsTable, fieldRow, H.Core.Properties.Resources.InputColumn_FieldEndYear));
                Assert.AreEqual(false, GetValue(fieldsTable, fieldRow, H.Core.Properties.Resources.InputColumn_IsCoverCrop));

                // The steers of the fixture farm are on the pasture of the fourth field in their second period
                var beefTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Beef);
                var periodOnPasture = beefTable.Rows.Single(x => (string)GetValue(beefTable, x, H.Core.Properties.Resources.Key_HousingType) == HousingType.Pasture.ToString());
                Assert.AreEqual("Field #4", GetValue(beefTable, periodOnPasture, H.Core.Properties.Resources.InputColumn_PastureLocationName));
                Assert.IsTrue(beefTable.ColumnNames.Contains(H.Core.Properties.Resources.InputColumn_BeddingType));

                var dairyTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_Dairy);
                var dairyPeriod = farm.DairyComponents.Cast<AnimalComponentBase>().First().Groups.First().ManagementPeriods.First();
                Assert.AreEqual(dairyPeriod.SelectedDiet.Name, GetValue(dairyTable, dairyTable.Rows.First(), H.Core.Properties.Resources.InputColumn_Diet));
            });
        }

        #endregion

        #region Private Methods

        private void RunBaseline(string baselineFileName, string cultureName, Func<string> buildSnapshot)
        {
            string snapshot = null;
            this.RunInCulture(cultureName, () => snapshot = buildSnapshot());

            this.CompareWithBaseline(baselineFileName, snapshot);
        }

        /// <summary>
        /// Runs an action as the CLI runs on a machine set to a language, with metric units
        /// </summary>
        private void RunInCulture(string cultureName, Action action)
        {
            var thread = Thread.CurrentThread;
            var previousCulture = thread.CurrentCulture;
            var previousUiCulture = thread.CurrentUICulture;
            var previousCliCulture = CLILanguageConstants.culture;
            var previousDelimiter = CLILanguageConstants.Delimiter;
            var previousLanguageAddOn = CLILanguageConstants.OutputLanguageAddOn;
            var previousDataSeparator = CLILanguageConstants.DisplayDataSeparator;
            var previousMeasurementSystem = CLIUnitsOfMeasurementConstants.measurementSystem;

            try
            {
                // The CLI takes its language from the culture of the machine it runs on
                var culture = CultureInfo.GetCultureInfo(cultureName);
                thread.CurrentCulture = culture;
                thread.CurrentUICulture = culture;
                CLILanguageConstants.SetCulture(culture);
                CLIUnitsOfMeasurementConstants.measurementSystem = MeasurementSystemType.Metric;

                action();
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
        }

        private void CompareWithBaseline(string baselineFileName, string snapshot)
        {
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
            var handler = new ExportedFarmsHandler(this.BuildFieldResultsService(), _climateProvider, new Storage());

            var farmsDirectory = CreateTemporaryDirectory();
            try
            {
                handler.CreateInputFilesForFarm(farmsDirectory, farm, null);

                return SnapshotDirectory(farmsDirectory);
            }
            finally
            {
                Directory.Delete(farmsDirectory, true);
            }
        }

        /// <summary>
        /// Builds the tables of a fixture farm's inputs and returns them in one string. Text is in quotes, a date is
        /// between # marks, and a number or a true or false value is written bare.
        /// </summary>
        private string BuildInputTablesSnapshot(string fixtureFileName)
        {
            var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath(fixtureFileName)).Single();
            var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

            var snapshot = new StringBuilder();
            foreach (var table in tables)
            {
                snapshot.AppendLine($"===== {table.Name} =====");
                snapshot.AppendLine(string.Join("\t", table.ColumnNames));
                foreach (var row in table.Rows)
                {
                    snapshot.AppendLine(string.Join("\t", row.Select(FormatSnapshotValue)));
                }
            }

            return snapshot.ToString();
        }

        private static string FormatSnapshotValue(object value)
        {
            if (value is string text)
            {
                return "\"" + text + "\"";
            }

            if (value is DateTime date)
            {
                return "#" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "#";
            }

            if (value is bool trueOrFalse)
            {
                return trueOrFalse ? "TRUE" : "FALSE";
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private void AssertInputTablesMatchComponentInputFiles(string fixtureFileName)
        {
            var componentFilesDirectory = CreateTemporaryDirectory();
            try
            {
                // Two copies of the farm, so that neither way of writing it sees what the other did to it
                var farmForComponentFiles = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath(fixtureFileName)).Single();
                var farm = new Storage().GetFarmsFromExportFile(GetFixtureFarmFilePath(fixtureFileName)).Single();

                var handler = new ExportedFarmsHandler(this.BuildFieldResultsService(), _climateProvider, new Storage());
                handler.CreateInputFilesForFarm(componentFilesDirectory, farmForComponentFiles, null);
                var farmDirectory = Directory.GetDirectories(componentFilesDirectory).Single();

                var tables = new FarmInputTablesBuilder(this.BuildFieldResultsService()).Build(farm);

                var types = new List<Tuple<string, string, List<string>>>()
                {
                    Tuple.Create(H.CLI.Properties.Resources.DefaultFieldsInputFolder, H.Core.Properties.Resources.InputTableName_Fields, farm.FieldSystemComponents.Select(x => FileSystemHelper.SanitizeFileName(x.Name)).ToList()),
                    Tuple.Create(H.CLI.Properties.Resources.DefaultBeefInputFolder, H.Core.Properties.Resources.InputTableName_Beef, farm.BeefCattleComponents.Select(x => x.Name).ToList()),
                    Tuple.Create(H.CLI.Properties.Resources.DefaultDairyInputFolder, H.Core.Properties.Resources.InputTableName_Dairy, farm.DairyComponents.Select(x => x.Name).ToList()),
                    Tuple.Create(H.CLI.Properties.Resources.DefaultSwineInputFolder, H.Core.Properties.Resources.InputTableName_Swine, farm.SwineComponents.Select(x => x.Name).ToList()),
                    Tuple.Create(H.CLI.Properties.Resources.DefaultSheepInputFolder, H.Core.Properties.Resources.InputTableName_Sheep, farm.SheepComponents.Select(x => x.Name).ToList()),
                    Tuple.Create(H.CLI.Properties.Resources.DefaultPoultryInputFolder, H.Core.Properties.Resources.InputTableName_Poultry, farm.PoultryComponents.Select(x => x.Name).ToList()),
                    Tuple.Create(H.CLI.Properties.Resources.DefaultOtherLivestockInputFolder, H.Core.Properties.Resources.InputTableName_OtherLivestock, farm.OtherLivestockComponents.Select(x => x.Name).ToList()),
                };

                var typesCompared = 0;
                foreach (var type in types)
                {
                    var table = tables.SingleOrDefault(x => x.Name == type.Item2);
                    if (type.Item3.Any() == false)
                    {
                        Assert.IsNull(table, $"{type.Item2} was built for a farm without that type of component");
                        continue;
                    }

                    var expectedColumnNames = new List<string>();
                    var expectedRows = new List<string[]>();
                    foreach (var componentName in type.Item3)
                    {
                        var componentLines = File.ReadAllLines(Path.Combine(farmDirectory, type.Item1, componentName + InputFileConstants.FileExtension));
                        expectedColumnNames = SplitInputFileLine(componentLines[0]).ToList();
                        expectedRows.AddRange(componentLines.Skip(1).Select(SplitInputFileLine));
                    }

                    CollectionAssert.AreEqual(expectedColumnNames, table.ColumnNames.Take(expectedColumnNames.Count).ToList(), $"{type.Item2}");
                    Assert.AreEqual(expectedRows.Count, table.Rows.Count, $"{type.Item2}");
                    for (var rowIndex = 0; rowIndex < expectedRows.Count; rowIndex++)
                    {
                        Assert.AreEqual(table.ColumnNames.Count, table.Rows[rowIndex].Count, $"{type.Item2}, row {rowIndex}");
                        for (var columnIndex = 0; columnIndex < expectedRows[rowIndex].Length; columnIndex++)
                        {
                            AssertValueIsTheValueInTheFile(expectedRows[rowIndex][columnIndex], table.Rows[rowIndex][columnIndex], $"{type.Item2}, row {rowIndex}, {table.ColumnNames[columnIndex]}");
                        }
                    }

                    typesCompared++;
                }

                Assert.IsTrue(typesCompared >= 2, $"Only {typesCompared} types of component were compared");

                // The settings: a line that is not a heading is a setting and its value
                var settingsFile = Directory.GetFiles(farmDirectory, "*.settings").Single();
                var settingLines = File.ReadAllLines(settingsFile).Where(x => x.Contains("=")).ToList();
                var settingsTable = tables.Single(x => x.Name == H.Core.Properties.Resources.InputTableName_FarmSettings);
                var sectionsNotInASettingsFile = new[]
                {
                    H.Core.Properties.Resources.InputSection_UserSettings,
                    H.Core.Properties.Resources.InputSection_BarnTemperatures,
                    H.Core.Properties.Resources.InputSection_SoilN2OBreakdown,
                };
                var settingsNotInASettingsFile = new[]
                {
                    H.Core.Properties.Resources.InputSetting_FarmName,
                    H.Core.Properties.Resources.InputSetting_Comments,
                    H.Core.Properties.Resources.InputSetting_UnitsOfMeasurement,
                };
                var settingRows = settingsTable.Rows.Where(x => sectionsNotInASettingsFile.Contains((string)x[0]) == false && settingsNotInASettingsFile.Contains((string)x[1]) == false).ToList();

                Assert.AreEqual(settingLines.Count, settingRows.Count);
                Assert.IsTrue(settingsTable.Rows.Count > settingRows.Count);
                for (var index = 0; index < settingLines.Count; index++)
                {
                    var indexOfSeparator = settingLines[index].IndexOf('=');
                    var setting = settingLines[index].Substring(0, indexOfSeparator).Trim();
                    var value = settingLines[index].Substring(indexOfSeparator + 1).Trim();

                    Assert.AreEqual(setting, settingRows[index][1]);
                    AssertValueIsTheValueInTheFile(value, settingRows[index][2] is string text ? text.Replace(" ", "") : settingRows[index][2], setting);
                }
            }
            finally
            {
                Directory.Delete(componentFilesDirectory, true);
            }
        }

        /// <summary>
        /// Returns the value of a row in the column of the name given. A table's column names have no spaces around them.
        /// </summary>
        private static object GetValue(InputTable table, List<object> row, string columnName)
        {
            return row[table.ColumnNames.IndexOf(columnName.Trim())];
        }

        /// <summary>
        /// Returns the values of a line of a component input file, which ends each value with the column separator
        /// </summary>
        private static string[] SplitInputFileLine(string line)
        {
            var values = line.Split(new[] { H.CLI.UserInput.CLILanguageConstants.Delimiter }, StringSplitOptions.None);

            return values.Take(values.Length - 1).ToArray();
        }

        /// <summary>
        /// An input file holds text. A number is written to at least six decimals, as the current culture writes it.
        /// </summary>
        private static void AssertValueIsTheValueInTheFile(string textInFile, object value, string message)
        {
            if (value is string text)
            {
                Assert.AreEqual(textInFile, text, message);
            }
            else if (value is bool trueOrFalse)
            {
                Assert.AreEqual(bool.Parse(textInFile), trueOrFalse, message);
            }
            else if (value is DateTime date)
            {
                Assert.AreEqual(DateTime.Parse(textInFile, CultureInfo.CurrentCulture), date, message);
            }
            else
            {
                var number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                var numberInFile = double.Parse(textInFile, NumberStyles.Float, textInFile.Contains(",") ? CultureInfo.CurrentCulture : CultureInfo.InvariantCulture);

                Assert.AreEqual(numberInFile, number, 0.0000005 + Math.Abs(number) * 1e-12, message);
            }
        }


        private FieldResultsService BuildFieldResultsService()
        {
            var n2OEmissionFactorCalculator = new N2OEmissionFactorCalculator(_climateProvider);
            var iCbmSoilCarbonCalculator = new ICBMSoilCarbonCalculator(_climateProvider, n2OEmissionFactorCalculator);
            var ipccSoilCarbonCalculator = new IPCCTier2SoilCarbonCalculator(_climateProvider, n2OEmissionFactorCalculator);

            return new FieldResultsService(iCbmSoilCarbonCalculator, ipccSoilCarbonCalculator, n2OEmissionFactorCalculator, _initializationService);
        }

        private static string CreateTemporaryDirectory()
        {
            var directory = Path.Combine(Path.GetTempPath(), "holos-input-files-baseline", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);

            return directory;
        }

        /// <summary>
        /// Returns every file in a folder and its subfolders, by relative path, in one string
        /// </summary>
        private static string SnapshotDirectory(string directory)
        {
            var snapshot = new StringBuilder();
            var files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
                .Select(x => new { FullPath = x, RelativePath = x.Substring(directory.Length + 1).Replace('\\', '/') })
                .OrderBy(x => x.RelativePath, StringComparer.Ordinal);

            foreach (var file in files)
            {
                snapshot.AppendLine($"===== {file.RelativePath} =====");
                snapshot.AppendLine(File.ReadAllText(file.FullPath).TrimEnd('\r', '\n'));
            }

            return snapshot.ToString();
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
