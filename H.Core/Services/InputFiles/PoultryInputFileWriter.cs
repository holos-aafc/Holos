using System.Collections.Generic;
using System.Globalization;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Writes the inputs of a poultry component as the contents of an input file
    /// </summary>
    public class PoultryInputFileWriter : AnimalInputFileWriterBase
    {
        #region Public Methods

        public override AnimalKeyBase GetHeaders()
        {
            return new PoultryKeys();
        }

        #endregion

        #region Private Methods

        protected override void PopulateRowData(AnimalComponentBase component, AnimalGroup animalGroup, ManagementPeriod managementPeriod, List<string> row)
        {
            row.Add(component.Name);
            row.Add(component.GetType().ToString());
            row.Add(animalGroup.Name);
            row.Add(animalGroup.GroupType.ToString());

            row.Add(managementPeriod.Name);
            row.Add(managementPeriod.Start.ToString("d"));
            row.Add(managementPeriod.Duration.Days.ToString());
            row.Add(managementPeriod.NumberOfAnimals.ToString());
            row.Add(managementPeriod.ProductionStage.ToString());

            row.Add(managementPeriod.HousingDetails.HousingType.ToString());
            if (managementPeriod.HousingDetails.PastureLocation != null)
            {
                row.Add(managementPeriod.HousingDetails.PastureLocation.Guid.ToString());
            }
            else
            {
                row.Add(InputFileConstants.NotApplicable);
            }
            row.Add(managementPeriod.ManureDetails.StateType.ToString());
            row.Add(managementPeriod.ManureDetails.YearlyManureMethaneRate.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.NitrogenExretionRate.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.YearlyEntericMethaneRate.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.N2ODirectEmissionFactor.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.VolatilizationFraction.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.MethaneProducingCapacityOfManure.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.VolatileSolids.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.ManureExcretionRate.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.FractionOfCarbonInManure.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.FractionOfNitrogenInManure.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.MethaneConversionFactor.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.DailyTanExcretion.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.AmmoniaEmissionFactorForManureStorage.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.EmissionFactorVolatilization.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.LeachingFraction.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.EmissionFactorLeaching.ToString(CultureInfo.InvariantCulture));
            row.Add(managementPeriod.ManureDetails.DailyManureMethaneEmissionRate.ToString(CultureInfo.InvariantCulture));
        }

        #endregion
    }
}
