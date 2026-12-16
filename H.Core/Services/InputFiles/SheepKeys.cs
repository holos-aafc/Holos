using H.Core.Enumerations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H.Core.Services.InputFiles
{
    public class SheepKeys : AnimalKeyBase, IComponentKeys
    {
        #region Constructors
        
        public SheepKeys() : base()
        {
            base.Keys.Add(Properties.Resources.Key_Name, null);
            base.Keys.Add(Properties.Resources.Key_ComponentType, null);
            base.Keys.Add(Properties.Resources.Key_GroupName, null);
            base.Keys.Add(Properties.Resources.Key_GroupType, null);

            base.Keys.Add(Properties.Resources.Key_ManagementPeriodName, null);
            base.Keys.Add(Properties.Resources.Key_GroupPairingNumber, null);
            base.Keys.Add(Properties.Resources.Key_ManagementPeriodStartDate, null);
            base.Keys.Add(Properties.Resources.Key_ManagementPeriodDays, null);
            base.Keys.Add(Properties.Resources.Key_NumberOfAnimals, null);
            base.Keys.Add(Properties.Resources.Key_ProductionStage, null);

            base.Keys.Add(Properties.Resources.Key_NumberOfYoungAnimals, null);
            base.Keys.Add(Properties.Resources.Key_StartWeight, ImperialUnitsOfMeasurement.Pounds);
            base.Keys.Add(Properties.Resources.Key_EndWeight, ImperialUnitsOfMeasurement.Pounds);
            base.Keys.Add(Properties.Resources.Key_AverageDailyGain, ImperialUnitsOfMeasurement.Pounds);
            base.Keys.Add(Properties.Resources.Key_EnergyRequiredToProduceWool, ImperialUnitsOfMeasurement.BritishThermalUnitPerPound);
            base.Keys.Add(Properties.Resources.Key_WoolProduction, ImperialUnitsOfMeasurement.PoundsPerYear);
            base.Keys.Add(Properties.Resources.Key_EnergyRequiredToProduceMilk, ImperialUnitsOfMeasurement.BritishThermalUnitPerPound);

            base.Keys.Add(Properties.Resources.Key_DietAdditiveType, null);
            base.Keys.Add(Properties.Resources.Key_MethaneConversionFactorOfDiet, ImperialUnitsOfMeasurement.PoundsMethanePerPoundMethane);
            base.Keys.Add(Properties.Resources.Key_MethaneConversionFactorAdjusted, ImperialUnitsOfMeasurement.Percentage);
            base.Keys.Add(Properties.Resources.Key_FeedIntake, ImperialUnitsOfMeasurement.PoundPerHeadPerDay);
            base.Keys.Add(Properties.Resources.Key_CrudeProtein, ImperialUnitsOfMeasurement.PoundsPerPound);
            base.Keys.Add(Properties.Resources.Key_Forage, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_TDN, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_AshContentOfDiet, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_Starch, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_Fat, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_ME, ImperialUnitsOfMeasurement.BritishThermalUnitPerPound);
            base.Keys.Add(Properties.Resources.Key_NDF, ImperialUnitsOfMeasurement.PercentageDryMatter);

            base.Keys.Add(Properties.Resources.Key_GainCoefficientA, null);
            base.Keys.Add(Properties.Resources.Key_GainCoefficientB, null);

            base.Keys.Add(Properties.Resources.Key_HousingType, null);
            base.Keys.Add(Properties.Resources.Key_ActivityCoefficientOfFeedingSituation, ImperialUnitsOfMeasurement.BritishThermalUnitPerDayPerPound);
            base.Keys.Add(Properties.Resources.Key_MaintenanceCoefficient, ImperialUnitsOfMeasurement.BritishThermalUnitPerDayPerPound);
            base.Keys.Add(Properties.Resources.Key_UserDefinedBeddingRate, null);
            base.Keys.Add(Properties.Resources.Key_TotalCarbonKilogramsDryMatterForBedding, null);
            base.Keys.Add(Properties.Resources.Key_TotalNitrogenKilogramsDryMatterForBedding, null);
            base.Keys.Add(Properties.Resources.Key_MoistureContentOfBeddingMaterial, null);
            base.Keys.Add(Properties.Resources.Key_PastureLocation, null);

            base.Keys.Add(Properties.Resources.Key_ManureStateType, null);
            base.Keys.Add(Properties.Resources.Key_MethaneConversionFactorOfManure, ImperialUnitsOfMeasurement.PoundsMethanePerPoundMethane);
            base.Keys.Add(Properties.Resources.Key_N2ODirectEmissionFactor, ImperialUnitsOfMeasurement.PoundsN2ONPerPoundN);
            base.Keys.Add(Properties.Resources.Key_EmissionFactorVolatilization, null);
            base.Keys.Add(Properties.Resources.Key_VolatilizationFraction, null);
            base.Keys.Add(Properties.Resources.Key_EmissionFactorLeaching, null);
            base.Keys.Add(Properties.Resources.Key_FractionLeaching, null);
            base.Keys.Add(Properties.Resources.Key_AshContent, ImperialUnitsOfMeasurement.Percentage);
            base.Keys.Add(Properties.Resources.Key_MethaneProducingCapacityOfManure, null);
            base.Keys.Add(Properties.Resources.Key_ManureExcretionRate, null);
            base.Keys.Add(Properties.Resources.Key_FractionOfCarbonInManure, null);
        } 

        #endregion
    }
}
