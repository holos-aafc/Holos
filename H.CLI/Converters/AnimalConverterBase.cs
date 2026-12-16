using System;
using H.Core.Services.InputFiles;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using H.CLI.UserInput;
using System.Text;
using H.CLI.Interfaces;
using H.CLI.TemporaryComponentStorage;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.LandManagement.Fields;
using H.Core.Providers.Feed;

namespace H.CLI.Converters
{
    public abstract class AnimalConverterBase
    {
        #region Fields

        protected readonly ComponentConverterHandler _componentConverterHandler = new ComponentConverterHandler();

        #endregion

        #region Properties

        public List<ComponentBase> Components { get; set; } = new List<ComponentBase>();

        #endregion

        #region Abstract Methods

        /// <summary>
        /// Writes the input file of the type of animal component this converter reads
        /// </summary>
        protected abstract AnimalInputFileWriterBase Writer { get; }

        #endregion

        #region Public Methods

        public AnimalKeyBase GetHeaders()
        {
            return this.Writer.GetHeaders();
        }

        public string SetTemplateCSVFileBasedOnExportedFarm(
           string path,
           ComponentBase component,
           bool writeToPath = true)
        {
            var fileContents = this.Writer.BuildFileContents((AnimalComponentBase)component, CLILanguageConstants.Delimiter);

            var filePath = path + @"\" + component.Name + CLILanguageConstants.DefaultInputFileExtension;
            if (writeToPath)
            {
                File.WriteAllText(filePath, fileContents, Encoding.UTF8);
            }

            return fileContents;
        }

        protected ManagementPeriod BuildManagementPeriod<T>(AnimalGroup animalGroup, T inputRow) where T : AnimalTemporaryInputBase
        {
            var managementPeriod = new ManagementPeriod
            {
                Name = inputRow.ManagementPeriodName,
                AnimalGroupGuid = animalGroup.Guid,
                AnimalType = animalGroup.GroupType,
                Start = inputRow.ManagementPeriodStartDate,
                NumberOfDays = inputRow.ManagementPeriodDays,
                NumberOfAnimals = inputRow.NumberOfAnimals,
                NumberOfYoungAnimals = inputRow.NumberOfYoungAnimals,
                StartWeight = inputRow.StartWeight,
                AnimalsAreMilkFedOnly = inputRow.AnimalsAreMilkFedOnly,
                EndWeight = inputRow.EndWeight,
                PeriodDailyGain = inputRow.AverageDailyGain,
                DietAdditive = inputRow.DietAdditiveType,
                WoolProduction = inputRow.WoolProduction,
                EnergyRequiredForWool = inputRow.EnergyRequiredToProduceWool,
                EnergyRequiredForMilk = inputRow.EnergyRequiredToProduceMilk,
                GainCoefficient = inputRow.GainCoefficient,
                GainCoefficientA = inputRow.GainCoefficientA,
                GainCoefficientB = inputRow.GainCoefficientB,
                MilkProduction = inputRow.MilkProduction,
                MilkFatContent = inputRow.MilkFatContent,
                MilkProteinContentAsPercentage = inputRow.MilkProteinContentAsPercentage,
                ProductionStage = inputRow.ProductionStage,
            };

            return managementPeriod;
        }

        protected virtual HousingDetails BuildHousingDetails<T>(T inputRow) where T : AnimalTemporaryInputBase
        {
            var housingDetails = new HousingDetails()
            {
                HousingType = inputRow.HousingType,
                ActivityCeofficientOfFeedingSituation = inputRow.ActivityCoefficientOfFeedingSituation,
                BaselineMaintenanceCoefficient = inputRow.MaintenanceCoefficient,
                UserDefinedBeddingRate = inputRow.UserDefinedBeddingRate,
                TotalCarbonKilogramsDryMatterForBedding = inputRow.TotalCarbonKilogramsDryMatterForBedding,
                MoistureContentOfBeddingMaterial = inputRow.MoistureContentOfBeddingMaterial,
                TotalNitrogenKilogramsDryMatterForBedding = inputRow.TotalNitrogenKilogramsDryMatterForBedding,
                IndoorHousingTemperature = inputRow.IndoorBarnTemperature,
                UseCustomIndoorHousingTemperature = inputRow.UseCustomIndoorHousingTemperature,
            };

            var pastureLocation = new FieldSystemComponent();
            Guid result;
            var success = Guid.TryParse(inputRow.PastureLocation, out result);
            if (success)
            {
                pastureLocation.Guid = result;
            }
            else
            {
                pastureLocation = null;
            }

            housingDetails.PastureLocation = pastureLocation;
            
            return housingDetails;
        }

        protected virtual ManureDetails BuildManureDetails<T>(T inputRow) where T : AnimalTemporaryInputBase
        {
            var manureDetails = new ManureDetails
            {
                N2ODirectEmissionFactor = inputRow.N2ODirectEmissionFactor,
                VolatilizationFraction = inputRow.VolatilizationFraction,
                YearlyEntericMethaneRate = inputRow.YearlyEntericMethaneRate,
                YearlyManureMethaneRate = inputRow.YearlyManureMethaneRate,
                NitrogenExretionRate = inputRow.YearlyNitrogenExcretionRate,
                DailyManureMethaneEmissionRate = inputRow.DailyManureMethaneEmissionRate,
                MethaneProducingCapacityOfManure = inputRow.MethaneProducingCapacityOfManure,
                MethaneConversionFactor = inputRow.MethaneConversionFactorOfManure,
                EmissionFactorVolatilization = inputRow.EmissionFactorVolatilization,
                EmissionFactorLeaching = inputRow.EmissionFactorLeaching,
                LeachingFraction = inputRow.FractionLeaching,
                AshContentOfManure = inputRow.AshContent,
                VolatileSolidExcretion = inputRow.VolatileSolidsExcretion,
                VolatileSolids = inputRow.VolatileSolids,
                ManureExcretionRate = inputRow.ManureExcretionRate,
                FractionOfCarbonInManure = inputRow.FractionOfCarbonInManure,
                FractionOfNitrogenInManure = inputRow.FractionOfNitrogenInManure,
                FractionOfOrganicNitrogenImmobilized = inputRow.FractionOfOrganicNitrogenImmobilized,
                FractionOfOrganicNitrogenNitrified = inputRow.FractionOfOrganicNitrogenNitrified,
                FractionOfOrganicNitrogenMineralized = inputRow.FractionOfOrganicNitrogenMineralized,
                StateType = inputRow.ManureStateType,
                AmmoniaEmissionFactorForManureStorage = inputRow.AmmoniaEmissionFactorForManureStorage,
                DailyTanExcretion = inputRow.DailyTanExcretion,
            };

            return manureDetails;
        }

        protected virtual Diet BuildDiet<T>(T inputRow) where  T : AnimalTemporaryInputBase
        {
            var diet = new Diet()
            {
                Name = inputRow.DietName,
                CrudeProtein = inputRow.CrudeProtein,
                Forage = inputRow.Forage,
                TotalDigestibleNutrient = inputRow.TDN,
                Starch = inputRow.Starch,
                Fat = inputRow.Fat,
                DailyDryMatterFeedIntakeOfFeed = inputRow.FeedIntake,
                Ash = inputRow.AshContentOfDiet,
                MetabolizableEnergy = inputRow.ME,
                Ndf = inputRow.NDF,
                MethaneConversionFactor = inputRow.MethaneConversionFactorOfDiet,
                MethaneConversionFactorAdjustment = inputRow.MethaneConversionFactorAdjusted,
                NitrogenExcretionAdjustFactorForDiet = inputRow.NitrogenExcretionAdjusted,
                VolatileSolidsAdjustmentFactorForDiet = inputRow.VolatileSolidAdjusted,
                DietaryNetEnergyConcentration = inputRow.DietaryNetEnergyConcentration,
            };

            return diet;
        }

        protected virtual AnimalGroup BuildAnimalGroup<T>(IGrouping<string, T> inputRows) where T : AnimalTemporaryInputBase
        {
            var animalGroup = new AnimalGroup();

            foreach (var inputRow in inputRows)
            {
                animalGroup.Name = inputRow.GroupName;
                animalGroup.GroupType = inputRow.GroupType;
                animalGroup.GroupPairingNumber = inputRow.GroupPairingNumber;

                var managementPeriod = this.BuildManagementPeriod(animalGroup, inputRow);
                managementPeriod.ManureDetails = this.BuildManureDetails(inputRow);
                managementPeriod.SelectedDiet = this.BuildDiet(inputRow);
                managementPeriod.HousingDetails = this.BuildHousingDetails(inputRow);

                animalGroup.ManagementPeriods.Add(managementPeriod);
            }

            return animalGroup;
        }

        protected AnimalComponentBase BuildComponent<T>(List<IComponentTemporaryInput> inputFile) where T : AnimalTemporaryInputBase
        {
            var componentType = inputFile.First().ComponentType.ToString();
            var component = _componentConverterHandler.GetAnimalComponentFromComponentTypeString(componentType);
            component.Name = inputFile.First().Name;

            component.Guid = Guid.NewGuid();
            component.IsInitialized = true;

            // Need to group input rows (by animal group name) so that all management periods belonging to an animal group get assigned to that same group
            var inputRowsGroupedByAnimalGroup = inputFile.Cast<T>().GroupBy(inputRow => inputRow.GroupName);
            foreach (var animalGroupRow in inputRowsGroupedByAnimalGroup)
            {
                var animalGroup = this.BuildAnimalGroup<T>(animalGroupRow);
                component.Groups.Add(animalGroup);
            }

            return component;
        }

        public virtual List<List<string>> BuildStringManagementRow(AnimalComponentBase component)
        {
            return this.Writer.BuildRows(component);
        }

        #endregion
    }
}