using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using H.Core.Emissions.Results;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.Animals.Beef;
using H.Core.Models.Animals.Dairy;
using H.Core.Providers.Feed;
using H.Core.Services.Animals;
using H.Core.Services.Initialization.Animals;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace H.Core.Test.Services.Animals
{
    /// <summary>
    /// A management period whose end weight is below its start weight, with no daily gain entered, gives a negative
    /// average daily gain. The animals are treated as not gaining weight, so every daily result for the period is a
    /// number and there is no energy or protein for gain.
    /// </summary>
    [TestClass]
    public class GrowingAnimalsLosingWeightTest
    {
        #region Tests

        [TestMethod]
        public void ABeefPeriodWhoseAnimalsLoseWeightHasNumericResults()
        {
            var managementPeriod = BuildPeriod(AnimalType.BeefBackgrounderSteer, AnimalType.BeefBackgrounder, startWeight: 110, endWeight: 100);
            var component = new BackgroundingComponent();

            var dailyEmissions = CalculateDailyEmissions(new BeefCattleResultsService(), component, managementPeriod);

            AssertAllAreNumbers(dailyEmissions);
            AssertNoGain(dailyEmissions);
        }

        [TestMethod]
        public void ADairyPeriodWhoseAnimalsLoseWeightHasNumericResults()
        {
            var managementPeriod = BuildPeriod(AnimalType.DairyHeifers, AnimalType.DairyHeifers, startWeight: 330, endWeight: 320);
            var component = new DairyComponent();

            var dailyEmissions = CalculateDailyEmissions(new DairyCattleResultsService(), component, managementPeriod);

            AssertAllAreNumbers(dailyEmissions);
            AssertNoGain(dailyEmissions);
        }

        #endregion

        #region Helpers

        private static ManagementPeriod BuildPeriod(AnimalType groupType, AnimalType dietType, double startWeight, double endWeight)
        {
            var managementPeriod = new ManagementPeriod
            {
                AnimalType = groupType,
                Start = new DateTime(2025, 10, 11),
                End = new DateTime(2025, 11, 15),
                NumberOfAnimals = 10,
                StartWeight = startWeight,
                EndWeight = endWeight,
                PeriodDailyGain = 0,
                SelectedDiet = new DietProvider().GetDiets().First(x => x.AnimalType == dietType),
            };

            // Net energy for gain is only calculated when the period has a gain coefficient
            new AnimalInitializationService().InitializeGainCoefficient(managementPeriod);
            Assert.IsTrue(managementPeriod.GainCoefficient > 0);

            return managementPeriod;
        }

        private static List<GroupEmissionsByDay> CalculateDailyEmissions(AnimalResultsServiceBase resultsService, AnimalComponentBase component, ManagementPeriod managementPeriod)
        {
            var animalGroup = new AnimalGroup
            {
                GroupType = managementPeriod.AnimalType,
                ManagementPeriods = new ObservableCollection<ManagementPeriod> { managementPeriod },
            };

            component.IsInitialized = true;
            component.Groups = new ObservableCollection<AnimalGroup> { animalGroup };

            var results = resultsService.CalculateResultsForComponent(component, new Farm());

            var dailyEmissions = results.SelectMany(x => x.GroupEmissionsByMonths)
                                        .SelectMany(x => x.DailyEmissions)
                                        .ToList();

            Assert.AreEqual(36, dailyEmissions.Count, "the period runs from October 11 to November 15");

            return dailyEmissions;
        }

        private static void AssertNoGain(List<GroupEmissionsByDay> dailyEmissions)
        {
            Assert.IsTrue(dailyEmissions.All(x => x.AverageDailyGain < 0), "the weights should give a negative daily gain");
            Assert.IsTrue(dailyEmissions.All(x => x.NetEnergyForGain == 0), "net energy for gain");
            Assert.IsTrue(dailyEmissions.All(x => x.RetainedEnergy == 0), "retained energy");
            Assert.IsTrue(dailyEmissions.All(x => x.ProteinRetainedForGain == 0), "protein retained for gain");
        }

        private static void AssertAllAreNumbers(List<GroupEmissionsByDay> dailyEmissions)
        {
            var results = new Dictionary<string, Func<GroupEmissionsByDay, double>>
            {
                { nameof(GroupEmissionsByDay.NetEnergyForGain), x => x.NetEnergyForGain },
                { nameof(GroupEmissionsByDay.RetainedEnergy), x => x.RetainedEnergy },
                { nameof(GroupEmissionsByDay.ProteinRetainedForGain), x => x.ProteinRetainedForGain },
                { nameof(GroupEmissionsByDay.NitrogenExcretionRate), x => x.NitrogenExcretionRate },
                { nameof(GroupEmissionsByDay.AmountOfNitrogenExcreted), x => x.AmountOfNitrogenExcreted },
                { nameof(GroupEmissionsByDay.GrossEnergyIntake), x => x.GrossEnergyIntake },
                { nameof(GroupEmissionsByDay.EntericMethaneEmission), x => x.EntericMethaneEmission },
            };

            var notNumbers = results.Where(result => dailyEmissions.Any(day => double.IsNaN(result.Value(day)) || double.IsInfinity(result.Value(day))))
                                    .Select(result => result.Key)
                                    .ToList();

            Assert.AreEqual(0, notNumbers.Count, "not a number: " + string.Join(", ", notNumbers));
        }

        #endregion
    }
}
