using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using H.Core.Enumerations;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{

    public class SwineKeys : AnimalKeyBase, IComponentKeys
    {
        #region Constructors

        public SwineKeys()
        {
            base.Keys.Add(Properties.Resources.Key_Name, null);
            base.Keys.Add(Properties.Resources.Key_ComponentType, null);
            base.Keys.Add(Properties.Resources.Key_GroupName, null);
            base.Keys.Add(Properties.Resources.Key_GroupType, null);

            base.Keys.Add(Properties.Resources.Key_ManagementPeriodName, null);
            base.Keys.Add(Properties.Resources.Key_ManagementPeriodStartDate, null);
            base.Keys.Add(Properties.Resources.Key_ManagementPeriodDays, null);
            base.Keys.Add(Properties.Resources.Key_NumberOfAnimals, null);
            base.Keys.Add(Properties.Resources.Key_ProductionStage, null);
            base.Keys.Add(Properties.Resources.Key_StartWeight, ImperialUnitsOfMeasurement.Pounds);
            base.Keys.Add(Properties.Resources.Key_EndWeight, ImperialUnitsOfMeasurement.Pounds);

            base.Keys.Add(Properties.Resources.Key_DietAdditiveType, null);
            base.Keys.Add(Properties.Resources.Key_FeedIntake, ImperialUnitsOfMeasurement.PoundPerHeadPerDay);
            base.Keys.Add(Properties.Resources.Key_CrudeProtein, ImperialUnitsOfMeasurement.PoundsPerPound);
            base.Keys.Add(Properties.Resources.Key_AshContentOfDiet, ImperialUnitsOfMeasurement.PoundsPerPound);
            base.Keys.Add(Properties.Resources.Key_Forage, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_TDN, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_Starch, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_Fat, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_ME, ImperialUnitsOfMeasurement.BritishThermalUnitPerPound);
            base.Keys.Add(Properties.Resources.Key_NDF, ImperialUnitsOfMeasurement.PercentageDryMatter);
            base.Keys.Add(Properties.Resources.Key_VolatileSolidAdjusted, ImperialUnitsOfMeasurement.PoundsPerPound);
            base.Keys.Add(Properties.Resources.Key_NitrogenExcretionAdjusted, ImperialUnitsOfMeasurement.PoundsPerPound);

            base.Keys.Add(Properties.Resources.Key_HousingType, null);
            base.Keys.Add(Properties.Resources.Key_ActivityCoefficientOfFeedingSituation, ImperialUnitsOfMeasurement.BritishThermalUnitPerDayPerPound);
            base.Keys.Add(Properties.Resources.Key_CFTemp, ImperialUnitsOfMeasurement.BritishThermalUnitPerDayPerPound);
            base.Keys.Add(Properties.Resources.Key_UserDefinedBeddingRate, null);
            base.Keys.Add(Properties.Resources.Key_TotalCarbonKilogramsDryMatterForBedding, null);
            base.Keys.Add(Properties.Resources.Key_TotalNitrogenKilogramsDryMatterForBedding, null);
            base.Keys.Add(Properties.Resources.Key_MoistureContentOfBeddingMaterial, null);

            base.Keys.Add(Properties.Resources.Key_MethaneConversionFactorOfManure, ImperialUnitsOfMeasurement.PoundsMethanePerPoundMethane);
            base.Keys.Add(Properties.Resources.Key_MethaneProducingCapacityOfManure, null);
            base.Keys.Add(Properties.Resources.Key_N2ODirectEmissionFactor, ImperialUnitsOfMeasurement.PoundsN2ONPerPoundN);
            base.Keys.Add(Properties.Resources.Key_EmissionFactorVolatilization, null);
            base.Keys.Add(Properties.Resources.Key_VolatilizationFraction, null);
            base.Keys.Add(Properties.Resources.Key_EmissionFactorLeaching, null);
            base.Keys.Add(Properties.Resources.Key_FractionLeaching, null);
            base.Keys.Add(Properties.Resources.Key_AshContent, null);
            base.Keys.Add(Properties.Resources.Key_VolatileSolidsExcretion, ImperialUnitsOfMeasurement.PoundsPerPound);
            base.Keys.Add(Properties.Resources.Key_YearlyEntericMethaneRate, ImperialUnitsOfMeasurement.PoundPerHeadPerYear);
            base.Keys.Add(Properties.Resources.Key_ManureStateType, null);
        }

        #endregion
    }
}
