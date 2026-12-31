using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using H.Core.Calculators.UnitsOfMeasurement;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Providers;
using H.Infrastructure;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Builds the settings file of a farm: the farm's defaults, location, climate normals and soil, one setting to a line.
    /// </summary>
    public class FarmSettingsFileBuilder
    {
        #region Fields

        private readonly UnitsOfMeasurementCalculator uCalc = new UnitsOfMeasurementCalculator();
        private const int dataRoundingDecimalPoints = 4;

        #endregion

        #region Constructors

        /// <summary>
        /// A list of global settings, if you would like to add a new global setting, add another 
        /// key and value below in the format: "KeyFormat = _defaults.Value
        /// Every time you add a new global settings key remember to also add a line to parse the new setting(s) where the
        /// settings file is read.
        /// </summary>
        /// <param name="farm">The farm whose settings are written</param>
        /// <param name="culture">The culture the numbers are written in</param>
        /// <param name="measurementSystem">The measurement system the values are written in</param>
        public FarmSettingsFileBuilder(Farm farm, CultureInfo culture, MeasurementSystemType measurementSystem)
        {
            var defaults = farm?.Defaults;
            var geographicData = farm?.GeographicData;
            var climateData = farm?.ClimateData;
            const string KeyValuePairSeparator = " = ";
            const string UnitsAndKeySeparator = " ";

            // Farm-level settings
            if (farm != null)
            {
                this.Keys.Add(string.Format(Properties.Resources.SettingsSection_SettingsFileHeader, farm.PolygonId));
                this.SectionsWithoutAHeading.Add(this.Keys.Count, Properties.Resources.InputSection_Farm);
                this.Keys.Add(Properties.Resources.Settings_YieldAssignmentMethod + KeyValuePairSeparator + farm.YieldAssignmentMethod.ToString());
                this.Keys.Add(Properties.Resources.Settings_PathToCustomYieldFile + KeyValuePairSeparator + farm.PathToYieldInputFile);
                this.Keys.Add(Properties.Resources.Settings_PolygonNumber + KeyValuePairSeparator + farm.PolygonId.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_Latitude + KeyValuePairSeparator + farm.Latitude.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_Longitude + KeyValuePairSeparator + farm.Longitude.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_UseCustomStartingSOCValue + KeyValuePairSeparator + farm.UseCustomStartingSoilOrganicCarbon.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_StartingSOCValue + KeyValuePairSeparator + Math.Round(farm.StartingSoilOrganicCarbon, dataRoundingDecimalPoints).ToString(culture));
            }
            else
            {
                ReportError("Farm data is missing.");
            }

            // Defaults
            if (defaults != null)
            {
                this.SectionsWithoutAHeading.Add(this.Keys.Count, Properties.Resources.InputSection_Defaults);
                this.Keys.Add(Properties.Resources.Settings_ResidueInputCalculationMethod + KeyValuePairSeparator + defaults.ResidueInputCalculationMethod);
                this.Keys.Add(Properties.Resources.Settings_SoilDataAcquisitionMethod + KeyValuePairSeparator + defaults.SoilDataAcquisitionMethod);
                this.Keys.Add(Properties.Resources.Settings_CarbonConcentration + UnitsAndKeySeparator +
                    uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.KilogramPerKilogram) +
                    KeyValuePairSeparator +
                    uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.KilogramPerKilogram, defaults.CarbonConcentration, false).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_EmergenceDay + KeyValuePairSeparator + defaults.EmergenceDay.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_RipeningDay + KeyValuePairSeparator + defaults.RipeningDay.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_Variance + KeyValuePairSeparator + defaults.Variance.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_Alfa + KeyValuePairSeparator + defaults.Alfa.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_DecompositionMinimumTemperature +
                    UnitsAndKeySeparator +
                    uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius) +
                    KeyValuePairSeparator +
                    uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, defaults.DecompositionMinimumTemperature, false).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_DecompositionMaximumTemperature +
                    UnitsAndKeySeparator +
                    uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius) +
                    KeyValuePairSeparator +
                    uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, defaults.DecompositionMaximumTemperature, false).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_MoistureResponseFunctionAtSaturation + KeyValuePairSeparator + defaults.MoistureResponseFunctionAtSaturation.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_MoistureResponseFunctionAtWiltingPoint + KeyValuePairSeparator + defaults.MoistureResponseFunctionAtWiltingPoint.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_AnnualCrops);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductReturnedToSoilForAnnuals + KeyValuePairSeparator + defaults.PercentageOfProductReturnedToSoilForAnnuals.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfStrawReturnedToSoilForAnnuals + KeyValuePairSeparator + defaults.PercentageOfStrawReturnedToSoilForAnnuals.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForAnnuals + KeyValuePairSeparator + defaults.PercentageOfRootsReturnedToSoilForAnnuals.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_SilageCrops);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForSilageCrops + KeyValuePairSeparator + defaults.PercentageOfProductYieldReturnedToSoilForSilageCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForSilageCrops + KeyValuePairSeparator + defaults.PercentageOfRootsReturnedToSoilForSilageCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_CoverCrops);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForCoverCrops + KeyValuePairSeparator + defaults.PercentageOfProductYieldReturnedToSoilForCoverCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForCoverCropsForage + KeyValuePairSeparator + defaults.PercentageOfProductYieldReturnedToSoilForCoverCropsForage.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForCoverCropsProduce + KeyValuePairSeparator + defaults.PercentageOfProductYieldReturnedToSoilForCoverCropsProduce.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfStrawReturnedToSoilForCoverCrops + KeyValuePairSeparator + defaults.PercentageOfStrawReturnedToSoilForCoverCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForCoverCrops + KeyValuePairSeparator + defaults.PercetageOfRootsReturnedToSoilForCoverCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_RootCrops);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductReturnedToSoilForRootCrops + KeyValuePairSeparator + defaults.PercentageOfProductReturnedToSoilForRootCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfStrawReturnedToSoilForRootCrops + KeyValuePairSeparator + defaults.PercentageOfStrawReturnedToSoilForRootCrops.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_PerennialCrops);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductReturnedToSoilForPerennials + KeyValuePairSeparator + defaults.PercentageOfProductReturnedToSoilForPerennials.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForPerennials + KeyValuePairSeparator + defaults.PercentageOfRootsReturnedToSoilForPerennials.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_Rangeland);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductReturnedToSoilForRangelandDueToHarvestLoss + KeyValuePairSeparator + defaults.PercentageOfProductReturnedToSoilForRangelandDueToHarvestLoss.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForRangeland + KeyValuePairSeparator + defaults.PercentageOfRootsReturnedToSoilForRangeland.ToString(culture));
                this.Keys.Add(Properties.Resources.SettingsSection_FodderCorn);
                this.Keys.Add(Properties.Resources.Settings_PercentageOfProductReturnedToSoilForFodderCorn + KeyValuePairSeparator + defaults.PercentageOfProductReturnedToSoilForFodderCorn.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForFodderCorn + KeyValuePairSeparator + defaults.PercentageOfRootsReturnedToSoilForFodderCorn.ToString(culture));
                this.SectionsWithoutAHeading.Add(this.Keys.Count, Properties.Resources.InputSection_CarbonAndNitrogenModelling);
                this.Keys.Add(Properties.Resources.Settings_DecompositionRateConstantYoungPool + KeyValuePairSeparator + defaults.DecompositionRateConstantYoungPool.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_DecompositionRateConstantOldPool + KeyValuePairSeparator + defaults.DecompositionRateConstantOldPool.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_OldPoolCarbonN + KeyValuePairSeparator + defaults.OldPoolCarbonN.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_NORatio + KeyValuePairSeparator + defaults.NORatio.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_EmissionFactorForLeachingAndRunOff +
                    UnitsAndKeySeparator +
                    uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.KilogramsN2ONPerKilogramN) +
                    KeyValuePairSeparator +
                    uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.KilogramsN2ONPerKilogramN, defaults.EmissionFactorForLeachingAndRunoff, false).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_EmissionFactorForVolatilization +
                    UnitsAndKeySeparator +
                    uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.KilogramsN2ONPerKilogramN) +
                    KeyValuePairSeparator +
                    uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.KilogramsN2ONPerKilogramN, defaults.EmissionFactorForVolatilization, false).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_FractionOfNLostByVolatilization + KeyValuePairSeparator + defaults.FractionOfNLostByVolatilization.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_MicrobeDeath + KeyValuePairSeparator + defaults.MicrobeDeath.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_Denitrification + KeyValuePairSeparator + defaults.Denitrification.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_CarbonModellingStrategy + KeyValuePairSeparator + defaults.CarbonModellingStrategy);
                this.Keys.Add(Properties.Resources.Settings_RunInPeriodYears + KeyValuePairSeparator + defaults.DefaultRunInPeriod);
                this.Keys.Add(Properties.Resources.SettingsSection_ICBMSettingsHeader);
                this.Keys.Add(Properties.Resources.Settings_HumificationCoefficientAboveGround + KeyValuePairSeparator + defaults.HumificationCoefficientAboveGround.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_HumificationCoefficientBelowGround + KeyValuePairSeparator + defaults.HumificationCoefficientBelowGround.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_HumificationCoefficientManure + KeyValuePairSeparator + defaults.HumificationCoefficientManure.ToString(culture));
            }
            else
            {
                ReportError("Farm defaults are missing.");
            }

            // Farm-level settings that depend on farm and defaults
            if (farm != null && defaults != null)
            {
                this.Keys.Add(Properties.Resources.Settings_ClimateFilename + KeyValuePairSeparator + "climate.csv");
                this.Keys.Add(Properties.Resources.Settings_ClimateDataAcquisition + KeyValuePairSeparator + farm.ClimateAcquisition.ToString());
                this.Keys.Add(Properties.Resources.Settings_UseClimateParameterInsteadOfManagementFactor + KeyValuePairSeparator + defaults.UseClimateParameterInsteadOfManagementFactor.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_EnableCarbonModelling + KeyValuePairSeparator + farm.EnableCarbonModelling.ToString(culture));
            }

            // ClimateData
            if (climateData != null)
            {
                if (climateData.PrecipitationData != null)
                {
                    this.Keys.Add(string.Format(Properties.Resources.SettingsSection_PrecipitationData, uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.Millimeters)));
                    this.Keys.Add(Properties.Resources.Settings_JanuaryPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.January, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_FebruaryPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.February, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_MarchPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.March, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_AprilPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.April, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_MayPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.May, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_JunePrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.June, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_JulyPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.July, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_AugustPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.August, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_SeptemberPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.September, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_OctoberPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.October, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_NovemberPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.November, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_DecemberPrecipitation + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, climateData.PrecipitationData.December, false).ToString(culture));
                }
                else
                {
                    ReportError("Farm climate precipitation data is missing.");
                }
                if (climateData.EvapotranspirationData != null)
                {
                    this.Keys.Add(string.Format(Properties.Resources.SettingsSection_EvapotranspirationData, uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear)));
                    this.Keys.Add(Properties.Resources.Settings_JanuaryPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.January, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_FebruaryPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.February, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_MarchPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.March, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_AprilPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.April, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_MayPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.May, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_JunePotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.June, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_JulyPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.July, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_AugustPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.August, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_SeptemberPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.September, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_OctoberPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.October, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_NovemberPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.November, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_DecemberPotentialEvapotranspiration + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.MillimetersPerYear, climateData.EvapotranspirationData.December, false).ToString(culture));
                }
                else
                {
                    ReportError("Farm climate evapotranspiration data is missing.");
                }
                if (climateData.TemperatureData != null)
                {
                    this.Keys.Add(string.Format(Properties.Resources.SettingsSection_TemperatureData, uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius)));
                    this.Keys.Add(Properties.Resources.Settings_JanuaryMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.January, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_FebruaryMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.February, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_MarchMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.March, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_AprilMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.April, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_MayMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.May, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_JuneMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.June, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_JulyMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.July, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_AugustMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.August, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_SeptemberMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.September, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_OctoberMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.October, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_NovemberMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.November, false).ToString(culture));
                    this.Keys.Add(Properties.Resources.Settings_DecemberMeanTemperature + KeyValuePairSeparator + uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, climateData.TemperatureData.December, false).ToString(culture));
                }
                else
                {
                    ReportError("Farm climate temperature data is missing.");
                }
            }
            else
            {
                ReportError("Farm climate data is missing.");
            }

            // GeographicData
            if (geographicData != null && geographicData.DefaultSoilData != null)
            {
                this.Keys.Add(Properties.Resources.SettingsSection_SoilData);
                this.Keys.Add(Properties.Resources.Settings_Province + KeyValuePairSeparator + geographicData.DefaultSoilData.Province);
                this.Keys.Add(Properties.Resources.Settings_YearOfObservation + KeyValuePairSeparator + geographicData.DefaultSoilData.YearOfObservation.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_EcodistrictID + KeyValuePairSeparator + geographicData.DefaultSoilData.EcodistrictId.ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_SoilGreatGroup + KeyValuePairSeparator + geographicData.DefaultSoilData.SoilGreatGroup);
                this.Keys.Add(Properties.Resources.Settings_SoilFunctionalCategory + KeyValuePairSeparator + geographicData.DefaultSoilData.SoilFunctionalCategory);
                this.Keys.Add(Properties.Resources.Settings_BulkDensity + KeyValuePairSeparator + Math.Round(geographicData.DefaultSoilData.BulkDensity, dataRoundingDecimalPoints).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_SoilTexture + KeyValuePairSeparator + geographicData.DefaultSoilData.SoilTexture.ToString());
                this.Keys.Add(Properties.Resources.Settings_SoilPh + KeyValuePairSeparator + Math.Round(geographicData.DefaultSoilData.SoilPh, dataRoundingDecimalPoints).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_TopLayerThickness +
                    UnitsAndKeySeparator +
                    uCalc.GetUnitsOfMeasurementString(measurementSystem, MetricUnitsOfMeasurement.Millimeters) +
                    KeyValuePairSeparator +
                    uCalc.GetUnitsOfMeasurementValue(measurementSystem, MetricUnitsOfMeasurement.Millimeters, geographicData.DefaultSoilData.TopLayerThickness, false).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_ProportionOfSandInSoil + KeyValuePairSeparator + Math.Round(geographicData.DefaultSoilData.ProportionOfSandInSoil, dataRoundingDecimalPoints).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_ProportionOfClayInSoil + KeyValuePairSeparator + Math.Round(geographicData.DefaultSoilData.ProportionOfClayInSoil, dataRoundingDecimalPoints).ToString(culture));
                this.Keys.Add(Properties.Resources.Settings_ProportionOfSoilOrganicCarbon + KeyValuePairSeparator + Math.Round(geographicData.DefaultSoilData.ProportionOfSoilOrganicCarbon, dataRoundingDecimalPoints).ToString(culture));
            }
            else
            {
                ReportError("Farm geographic or default soil data is missing.");
            }
        }

        #endregion

        #region Properties

        /// <summary>
        /// The lines of the settings file. A line that starts with # is a heading, any other line is a setting and its value.
        /// </summary>
        public List<string> Keys { get; } = new List<string>();

        /// <summary>
        /// The groups of settings that the settings file gives no heading: the place in <see cref="Keys"/> of the first
        /// setting of each group, and the name of the group
        /// </summary>
        public Dictionary<int, string> SectionsWithoutAHeading { get; } = new Dictionary<int, string>();

        /// <summary>
        /// What could not be written because the farm does not have it. Each is also a heading in <see cref="Keys"/>.
        /// </summary>
        public List<string> Errors { get; } = new List<string>();

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the contents of the settings file
        /// </summary>
        public string BuildFileContents()
        {
            var stringBuilder = new StringBuilder();
            foreach (var key in this.Keys)
            {
                if (key.StartsWith("#"))
                {
                    stringBuilder.Append(Environment.NewLine);
                    stringBuilder.Append(String.Format("\"{0}\"", key));
                    stringBuilder.Append(Environment.NewLine);
                    continue;
                }

                var keyAndValue = key.Split('=');
                stringBuilder.Append(keyAndValue[0].Trim() + " = " + keyAndValue[1].Replace(" ", "").Trim());
                stringBuilder.Append(Environment.NewLine);
            }

            return stringBuilder.ToString().Replace("\"", "").Trim();
        }

        #endregion

        #region Private Methods

        private void ReportError(string message)
        {
            this.Keys.Add("# " + message);
            this.Errors.Add(message);
        }

        #endregion
    }
}
