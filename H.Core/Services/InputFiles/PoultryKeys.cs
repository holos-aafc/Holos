using H.Core.Enumerations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{
    public class PoultryKeys : AnimalKeyBase, IComponentKeys
    {
        #region Constructors

        public PoultryKeys() :base()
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

            base.Keys.Add(Properties.Resources.Key_HousingType, null);
            base.Keys.Add(Properties.Resources.Key_PastureLocation, null);
            base.Keys.Add(Properties.Resources.Key_ManureStateType, null);
            base.Keys.Add(Properties.Resources.Key_YearlyManureMethaneRate, ImperialUnitsOfMeasurement.PoundPerHeadPerYear);
            base.Keys.Add(Properties.Resources.Key_YearlyNitrogenExcretionRate, ImperialUnitsOfMeasurement.PoundPerHeadPerYear);
            base.Keys.Add(Properties.Resources.Key_YearlyEntericMethaneRate, ImperialUnitsOfMeasurement.PoundPerHeadPerYear);
            base.Keys.Add(Properties.Resources.Key_N2ODirectEmissionFactor, ImperialUnitsOfMeasurement.PoundsN2ONPerPoundN);
            base.Keys.Add(Properties.Resources.Key_VolatilizationFraction, null);
            base.Keys.Add(Properties.Resources.Key_MethaneProducingCapacityOfManure, null);
            base.Keys.Add(Properties.Resources.Key_VolatileSolids, null);
            base.Keys.Add(Properties.Resources.Key_ManureExcretionRate, null);
            base.Keys.Add(Properties.Resources.Key_FractionOfCarbonInManure, null);
            base.Keys.Add(Properties.Resources.Key_FractionOfNitrogenInManure, null);
            base.Keys.Add(Properties.Resources.Key_MethaneConversionFactorOfManure, null);
            base.Keys.Add(Properties.Resources.Key_DailyTanExcretion, null);
            base.Keys.Add(Properties.Resources.Key_AmmoniaEmissionFactorForManureStorage, null);
            base.Keys.Add(Properties.Resources.Key_EmissionFactorVolatilization, null);
            base.Keys.Add(Properties.Resources.Key_FractionLeaching, null);
            base.Keys.Add(Properties.Resources.Key_EmissionFactorLeaching, null);
            base.Keys.Add(Properties.Resources.Key_DailyManureMethaneEmissionRate, null);
        }

        #endregion
    }
}
