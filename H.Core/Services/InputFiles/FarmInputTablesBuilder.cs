using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.LandManagement.Fields;
using H.Core.Services.LandManagement;
using H.Infrastructure;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Builds the inputs of a farm as tables: the farm's settings, one table that holds every field, one table for each
    /// kind of entry made on a field, and one table for each type of animal that holds every component of that type.
    /// The fields table and the animal tables start with the columns of a component's input file and end with the
    /// inputs an input file does not hold. An animal table names the nitrogen and the carbon of manure with their unit,
    /// where an input file names them without it. Shelterbelts and anaerobic digesters are not included. A table is
    /// built only when the farm has something to put in it.
    /// </summary>
    public class FarmInputTablesBuilder
    {
        #region Inner Classes

        /// <summary>
        /// A column of an animal table that is not a column of the animal's input file
        /// </summary>
        private class AnimalColumn
        {
            public AnimalColumn(string name, Func<AnimalGroup, ManagementPeriod, object> getValue)
            {
                this.Name = name;
                this.GetValue = getValue;
            }

            public string Name { get; }

            public Func<AnimalGroup, ManagementPeriod, object> GetValue { get; }
        }

        #endregion

        #region Fields

        private readonly IFieldResultsService _fieldResultsService;
        private readonly FieldInputFileWriter _fieldInputFileWriter;
        private readonly FieldEntryTablesBuilder _fieldEntryTablesBuilder;

        #endregion

        #region Constructors

        public FarmInputTablesBuilder(IFieldResultsService fieldResultsService)
        {
            if (fieldResultsService != null)
            {
                _fieldResultsService = fieldResultsService;
            }
            else
            {
                throw new ArgumentNullException(nameof(fieldResultsService));
            }

            _fieldInputFileWriter = new FieldInputFileWriter(_fieldResultsService);
            _fieldEntryTablesBuilder = new FieldEntryTablesBuilder();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the tables of a farm's inputs. The table and column names are in the language of the current user
        /// interface culture and the values are metric. A kind of input the farm has none of has no table.
        /// </summary>
        public List<InputTable> Build(Farm farm)
        {
            var result = new List<InputTable>();

            result.Add(this.BuildSettingsTable(farm));

            if (farm.FieldSystemComponents.Any())
            {
                var fields = this.BuildFieldsTable(farm);
                if (fields.Rows.Any())
                {
                    result.Add(fields);
                }

                result.AddRange(_fieldEntryTablesBuilder.Build(farm));
            }

            var allAnimals = this.GetColumnsOfAllAnimals();
            var nitrogenInManure = new AnimalColumn(Properties.Resources.InputColumn_FractionOfNitrogenInManure, (group, period) => period.ManureDetails?.FractionOfNitrogenInManure);
            var carbonInManure = new AnimalColumn(Properties.Resources.InputColumn_FractionOfCarbonInManure, (group, period) => period.ManureDetails?.FractionOfCarbonInManure);
            var diet = new AnimalColumn(Properties.Resources.InputColumn_Diet, (group, period) => period.SelectedDiet?.Name);
            var beddingRate = new AnimalColumn(Properties.Resources.InputColumn_BeddingRate, (group, period) => period.HousingDetails?.UserDefinedBeddingRate);

            this.AddAnimalTable(result, new BeefInputFileWriter(), farm.BeefCattleComponents, Properties.Resources.InputTableName_Beef,
                allAnimals.Concat(new[] { nitrogenInManure, carbonInManure }));

            this.AddAnimalTable(result, new DairyInputFileWriter(), farm.DairyComponents, Properties.Resources.InputTableName_Dairy,
                allAnimals.Concat(new[] { diet, nitrogenInManure, carbonInManure }));

            this.AddAnimalTable(result, new SwineInputFileWriter(), farm.SwineComponents, Properties.Resources.InputTableName_Swine,
                allAnimals.Concat(new[]
                {
                    diet,
                    nitrogenInManure,
                    carbonInManure,
                    new AnimalColumn(Properties.Resources.InputColumn_DailyGain, (group, period) => period.PeriodDailyGain),
                    new AnimalColumn(Properties.Resources.InputColumn_FertilityRate, (group, period) => period.FertilityRateOfBirthingAnimals),
                    new AnimalColumn(Properties.Resources.InputColumn_LitterSize, (group, period) => group.LitterSizeOfBirthingAnimal),
                    new AnimalColumn(Properties.Resources.InputColumn_WeightOfPigletsAtBirth, (group, period) => group.WeightOfPigletsAtBirth),
                    new AnimalColumn(Properties.Resources.InputColumn_WeightOfWeanedPiglets, (group, period) => group.WeightOfWeanedAnimals),
                    new AnimalColumn(Properties.Resources.InputColumn_BirthWeight, (group, period) => period.LiveWeightOfYoungAtBirth),
                    new AnimalColumn(Properties.Resources.InputColumn_WeightAtWeaning, (group, period) => period.LiveWeightOfYoungAtWeaningAge),
                }));

            this.AddAnimalTable(result, new SheepInputFileWriter(), farm.SheepComponents, Properties.Resources.InputTableName_Sheep,
                allAnimals.Concat(new[]
                {
                    diet,
                    nitrogenInManure,
                    new AnimalColumn(Properties.Resources.InputColumn_UseCustomMilkProduction, (group, period) => period.UseCustomMilkProductionValue),
                    new AnimalColumn(Properties.Resources.InputColumn_MilkProduction, (group, period) => period.MilkProduction),
                }));

            this.AddAnimalTable(result, new PoultryInputFileWriter(), farm.PoultryComponents, Properties.Resources.InputTableName_Poultry,
                allAnimals.Concat(new[] { beddingRate }));

            this.AddAnimalTable(result, new OtherLivestockInputFileWriter(), farm.OtherLivestockComponents, Properties.Resources.InputTableName_OtherLivestock,
                allAnimals.Concat(new[] { beddingRate, nitrogenInManure, carbonInManure }));

            return result;
        }

        #endregion

        #region Private Methods

        private InputTable BuildSettingsTable(Farm farm)
        {
            var table = new InputTable(Properties.Resources.InputTableName_FarmSettings, new[]
            {
                Properties.Resources.InputColumn_Section,
                Properties.Resources.InputColumn_Setting,
                Properties.Resources.InputColumn_Value,
            });

            this.AddSetting(table, Properties.Resources.InputSection_Farm, Properties.Resources.InputSetting_FarmName, farm.Name);
            this.AddSetting(table, Properties.Resources.InputSection_Farm, Properties.Resources.InputSetting_Comments, farm.Comments);
            this.AddSetting(table, Properties.Resources.InputSection_Farm, Properties.Resources.InputSetting_UnitsOfMeasurement, farm.MeasurementSystemType);

            // The settings of a settings file. They are written with a culture that does not change so that their
            // numbers can be read back here.
            var settingsFileBuilder = new FarmSettingsFileBuilder(farm, CultureInfo.InvariantCulture, MeasurementSystemType.Metric);

            // A heading of a settings file starts a section, and so does the first setting of each group of settings
            // that the settings file gives no heading
            var section = string.Empty;
            for (var index = 0; index < settingsFileBuilder.Keys.Count; index++)
            {
                var line = settingsFileBuilder.Keys[index];
                if (line.StartsWith("#"))
                {
                    section = line.TrimStart('#').Trim();

                    continue;
                }

                if (settingsFileBuilder.SectionsWithoutAHeading.TryGetValue(index, out var sectionWithoutAHeading))
                {
                    section = sectionWithoutAHeading;
                }

                var indexOfSeparator = line.IndexOf('=');
                var setting = indexOfSeparator < 0 ? line.Trim() : line.Substring(0, indexOfSeparator).Trim();
                var value = indexOfSeparator < 0 ? string.Empty : line.Substring(indexOfSeparator + 1).Trim();

                table.Rows.Add(new List<object>() { section, setting, this.ReadSettingValue(value) });
            }

            this.AddSettingsNotInASettingsFile(table, farm);

            return table;
        }

        /// <summary>
        /// Adds the settings a user can change that a settings file does not hold
        /// </summary>
        private void AddSettingsNotInASettingsFile(InputTable table, Farm farm)
        {
            var userSettings = Properties.Resources.InputSection_UserSettings;
            var defaults = farm.Defaults;
            if (defaults != null)
            {
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_CarbonModellingEquilibriumYear, farm.CarbonModellingEquilibriumYear);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_EquilibriumCalculationStrategy, defaults.EquilibriumCalculationStrategy);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_NumberOfYearsForCarRegionAverage, defaults.NumberOfYearsInCarRegionAverage);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_UseCustomRunInTillage, farm.UseCustomRunInTillage);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_RunInPeriodTillage, defaults.RunInPeriodTillageType);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_RunInPeriodYields, defaults.RunInPeriodYieldSource);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_PerennialEstablishmentGrowth, defaults.EstablishmentGrowthFactorPercentageForPerennials);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_EmergenceDayPerennials, defaults.EmergenceDayForPerennials);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_RipeningDayPerennials, defaults.RipeningDayForPerennnials);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_VariancePerennials, defaults.VarianceForPerennials);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_ClimateNormalTimeFrame, defaults.TimeFrame);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_SupplementalFeedingLoss, defaults.DefaultSupplementalFeedingLossPercentage);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_UseCustomN2OEmissionFactor, defaults.UseCustomN2OEmissionFactor);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_CustomN2OEmissionFactor, defaults.CustomN2OEmissionFactor);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_PumpType, defaults.DefaultPumpType);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_UseCustomGrazingUtilizationRate, defaults.UseCustomGrazingUtilizationRate);
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_CustomGrazingUtilizationRate, defaults.CustomGrazingUtilizationRate);
            }

            var defaultSoilData = farm.GeographicData?.DefaultSoilData;
            if (defaultSoilData != null)
            {
                this.AddSetting(table, userSettings, Properties.Resources.InputSetting_SoilCationExchangeCapacity, defaultSoilData.SoilCec);
            }

            var months = Enum.GetValues(typeof(Months)).Cast<Months>().ToList();

            var barnTemperatures = farm.ClimateData?.BarnTemperatureData;
            if (barnTemperatures != null)
            {
                foreach (var month in months)
                {
                    this.AddSetting(table, Properties.Resources.InputSection_BarnTemperatures, month.GetDescription(), barnTemperatures.GetValueByMonth(month));
                }
            }

            if (farm.AnnualSoilN2OBreakdown != null)
            {
                foreach (var month in months)
                {
                    this.AddSetting(table, Properties.Resources.InputSection_SoilN2OBreakdown, month.GetDescription(), farm.AnnualSoilN2OBreakdown.GetValueByMonth(month));
                }
            }
        }

        private void AddSetting(InputTable table, string section, string setting, object value)
        {
            table.Rows.Add(new List<object>() { section, setting, InputCell.From(value).Value });
        }

        private object ReadSettingValue(string value)
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                return number;
            }

            if (bool.TryParse(value, out var trueOrFalse))
            {
                return trueOrFalse;
            }

            return value;
        }

        private InputTable BuildFieldsTable(Farm farm)
        {
            var columnNames = _fieldInputFileWriter.GetColumnNames(new FieldKeys().Keys);
            columnNames.AddRange(new[]
            {
                Properties.Resources.InputColumn_IsCoverCrop,
                Properties.Resources.InputColumn_FallowType,
                Properties.Resources.InputColumn_SoilTestNitrogen,
                Properties.Resources.InputColumn_FertilizerAdditive,
                Properties.Resources.InputColumn_CustomReductionFactor,
                Properties.Resources.InputColumn_OverrideResidueDefaults,
                Properties.Resources.InputColumn_YieldIsNotRecalculated,
                Properties.Resources.InputColumn_PlantCarbonIsNotRecalculated,
                Properties.Resources.InputColumn_PercentageReturnedIsNotRecalculated,
                Properties.Resources.InputColumn_MaximumCarbonProduced,
                Properties.Resources.InputColumn_RateConstant,
                Properties.Resources.InputColumn_FieldStartYear,
                Properties.Resources.InputColumn_FieldEndYear,
                Properties.Resources.InputColumn_CropOrderStartsAtStartYear,
            });

            var table = new InputTable(Properties.Resources.InputTableName_Fields, columnNames);

            if (farm.EnableCarbonModelling == false)
            {
                // A field of a farm in single year mode has one view item, and one more for a cover crop of that year
                foreach (var fieldSystemComponent in farm.FieldSystemComponents)
                {
                    var viewItem = fieldSystemComponent.GetSingleYearViewItem();
                    if (viewItem == null)
                    {
                        // A field without a crop has no row
                        continue;
                    }

                    var viewItems = new List<CropViewItem>()
                    {
                        _fieldResultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(viewItem, viewItem.Year),
                    };

                    foreach (var coverCrop in this.GetCoverCropsOfTheYear(fieldSystemComponent, viewItem))
                    {
                        var coverCropViewItem = _fieldResultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(coverCrop, coverCrop.Year);
                        coverCropViewItem.IsSecondaryCrop = true;

                        viewItems.Add(coverCropViewItem);
                    }

                    this.AddFieldRows(table, farm, fieldSystemComponent, viewItems);
                }

                return table;
            }

            // A field of a farm in multi-year mode has one view item for each year. A farm that does not hold them yet
            // gets them for the length of this call only, so that building the tables leaves the farm as it was.
            var existingStageState = farm.StageStates.OfType<FieldSystemDetailsStageState>().SingleOrDefault();
            var wasInitialized = existingStageState != null && existingStageState.IsInitialized;
            var viewItemsWereBuilt = existingStageState == null || existingStageState.DetailsScreenViewCropViewItems.Any() == false;
            try
            {
                if (viewItemsWereBuilt)
                {
                    _fieldResultsService.InitializeStageState(farm);
                }

                var stageState = _fieldResultsService.GetStageState(farm);

                foreach (var fieldSystemComponent in farm.FieldSystemComponents)
                {
                    // The view items of the historical and projected components of a field's timeline carry the guid
                    // of the field too. Those components are not included, and a view item names the crop it was
                    // created from, which tells whose it is.
                    var cropsOfTheTimeline = this.GetGuidsOfTheCropsOfTheTimeline(fieldSystemComponent);

                    var viewItems = stageState.DetailsScreenViewCropViewItems
                        .Where(x => x.FieldSystemComponentGuid == fieldSystemComponent.Guid &&
                                    cropsOfTheTimeline.Contains(x.DetailViewItemToComponentSelectionViewItemMap) == false)
                        .ToList();

                    this.AddFieldRows(table, farm, fieldSystemComponent, viewItems);
                }
            }
            finally
            {
                // Also when the view items could not all be built, so that the ones that were do not stay on the farm
                if (viewItemsWereBuilt)
                {
                    if (existingStageState == null)
                    {
                        farm.StageStates.RemoveAll(x => x is FieldSystemDetailsStageState);
                    }
                    else
                    {
                        existingStageState.ClearState();
                        existingStageState.IsInitialized = wasInitialized;
                    }
                }
            }

            return table;
        }

        /// <summary>
        /// The cover crops entered for the year of a field's main crop. A field holds a cover crop for every year, which
        /// is one that was grown when it has a crop type. A perennial of the main crop's type is the same stand, not a
        /// second crop.
        /// </summary>
        private List<CropViewItem> GetCoverCropsOfTheYear(FieldSystemComponent fieldSystemComponent, CropViewItem mainCrop)
        {
            return fieldSystemComponent.CoverCrops
                .Where(x => x.Year == mainCrop.Year && x.CropType != CropType.None)
                .Where(x => x.CropType.IsPerennial() == false || x.CropType != mainCrop.CropType)
                .ToList();
        }

        /// <summary>
        /// The guids of the crops entered on the historical and projected components of a field's timeline
        /// </summary>
        private HashSet<Guid> GetGuidsOfTheCropsOfTheTimeline(FieldSystemComponent fieldSystemComponent)
        {
            var components = fieldSystemComponent.HistoricalComponents
                .Concat(fieldSystemComponent.ProjectedComponents)
                .OfType<FieldSystemComponent>();

            return new HashSet<Guid>(components.SelectMany(x => x.CropViewItems.Concat(x.CoverCrops)).Select(x => x.Guid));
        }

        /// <summary>
        /// Adds a row for each view item of a field: the values of the field's input file, then the inputs an input file
        /// does not hold
        /// </summary>
        private void AddFieldRows(InputTable table, Farm farm, FieldSystemComponent fieldSystemComponent, List<CropViewItem> viewItems)
        {
            var rows = _fieldInputFileWriter.BuildCellRows(farm, fieldSystemComponent, viewItems);
            for (var index = 0; index < rows.Count; index++)
            {
                var viewItem = viewItems[index];
                var row = rows[index].Select(cell => cell.Value).ToList();

                row.Add(viewItem.IsSecondaryCrop);
                row.Add(viewItem.SelectedFallowType.ToString());
                row.Add(viewItem.SoilTestNitrogen);
                row.Add(viewItem.SoilReductionFactor.ToString());
                row.Add(viewItem.CustomReductionFactor);
                row.Add(viewItem.OverrideResidueReturnedToSoilDefaults);
                row.Add(viewItem.DoNotRecalculateYield);
                row.Add(viewItem.DoNotRecalculatePlantCarbonInAgriculturalProduct);
                row.Add(viewItem.DoNotRecalculatePercentageReturnedToSoil);
                row.Add(viewItem.LumCMax);
                row.Add(viewItem.KValue);
                row.Add(fieldSystemComponent.StartYear);
                row.Add(fieldSystemComponent.EndYear);
                row.Add(fieldSystemComponent.BeginOrderingAtStartYearOfRotation);

                table.Rows.Add(row);
            }
        }

        /// <summary>
        /// Returns the columns every animal table ends with
        /// </summary>
        private List<AnimalColumn> GetColumnsOfAllAnimals()
        {
            return new List<AnimalColumn>()
            {
                new AnimalColumn(Properties.Resources.InputColumn_PastureLocationName, (group, period) => period.HousingDetails?.PastureLocation?.Name),
                new AnimalColumn(Properties.Resources.InputColumn_BeddingType, (group, period) => period.HousingDetails?.BeddingMaterialType),
                new AnimalColumn(Properties.Resources.InputColumn_GrazingSystem, (group, period) => period.HousingDetails?.GrazingSystemType),
                new AnimalColumn(Properties.Resources.InputColumn_UseCustomMethaneConversionFactor, (group, period) => period.ManureDetails?.UseCustomMethaneConversionFactor),
                new AnimalColumn(Properties.Resources.InputColumn_UseCustomVolatilizationFraction, (group, period) => period.ManureDetails?.UseCustomVolatilizationFraction),
                new AnimalColumn(Properties.Resources.InputColumn_FractionOfPhosphorusInManure, (group, period) => period.ManureDetails?.FractionOfPhosphorusInManure),
            };
        }

        /// <summary>
        /// The column names of an animal's input file. The nitrogen and the carbon of manure are percentages of wet
        /// weight, which an input file names as fractions. A table names them with their unit, the names these two
        /// columns have in the table of an animal whose input file does not hold them.
        /// </summary>
        private List<string> GetColumnNames(AnimalInputFileWriterBase writer)
        {
            var namesWithAUnit = new Dictionary<string, string>()
            {
                { Properties.Resources.Key_FractionOfNitrogenInManure.Trim(), Properties.Resources.InputColumn_FractionOfNitrogenInManure },
                { Properties.Resources.Key_FractionOfCarbonInManure.Trim(), Properties.Resources.InputColumn_FractionOfCarbonInManure },
            };

            return writer.GetColumnNames().Select(x => namesWithAUnit.ContainsKey(x) ? namesWithAUnit[x] : x).ToList();
        }

        private void AddAnimalTable(List<InputTable> tables,
                                    AnimalInputFileWriterBase writer,
                                    IEnumerable<ComponentBase> components,
                                    string tableName,
                                    IEnumerable<AnimalColumn> columnsNotInAnInputFile)
        {
            var animalComponents = components.Cast<AnimalComponentBase>().ToList();
            if (animalComponents.Any() == false)
            {
                return;
            }

            var additionalColumns = columnsNotInAnInputFile.ToList();
            var table = new InputTable(tableName, this.GetColumnNames(writer).Concat(additionalColumns.Select(x => x.Name)));
            foreach (var animalComponent in animalComponents)
            {
                // The rows are in the order of the groups and their management periods
                var rows = writer.BuildCellRows(animalComponent);
                var periods = animalComponent.Groups.SelectMany(group => group.ManagementPeriods.Select(period => new { Group = group, Period = period })).ToList();
                for (var index = 0; index < rows.Count; index++)
                {
                    var row = rows[index].Select(cell => cell.Value).ToList();
                    row.AddRange(additionalColumns.Select(x => InputCell.From(x.GetValue(periods[index].Group, periods[index].Period)).Value));

                    table.Rows.Add(row);
                }
            }

            // Components without an animal group or a management period have no row
            if (table.Rows.Any())
            {
                tables.Add(table);
            }
        }

        #endregion
    }
}
