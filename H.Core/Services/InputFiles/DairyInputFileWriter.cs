using System.Collections.Generic;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Writes the inputs of a dairy cattle component as the contents of an input file
    /// </summary>
    public class DairyInputFileWriter : AnimalInputFileWriterBase
    {
        #region Public Methods

        public override AnimalKeyBase GetHeaders()
        {
            return new DairyCattleKeys();
        }

        #endregion

        #region Private Methods

        protected override void PopulateRowData(AnimalComponentBase component, AnimalGroup animalGroup, ManagementPeriod managementPeriod, List<InputCell> row)
        {
            row.Add(InputCell.From(component.Name));
            row.Add(InputCell.From(component.GetType()));
            row.Add(InputCell.From(animalGroup.Name));
            row.Add(InputCell.From(animalGroup.GroupType));

            row.Add(InputCell.From(managementPeriod.Name));
            row.Add(InputCell.From(managementPeriod.Start, "d"));
            row.Add(InputCell.From(managementPeriod.Duration.Days));
            row.Add(InputCell.From(managementPeriod.NumberOfAnimals));
            row.Add(InputCell.From(managementPeriod.ProductionStage));
            row.Add(InputCell.From(managementPeriod.NumberOfYoungAnimals));
            row.Add(InputCell.From(animalGroup.GroupPairingNumber));

            row.Add(InputCell.From(managementPeriod.StartWeight, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.EndWeight, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.PeriodDailyGain, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.MilkProduction, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.MilkFatContent, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.MilkProteinContentAsPercentage, DoubleFormat));

            row.Add(InputCell.From(managementPeriod.DietAdditive));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.MethaneConversionFactor, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.MethaneConversionFactorAdjustment, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.DailyDryMatterFeedIntakeOfFeed, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.CrudeProtein, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.Ash, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.Forage, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.TotalDigestibleNutrient, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.Starch, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.Fat, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.MetabolizableEnergy, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.Ndf, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.VolatileSolidsAdjustmentFactorForDiet, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.NitrogenExcretionAdjustFactorForDiet, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.SelectedDiet.DietaryNetEnergyConcentration, DoubleFormat));

            row.Add(InputCell.From(managementPeriod.GainCoefficient, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.GainCoefficientA, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.GainCoefficientB, DoubleFormat));

            row.Add(InputCell.From(managementPeriod.HousingDetails.HousingType));
            row.Add(InputCell.From(managementPeriod.HousingDetails.ActivityCeofficientOfFeedingSituation, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.BaselineMaintenanceCoefficient, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.UserDefinedBeddingRate, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.TotalCarbonKilogramsDryMatterForBedding, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.TotalNitrogenKilogramsDryMatterForBedding, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.MoistureContentOfBeddingMaterial, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.IndoorHousingTemperature, DoubleFormat));

            row.Add(InputCell.From(managementPeriod.ManureDetails.MethaneConversionFactor, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.N2ODirectEmissionFactor, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.EmissionFactorVolatilization, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.VolatilizationFraction, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.EmissionFactorLeaching, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.LeachingFraction, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.AshContentOfManure, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.MethaneProducingCapacityOfManure, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.FractionOfOrganicNitrogenImmobilized, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.FractionOfOrganicNitrogenNitrified, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.FractionOfOrganicNitrogenMineralized, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.ManureDetails.StateType));
            row.Add(InputCell.From(managementPeriod.ManureDetails.AmmoniaEmissionFactorForManureStorage, DoubleFormat));
            row.Add(InputCell.From(managementPeriod.HousingDetails.UseCustomIndoorHousingTemperature));
        }

        #endregion
    }
}
