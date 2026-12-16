using System.Collections.Generic;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Writes the inputs of a sheep component as the contents of an input file
    /// </summary>
    public class SheepInputFileWriter : AnimalInputFileWriterBase
    {
        #region Public Methods

        public override AnimalKeyBase GetHeaders()
        {
            return new SheepKeys();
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
            row.Add(animalGroup.GroupPairingNumber.ToString());
            row.Add(managementPeriod.Start.ToString("d"));
            row.Add(managementPeriod.Duration.Days.ToString());
            row.Add(managementPeriod.NumberOfAnimals.ToString());
            row.Add(managementPeriod.ProductionStage.ToString());

            row.Add(managementPeriod.NumberOfYoungAnimals.ToString());
            row.Add(managementPeriod.StartWeight.ToString(DoubleFormat));
            row.Add(managementPeriod.EndWeight.ToString(DoubleFormat));
            row.Add(managementPeriod.PeriodDailyGain.ToString(DoubleFormat));
            row.Add(managementPeriod.EnergyRequiredForWool.ToString(DoubleFormat));
            row.Add(managementPeriod.WoolProduction.ToString(DoubleFormat));
            row.Add(managementPeriod.EnergyRequiredForMilk.ToString(DoubleFormat));

            row.Add(managementPeriod.DietAdditive.ToString());
            row.Add(managementPeriod.SelectedDiet.MethaneConversionFactor.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.MethaneConversionFactorAdjustment.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.DailyDryMatterFeedIntakeOfFeed.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.CrudeProtein.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.Forage.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.TotalDigestibleNutrient.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.Ash.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.Starch.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.Fat.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.MetabolizableEnergy.ToString(DoubleFormat));
            row.Add(managementPeriod.SelectedDiet.Ndf.ToString(DoubleFormat));

            row.Add(managementPeriod.GainCoefficientA.ToString(DoubleFormat));
            row.Add(managementPeriod.GainCoefficientB.ToString(DoubleFormat));

            row.Add(managementPeriod.HousingDetails.HousingType.ToString());
            row.Add(managementPeriod.HousingDetails.ActivityCeofficientOfFeedingSituation.ToString(DoubleFormat));
            row.Add(managementPeriod.HousingDetails.BaselineMaintenanceCoefficient.ToString(DoubleFormat));
            row.Add(managementPeriod.HousingDetails.UserDefinedBeddingRate.ToString(DoubleFormat));
            row.Add(managementPeriod.HousingDetails.TotalCarbonKilogramsDryMatterForBedding.ToString(DoubleFormat));
            row.Add(managementPeriod.HousingDetails.TotalNitrogenKilogramsDryMatterForBedding.ToString(DoubleFormat));
            row.Add(managementPeriod.HousingDetails.MoistureContentOfBeddingMaterial.ToString(DoubleFormat));
            if (managementPeriod.HousingDetails.PastureLocation != null)
            {
                row.Add(managementPeriod.HousingDetails.PastureLocation.Guid.ToString());
            }
            else
            {
                row.Add(InputFileConstants.NotApplicable);
            }

            row.Add(managementPeriod.ManureDetails.StateType.ToString());
            row.Add(managementPeriod.ManureDetails.MethaneConversionFactor.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.N2ODirectEmissionFactor.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.EmissionFactorVolatilization.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.VolatilizationFraction.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.EmissionFactorLeaching.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.LeachingFraction.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.AshContentOfManure.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.MethaneProducingCapacityOfManure.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.ManureExcretionRate.ToString(DoubleFormat));
            row.Add(managementPeriod.ManureDetails.FractionOfCarbonInManure.ToString(DoubleFormat));
        }

        #endregion
    }
}
