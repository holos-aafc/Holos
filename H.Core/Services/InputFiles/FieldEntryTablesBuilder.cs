using System;
using System.Collections.Generic;
using System.Linq;
using H.Core.Models;
using H.Core.Models.LandManagement.Fields;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Builds the entries made on the fields of a farm as tables, one for each kind of entry with a row for each entry:
    /// fertilizer applications, manure applications, grazing periods, hay harvests and hay imports. The entries are
    /// those of the crops and cover crops entered on each field. A table is built only when the farm has an entry of
    /// its kind.
    /// </summary>
    public class FieldEntryTablesBuilder
    {
        #region Public Methods

        public List<InputTable> Build(Farm farm)
        {
            var fertilizerApplications = new InputTable(Properties.Resources.InputTableName_FertilizerApplications, new[]
            {
                Properties.Resources.InputColumn_Field,
                Properties.Resources.InputColumn_Year,
                Properties.Resources.InputColumn_Crop,
                Properties.Resources.InputColumn_FertilizerBlend,
                Properties.Resources.InputColumn_ApplicationMethod,
                Properties.Resources.InputColumn_AmountOfBlendedProductApplied,
                Properties.Resources.InputColumn_NitrogenInBlend,
                Properties.Resources.InputColumn_PhosphorusInBlend,
                Properties.Resources.InputColumn_PotassiumInBlend,
                Properties.Resources.InputColumn_SulphurInBlend,
                Properties.Resources.InputColumn_NitrogenApplied,
                Properties.Resources.InputColumn_PhosphorusApplied,
                Properties.Resources.InputColumn_PotassiumApplied,
                Properties.Resources.InputColumn_SulphurApplied,
                Properties.Resources.InputColumn_FertilizerEfficiency,
                Properties.Resources.InputColumn_RepeatsInEveryYear,
            });

            var manureApplications = new InputTable(Properties.Resources.InputTableName_ManureApplications, new[]
            {
                Properties.Resources.InputColumn_Field,
                Properties.Resources.InputColumn_Year,
                Properties.Resources.InputColumn_Crop,
                Properties.Resources.InputColumn_Date,
                Properties.Resources.InputColumn_SourceOfManure,
                Properties.Resources.InputColumn_AnimalType,
                Properties.Resources.InputColumn_ManureHandlingSystem,
                Properties.Resources.InputColumn_ApplicationMethod,
                Properties.Resources.InputColumn_AmountOfManureApplied,
                Properties.Resources.InputColumn_NitrogenApplied,
                Properties.Resources.InputColumn_NitrogenFractionOfManure,
                Properties.Resources.InputColumn_RepeatsInEveryYear,
            });

            var grazingPeriods = new InputTable(Properties.Resources.InputTableName_GrazingPeriods, new[]
            {
                Properties.Resources.InputColumn_Field,
                Properties.Resources.InputColumn_Year,
                Properties.Resources.InputColumn_Crop,
                Properties.Resources.InputColumn_AnimalComponent,
                Properties.Resources.InputColumn_AnimalGroup,
                Properties.Resources.InputColumn_ManagementPeriod,
                Properties.Resources.InputColumn_StartDate,
                Properties.Resources.InputColumn_EndDate,
                Properties.Resources.InputColumn_Utilization,
                Properties.Resources.InputColumn_MoistureContent,
            });

            var hayHarvests = new InputTable(Properties.Resources.InputTableName_HayHarvests, new[]
            {
                Properties.Resources.InputColumn_Field,
                Properties.Resources.InputColumn_Year,
                Properties.Resources.InputColumn_Crop,
                Properties.Resources.InputColumn_Date,
                Properties.Resources.InputColumn_ForageGrowthStage,
                Properties.Resources.InputColumn_NumberOfBales,
                Properties.Resources.InputColumn_BaleWeight,
                Properties.Resources.InputColumn_MoistureContent,
                Properties.Resources.InputColumn_HarvestLoss,
                Properties.Resources.InputColumn_TotalHarvested,
                Properties.Resources.InputColumn_RepeatsInEveryYear,
            });

            var hayImports = new InputTable(Properties.Resources.InputTableName_HayImports, new[]
            {
                Properties.Resources.InputColumn_Field,
                Properties.Resources.InputColumn_Year,
                Properties.Resources.InputColumn_Crop,
                Properties.Resources.InputColumn_Date,
                Properties.Resources.InputColumn_SourceOfBales,
                Properties.Resources.InputColumn_SourceField,
                Properties.Resources.InputColumn_NumberOfBales,
                Properties.Resources.InputColumn_BaleWeight,
                Properties.Resources.InputColumn_MoistureContent,
                Properties.Resources.InputColumn_RepeatsInEveryYear,
            });

            foreach (var field in farm.FieldSystemComponents)
            {
                var crops = field.CropViewItems.Concat(field.CoverCrops).ToList();
                foreach (var crop in crops)
                {
                    foreach (var application in crop.FertilizerApplicationViewItems)
                    {
                        var blend = application.FertilizerBlendData;

                        this.AddRow(fertilizerApplications, field.Name, crop.Year, crop.CropType,
                            blend?.FertilizerBlend,
                            application.FertilizerApplicationMethodology,
                            application.AmountOfBlendedProductApplied,
                            blend?.PercentageNitrogen,
                            blend?.PercentagePhosphorus,
                            blend?.PercentagePotassium,
                            blend?.PercentageSulphur,
                            application.AmountOfNitrogenApplied,
                            application.AmountOfPhosphorusApplied,
                            application.AmountOfPotassiumApplied,
                            application.AmountOfSulphurApplied,
                            application.FertilizerEfficiencyPercentage,
                            application.RepeatsInEveryYear);
                    }

                    foreach (var application in crop.ManureApplicationViewItems)
                    {
                        this.AddRow(manureApplications, field.Name, crop.Year, crop.CropType,
                            application.DateOfApplication,
                            application.ManureLocationSourceType,
                            application.AnimalType,
                            application.ManureStateType,
                            application.ManureApplicationMethod,
                            application.AmountOfManureAppliedPerHectare,
                            application.AmountOfNitrogenAppliedPerHectare,
                            application.DefaultManureCompositionData?.NitrogenContent,
                            application.RepeatsInEveryYear);
                    }

                    foreach (var harvest in crop.HarvestViewItems)
                    {
                        this.AddRow(hayHarvests, field.Name, crop.Year, crop.CropType,
                            harvest.Start,
                            harvest.ForageGrowthStage,
                            harvest.TotalNumberOfBalesHarvested,
                            harvest.BaleWeight,
                            harvest.MoistureContentAsPercentage,
                            harvest.HarvestLossPercentage,
                            harvest.AboveGroundBiomass,
                            harvest.RepeatsInEveryYear);
                    }

                    foreach (var hayImport in crop.HayImportViewItems)
                    {
                        this.AddRow(hayImports, field.Name, crop.Year, crop.CropType,
                            hayImport.Date,
                            hayImport.SourceOfBales,
                            farm.GetFieldSystemComponent(hayImport.FieldSourceGuid)?.Name,
                            hayImport.NumberOfBales,
                            hayImport.BaleWeight,
                            hayImport.MoistureContentAsPercentage,
                            hayImport.RepeatsInEveryYear);
                    }
                }

                this.AddGrazingPeriods(grazingPeriods, farm, field, crops);
            }

            return new[] { fertilizerApplications, manureApplications, grazingPeriods, hayHarvests, hayImports }.Where(x => x.Rows.Any()).ToList();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Each crop of a field holds an entry for every period animals graze the field, in whatever year, each with its
        /// own utilization and moisture content. An entry is listed with the crop of the year its period starts in, the
        /// year it is calculated with. An entry whose period starts in the year of none of the field's crops is listed
        /// once, with the first crop that holds it. A period is listed once: when a main crop and a cover crop of the
        /// same year both hold an entry for it, the entry of the main crop is the one listed.
        /// </summary>
        private void AddGrazingPeriods(InputTable table, Farm farm, FieldSystemComponent field, List<CropViewItem> crops)
        {
            var listed = new HashSet<Tuple<Guid, Guid, DateTime>>();
            var notListed = new List<Tuple<CropViewItem, GrazingViewItem>>();

            foreach (var crop in crops)
            {
                var periodsOfTheYear = crop.GetGrazingViewItemsForTheCurrentYear();

                foreach (var grazingPeriod in crop.GrazingViewItems)
                {
                    if (periodsOfTheYear.Contains(grazingPeriod))
                    {
                        if (listed.Add(this.GetKey(grazingPeriod)))
                        {
                            this.AddGrazingPeriod(table, farm, field, crop, grazingPeriod);
                        }
                    }
                    else
                    {
                        notListed.Add(Tuple.Create(crop, grazingPeriod));
                    }
                }
            }

            foreach (var pair in notListed)
            {
                if (listed.Add(this.GetKey(pair.Item2)))
                {
                    this.AddGrazingPeriod(table, farm, field, pair.Item1, pair.Item2);
                }
            }
        }

        private Tuple<Guid, Guid, DateTime> GetKey(GrazingViewItem grazingPeriod)
        {
            return Tuple.Create(grazingPeriod.AnimalGroupGuid, grazingPeriod.ManagementPeriodGuid, grazingPeriod.Start.Date);
        }

        private void AddGrazingPeriod(InputTable table, Farm farm, FieldSystemComponent field, CropViewItem crop, GrazingViewItem grazingPeriod)
        {
            var animalComponent = farm.AnimalComponents.FirstOrDefault(x => x.Guid == grazingPeriod.AnimalComponentGuid);
            var animalGroup = animalComponent?.Groups.FirstOrDefault(x => x.Guid == grazingPeriod.AnimalGroupGuid);
            var managementPeriod = animalGroup?.ManagementPeriods.FirstOrDefault(x => x.Guid == grazingPeriod.ManagementPeriodGuid);

            this.AddRow(table, field.Name, crop.Year, crop.CropType,
                animalComponent?.Name,
                animalGroup?.Name,
                managementPeriod != null ? managementPeriod.Name : grazingPeriod.ManagementPeriodName,
                grazingPeriod.Start,
                grazingPeriod.End,
                grazingPeriod.Utilization,
                grazingPeriod.MoistureContentAsPercentage);
        }

        private void AddRow(InputTable table, params object[] values)
        {
            table.Rows.Add(values.Select(value => InputCell.From(value).Value).ToList());
        }

        #endregion
    }
}
