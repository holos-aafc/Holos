using System;
using System.Collections.Generic;
using System.Linq;
using H.Core.Mappers;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.LandManagement.Fields;
using H.Core.Providers.Economics;
using H.Core.Providers.Fertilizer;
using H.Core.Providers.Soil;
using H.Core.Services.Initialization.Crops;
using H.Infrastructure;
using static H.Core.Services.LandManagement.FieldResultsService;

namespace H.Core.Services
{
    public class FieldComponentHelper : IFieldComponentHelper
    {
        #region Fields

        private readonly ModelMapper<CropViewItem> _cropViewItemMapper;
        private readonly ModelMapper<CropEconomicData> _cropEconomicDataMapper;
        private readonly ModelMapper<GrazingViewItem> _grazingPeriodMapper;
        private readonly ModelMapper<HarvestViewItem> _harvestPeriodMapper;
        private readonly ModelMapper<ManureApplicationViewItem> _manureApplicationViewItemMapper;
        private readonly ModelMapper<FertilizerApplicationViewItem> _fertilizerApplicationViewItemMapper;
        private readonly ModelMapper<HayImportViewItem> _hayImportViewItemMapper;
        private readonly ModelMapper<DigestateApplicationViewItem> _digestateViewItemMapper;
        private readonly ModelMapper<SoilData> _soilDataMapper;

        ICropInitializationService _cropInitializationService;

        #endregion

        #region Constructors

        public FieldComponentHelper()
        {
            _cropInitializationService = new CropInitializationService();

            _cropViewItemMapper = new ModelMapper<CropViewItem>(
                nameof(CropViewItem.Guid),
                nameof(CropViewItem.HarvestViewItems),
                nameof(CropViewItem.GrazingViewItems),
                nameof(CropViewItem.ManureApplicationViewItems),
                nameof(CropViewItem.HayImportViewItems),
                nameof(CropViewItem.DigestateApplicationViewItems),
                nameof(CropViewItem.CropEconomicData),
                nameof(CropViewItem.FertilizerApplicationViewItems),
                nameof(CropViewItem.IpccTier2CarbonResults),
                nameof(CropViewItem.IpccTier2NitrogenResults),
                nameof(CropViewItem.MonthlyIpccTier2WaterFactors),
                nameof(CropViewItem.MonthlyIpccTier2TemperatureFactors),
                nameof(CropViewItem.BiogasAndMethaneProductionParametersData),
                nameof(CropViewItem.ManureCompositionData));

            _cropEconomicDataMapper = new ModelMapper<CropEconomicData>();

            _harvestPeriodMapper = new ModelMapper<HarvestViewItem>(nameof(HarvestViewItem.Guid));

            _grazingPeriodMapper = new ModelMapper<GrazingViewItem>(nameof(GrazingViewItem.Guid));

            _manureApplicationViewItemMapper = new ModelMapper<ManureApplicationViewItem>(
                nameof(ManureApplicationViewItem.DefaultManureCompositionData));

            _hayImportViewItemMapper = new ModelMapper<HayImportViewItem>();

            _digestateViewItemMapper = new ModelMapper<DigestateApplicationViewItem>(
                nameof(DigestateApplicationViewItem.DefaultManureCompositionData));

            // The objects left out of these maps are assigned by reference when mapped, which would leave the copy
            // holding the object of the item it was copied from. ReplicateCropViewItem gives the copy its own.
            _fertilizerApplicationViewItemMapper = new ModelMapper<FertilizerApplicationViewItem>(
                nameof(FertilizerApplicationViewItem.FertilizerBlendData));

            _soilDataMapper = new ModelMapper<SoilData>();
        }

        #endregion

        #region Public Methods

        public void InitializeComponent(FieldSystemComponent component, Farm farm)
        {
            component.StartYear = farm.CarbonModellingEquilibriumYear;
            component.EndYear = DateTime.Now.Year;
            component.YearOfObservation = DateTime.Now.Year;

            var fieldName = this.GetUniqueFieldName(farm.FieldSystemComponents);
            component.Name = fieldName;
            component.ComponentDescriptionString = fieldName;
            component.GroupPath = fieldName;

            component.IsInitialized = true;

            // Assign soil types to field
            _cropInitializationService.InitializeAvailableSoilTypes(farm, component);
        }

        public string GetUniqueFieldName(IEnumerable<FieldSystemComponent> components)
        {
            var i = 1;
            var fieldSystemComponents = components;

            var totalCount = fieldSystemComponents.Count();
            var proposedName = string.Format(Properties.Resources.InterpolatedFieldNumber, i);

            //while proposedName isn't unique create a uniqe name for this component so we don't have duplicate named components
            while (fieldSystemComponents.Any(x => x.Name == proposedName))
            {
                proposedName = string.Format(Properties.Resources.InterpolatedFieldNumber, ++i);
            }

            return proposedName;
        }

        /// <summary>
        /// Copies a field as it stands on a farm: its crops and cover crops with every entry made on them, its soil
        /// and other settings, and its historical and projected periods. The copy and each of its periods have their
        /// own guids.
        /// </summary>
        public FieldSystemComponent Replicate(FieldSystemComponent component)
        {
            var fieldSystemComponent = this.ReplicateWithSettings(component);

            foreach (var historicalComponent in component.HistoricalComponents.OfType<FieldSystemComponent>())
            {
                var copiedHistoricalComponent = this.ReplicateWithSettings(historicalComponent);
                copiedHistoricalComponent.CurrentPeriodComponentGuid = fieldSystemComponent.Guid;

                fieldSystemComponent.HistoricalComponents.Add(copiedHistoricalComponent);
            }

            foreach (var projectedComponent in component.ProjectedComponents.OfType<FieldSystemComponent>())
            {
                var copiedProjectedComponent = this.ReplicateWithSettings(projectedComponent);
                copiedProjectedComponent.CurrentPeriodComponentGuid = fieldSystemComponent.Guid;

                fieldSystemComponent.ProjectedComponents.Add(copiedProjectedComponent);
            }

            return fieldSystemComponent;
        }

        /// <summary>
        /// Copies the area, start and end year, crops and cover crops of one field onto another. Every crop is copied
        /// with the entries made on it (see <see cref="ReplicateCropViewItem"/>).
        /// </summary>
        public void Replicate(ComponentBase copyFrom, ComponentBase copyTo)
        {
            var to = copyTo as FieldSystemComponent;
            var from = copyFrom as FieldSystemComponent;

            to.FieldArea = from.FieldArea;
            to.StartYear = from.StartYear;
            to.EndYear = from.EndYear;

            foreach (var cropViewItem in from.CropViewItems)
            {
                to.CropViewItems.Add(this.ReplicateCropViewItem(cropViewItem));
            }

            foreach (var coverCrop in from.CoverCrops)
            {
                to.CoverCrops.Add(this.ReplicateCropViewItem(coverCrop));
            }
        }

        /// <summary>
        /// Copies a crop together with every entry made on it - manure, digestate and fertilizer applications,
        /// harvests, hay imports and grazing periods - and its economic data. The copy has its own guid and shares no
        /// entry with the crop it was copied from, nor the IPCC Tier 2 factors and results, manure composition and
        /// fertilizer blend that the crop and its entries hold.
        ///
        /// The energy results and the estimates of production of a crop are replaced whenever results are calculated,
        /// and the copy refers to the same ones until then.
        /// </summary>
        public CropViewItem ReplicateCropViewItem(CropViewItem cropViewItem)
        {
            var copiedViewItem = new CropViewItem();

            _cropViewItemMapper.Map(cropViewItem, copiedViewItem);

            _cropEconomicDataMapper.Map(cropViewItem.CropEconomicData, copiedViewItem.CropEconomicData);

            // The IPCC Tier 2 calculation writes into these in place, so the copy takes the values into its own
            CopyValues(cropViewItem.IpccTier2CarbonResults, copiedViewItem.IpccTier2CarbonResults);
            CopyValues(cropViewItem.IpccTier2NitrogenResults, copiedViewItem.IpccTier2NitrogenResults);
            CopyValues(cropViewItem.MonthlyIpccTier2WaterFactors, copiedViewItem.MonthlyIpccTier2WaterFactors);
            CopyValues(cropViewItem.MonthlyIpccTier2TemperatureFactors, copiedViewItem.MonthlyIpccTier2TemperatureFactors);

            if (cropViewItem.BiogasAndMethaneProductionParametersData != null)
            {
                copiedViewItem.BiogasAndMethaneProductionParametersData = PropertyMapper.Clone(cropViewItem.BiogasAndMethaneProductionParametersData);
            }

            if (cropViewItem.ManureCompositionData != null)
            {
                copiedViewItem.ManureCompositionData = CloneWithOwnGuid(cropViewItem.ManureCompositionData);
            }

            foreach (var manureApplicationViewItem in cropViewItem.ManureApplicationViewItems)
            {
                var copiedManureApplicationViewItem = new ManureApplicationViewItem();

                _manureApplicationViewItemMapper.Map(manureApplicationViewItem, copiedManureApplicationViewItem);

                if (manureApplicationViewItem.DefaultManureCompositionData != null)
                {
                    copiedManureApplicationViewItem.DefaultManureCompositionData = CloneWithOwnGuid(manureApplicationViewItem.DefaultManureCompositionData);
                }

                copiedViewItem.ManureApplicationViewItems.Add(copiedManureApplicationViewItem);
            }

            foreach (var digestateApplicationViewItem in cropViewItem.DigestateApplicationViewItems)
            {
                var copiedDigestateApplicationViewItem = new DigestateApplicationViewItem();

                _digestateViewItemMapper.Map(digestateApplicationViewItem, copiedDigestateApplicationViewItem);

                if (digestateApplicationViewItem.DefaultManureCompositionData != null)
                {
                    copiedDigestateApplicationViewItem.DefaultManureCompositionData = CloneWithOwnGuid(digestateApplicationViewItem.DefaultManureCompositionData);
                }

                copiedViewItem.DigestateApplicationViewItems.Add(copiedDigestateApplicationViewItem);
            }

            foreach (var harvestViewItem in cropViewItem.HarvestViewItems)
            {
                var copiedHarvestViewItem = new HarvestViewItem();

                _harvestPeriodMapper.Map(harvestViewItem, copiedHarvestViewItem);
                copiedViewItem.HarvestViewItems.Add(copiedHarvestViewItem);
            }

            foreach (var hayImportViewItem in cropViewItem.HayImportViewItems)
            {
                var copiedHayImportViewItem = new HayImportViewItem();

                _hayImportViewItemMapper.Map(hayImportViewItem, copiedHayImportViewItem);
                copiedViewItem.HayImportViewItems.Add(copiedHayImportViewItem);
            }

            foreach (var grazingViewItem in cropViewItem.GrazingViewItems)
            {
                var copiedGrazingViewItem = new GrazingViewItem();

                _grazingPeriodMapper.Map(grazingViewItem, copiedGrazingViewItem);
                copiedViewItem.GrazingViewItems.Add(copiedGrazingViewItem);
            }

            foreach (var fertilizerApplicationViewItem in cropViewItem.FertilizerApplicationViewItems)
            {
                var copiedFertilizerApplicationViewItem = new FertilizerApplicationViewItem();

                // The blend's values go into the blend the new application created for itself, which it listens to
                // for changes. They are copied before the application's own values because a change to the blend
                // recalculates the amounts applied, which must end as the amounts of the application being copied.
                CopyValues(fertilizerApplicationViewItem.FertilizerBlendData, copiedFertilizerApplicationViewItem.FertilizerBlendData);

                _fertilizerApplicationViewItemMapper.Map(fertilizerApplicationViewItem, copiedFertilizerApplicationViewItem);

                copiedViewItem.FertilizerApplicationViewItems.Add(copiedFertilizerApplicationViewItem);
            }

            return copiedViewItem;
        }

        /// <summary>
        /// Determines which view item is the main crop for a particular year. Will use the boolean <see cref="H.Core.Models.LandManagement.Fields.CropViewItem.IsSecondaryCrop"/> to determine which view item
        /// is the main crop for the particular year.
        /// </summary>
        public CropViewItem GetMainCropForYear(IEnumerable<CropViewItem> viewItems,
            int year)
        {
            var viewItemsForYear = viewItems.GetByYear(year);
            if (viewItemsForYear.Any() == false)
            {
                return null;
            }

            if (viewItemsForYear.Count() == 1)
            {
                // There is only one crop grown, return it as the main crop
                return viewItemsForYear.Single();
            }

            var mainCrop = viewItemsForYear.FirstOrDefault(x => x.IsSecondaryCrop == false);
            if (mainCrop != null)
            {
                return mainCrop;
            }
            else
            {
                // Old farms won't have this boolean set, so return first item or have user rebuild stage state
                return viewItemsForYear.First();
            }
        }

        public CropViewItem GetCoverCropForYear(
            IEnumerable<CropViewItem> viewItems,
            int year)
        {
            var viewItemsForYear = viewItems.GetByYear(year);
            if (viewItemsForYear.Any() == false)
            {
                return null;
            }

            if (viewItemsForYear.Count() == 1 && viewItemsForYear.Single().IsSecondaryCrop == false)
            {
                // There is only one crop grown and it is not a cover crop
                return null;
            }

            var coverCrop = viewItemsForYear.FirstOrDefault(x => x.IsSecondaryCrop == true);
            if (coverCrop != null)
            {
                return coverCrop;
            }
            else
            {
                // Old farms won't have this boolean set, so return first item or have user rebuild stage state
                return null;
            }
        }

        public AdjoiningYears GetAdjoiningYears(
            IEnumerable<CropViewItem> viewItems,
            int year)
        {
            var previousYear = year - 1;
            var nextYear = year + 1;

            // Get all items from the same year
            var viewItemsForYear = viewItems.GetItemsByYear(year);

            var mainCropForCurrentYear = this.GetMainCropForYear(viewItemsForYear, year);
            if (mainCropForCurrentYear.CropType.IsPerennial())
            {
                // Items with same stand id
                var perennialItemsInStand = viewItems.Where(x =>
                    x.CropType.IsPerennial() &&
                    x.PerennialStandGroupId.Equals(mainCropForCurrentYear.PerennialStandGroupId));
                var previousItemInStand = perennialItemsInStand.SingleOrDefault(x => x.Year == previousYear);
                var nextItemInStand = perennialItemsInStand.SingleOrDefault(x => x.Year == nextYear);

                return new AdjoiningYears()
                {
                    PreviousYearViewItem = previousItemInStand,
                    CurrentYearViewItem = mainCropForCurrentYear,
                    NextYearViewItem = nextItemInStand
                };
            }
            else
            {
                var previousYearViewItem = viewItems.SingleOrDefault(x => x.Year == previousYear);
                var nextYearViewItem = viewItems.SingleOrDefault(x => x.Year == nextYear);

                return new AdjoiningYears()
                {
                    PreviousYearViewItem = previousYearViewItem,
                    CurrentYearViewItem = mainCropForCurrentYear,
                    NextYearViewItem = nextYearViewItem,
                };
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Copies one field, or one historical or projected period of a field, without the periods that belong to it.
        /// </summary>
        private FieldSystemComponent ReplicateWithSettings(FieldSystemComponent component)
        {
            var fieldSystemComponent = new FieldSystemComponent();

            this.Replicate(component, fieldSystemComponent);

            fieldSystemComponent.Name = component.Name;
            fieldSystemComponent.NameIsFromUser = component.NameIsFromUser;
            fieldSystemComponent.Description = component.Description;
            fieldSystemComponent.ComponentDescriptionString = component.ComponentDescriptionString;
            fieldSystemComponent.GroupPath = component.GroupPath;
            fieldSystemComponent.YearOfObservation = component.YearOfObservation;
            fieldSystemComponent.TimePeriodCategory = component.TimePeriodCategory;
            fieldSystemComponent.HideComponentInListOfMyComponents = component.HideComponentInListOfMyComponents;
            fieldSystemComponent.IsPartOfRotationComponent = component.IsPartOfRotationComponent;
            fieldSystemComponent.BeginOrderingAtStartYearOfRotation = component.BeginOrderingAtStartYearOfRotation;
            fieldSystemComponent.YieldAssignmentMethod = component.YieldAssignmentMethod;

            fieldSystemComponent.UseFieldLevelSoilData = component.UseFieldLevelSoilData;
            _soilDataMapper.Map(component.SoilData, fieldSystemComponent.SoilData);

            if (component.SoilDataAvailableForField != null)
            {
                foreach (var soilData in component.SoilDataAvailableForField)
                {
                    fieldSystemComponent.SoilDataAvailableForField.Add(_soilDataMapper.Map(soilData));
                }
            }

            ReplicateTimePeriod(component, fieldSystemComponent);

            /*
             * Must be true else Holos will reinitialize the component 
             * causing field components in the components view to behave oddly
             * when clicked upon.
             */
            fieldSystemComponent.IsInitialized = true;

            return fieldSystemComponent;
        }

        /// <summary>
        /// Copies the values of one object onto another of the same type, which keeps its own guid.
        /// </summary>
        private static void CopyValues<T>(T from, T to) where T : ModelBase
        {
            PropertyMapper.CopyTo(from, to, nameof(ModelBase.Guid));
        }

        /// <summary>
        /// A copy of an object with a guid of its own. A property holding one of these compares guids to decide
        /// whether it is being given a different object, so a copy carrying the same guid would not replace it.
        /// </summary>
        private static T CloneWithOwnGuid<T>(T source) where T : ModelBase, new()
        {
            return PropertyMapper.Clone(source, nameof(ModelBase.Guid));
        }

        /// <summary>
        /// Gives the copy the same start, end and length as the period it was copied from. Setting any one of these
        /// recalculates others, so they are set in an order that leaves each holding the copied value: the end year
        /// and end date last, because nothing is recalculated from the end date.
        /// </summary>
        private static void ReplicateTimePeriod(TimePeriodBase from, TimePeriodBase to)
        {
            to.StartYear = from.StartYear;
            to.NumberOfDays = from.NumberOfDays;
            to.Start = from.Start;
            to.EndYear = from.EndYear;
            to.End = from.End;
        }

        #endregion
    }
}