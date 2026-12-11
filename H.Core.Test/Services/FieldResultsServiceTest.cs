#region Imports

using H.Core.Calculators.Carbon;
using H.Core.Calculators.Nitrogen;
using H.Core.Emissions.Results;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.Animals.Beef;
using H.Core.Models.LandManagement.Fields;
using H.Core.Providers;
using H.Core.Providers.Climate;
using H.Core.Providers.Evapotranspiration;
using H.Core.Providers.Fertilizer;
using H.Core.Providers.Precipitation;
using H.Core.Providers.Soil;
using H.Core.Services.Animals;
using H.Core.Services.LandManagement;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using H.Core.Providers.Feed;
using H.Core.Services;
using GroupEmissionsByDay = H.Core.Emissions.Results.GroupEmissionsByDay;

#endregion

namespace H.Core.Test.Services
{
    [TestClass]
    public partial class FieldResultsServiceTest : UnitTestBase
    {
        #region Fields

        private FieldResultsService _resultsService;
        private Mock<IAnimalService> _mockAnimalResultsService;
        private N2OEmissionFactorCalculator _n2OEmissionFactorCalculator;
        private ICBMSoilCarbonCalculator _iCbmSoilCarbonCalculator;
        private IPCCTier2SoilCarbonCalculator _ipccSoilCarbonCalculator;
        private IFieldComponentHelper _fieldComponentHelper;

        #endregion

        #region Initialization

        [ClassInitialize]
        public static void ClassInitialize(TestContext testContext)
        {
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
        }

        [TestInitialize]
        public void TestInitialize()
        {
            _mockAnimalResultsService = new Mock<IAnimalService>();

            _n2OEmissionFactorCalculator = new N2OEmissionFactorCalculator(_climateProvider);
            _iCbmSoilCarbonCalculator = new ICBMSoilCarbonCalculator(_climateProvider, _n2OEmissionFactorCalculator);
            _ipccSoilCarbonCalculator = new IPCCTier2SoilCarbonCalculator(_climateProvider, _n2OEmissionFactorCalculator);

            _resultsService = new FieldResultsService(_iCbmSoilCarbonCalculator, _ipccSoilCarbonCalculator, _n2OEmissionFactorCalculator, _initializationService);
            _resultsService.AnimalResultsService = _mockAnimalResultsService.Object;

            _fieldComponentHelper = new FieldComponentHelper();
        }

        [TestCleanup]
        public void TestCleanup()
        {
        }

        #endregion

        #region Tests

        #region CalculateEquilibriumYear Tests


        #endregion

        #region UpdatePercentageReturnsForPerennials Tests

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsSetReturnTo100PercentWhenYieldIs0()
        {
            // A harvested perennial (product is removed from the field) must keep its harvest-loss return default even
            // though it has a non-zero yield.
            var harvestedLegume = new CropViewItem()
                {CropType = CropType.TameLegume, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1000, Year = 1985};
            harvestedLegume.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed});

            var crops = new List<CropViewItem>()
            {
                new CropViewItem()
                    {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 0, Year = 1985},
                harvestedLegume,
                new CropViewItem() {CropType = CropType.Barley, PercentageOfProductYieldReturnedToSoil = 2},
            };

            _resultsService.UpdatePercentageReturnsForPerennials(
                viewItems: crops);

            Assert.AreEqual(100,
                crops.Single(x => x.CropType == CropType.TameGrass)
                    .PercentageOfProductYieldReturnedToSoil); // 100 because nothing was removed - no cut and no grazing
            Assert.AreEqual(2,
                crops.Single(x => x.CropType == CropType.Barley)
                    .PercentageOfProductYieldReturnedToSoil); // Unchanged since it is not a perennial
            Assert.AreEqual(35,
                crops.Single(x => x.CropType == CropType.TameLegume)
                    .PercentageOfProductYieldReturnedToSoil); // Unchanged since it has a harvest (product was removed)
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsDoesNotForce100JustBecauseTheYieldIsZero()
        {
            // A zero yield nearly always means Holos had no yield to assign - no Small Area Data for the crop and
            // location, a Custom field not filled in, an input file with no row for the year - not that nothing grew.
            // With a cut recorded, product plainly did leave the field, so the harvest loss decides the return.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 0, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(1985, 8, 1),
                ForageActivity = ForageActivities.Hayed,
                HarvestLossPercentage = 20,
            });

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(20, crop.PercentageOfProductYieldReturnedToSoil, 0.0001,
                "a recorded cut decides the return, not the absent yield");
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsStillReturns100ForAZeroYieldWithNothingRemoved()
        {
            // The other half: with no cut and no grazing the rule still applies, and a zero yield is one instance of it.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 0, Year = 1985};

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(100, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsSetsReturnTo100WhenNoHarvestAndNoGrazingWithNonZeroYield()
        {
            // Core of the fix: a perennial with a (non-zero) modelled or custom yield but no harvest operation and no
            // grazing animals has nothing removing product from the field, so all product stays and the percentage of
            // product returned to soil should be raised to 100% (not left at the 35% perennial default).
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(100, crop.PercentageOfProductYieldReturnedToSoil);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsUsesHayedHarvestLoss()
        {
            // A hayed (not grazed) perennial takes its returned-to-soil fraction from the harvest's "Harvest loss %".
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 40, AboveGroundBiomassDryWeight = 1000});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(40, crop.PercentageOfProductYieldReturnedToSoil);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsWeightsMultipleHayedHarvestLossesByBiomass()
        {
            // Two hayed cuts: (loss 30%, biomass 3000) and (loss 50%, biomass 1000).
            // Biomass-weighted: (30*3000 + 50*1000) / 4000 = 35  (a plain average would be 40, so this proves weighting).
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 99, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 6, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 30, AboveGroundBiomassDryWeight = 3000});
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 50, AboveGroundBiomassDryWeight = 1000});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(35, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsFallsBackToSimpleMeanWhenNoBiomass()
        {
            // Two hayed cuts with no biomass weights -> simple mean of (30, 50) = 40.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 99, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 6, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 30});
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 50});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(40, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsKeepsDefaultWhenHayedHarvestLossUninitialized()
        {
            // Guard: an uninitialized harvest loss (0) must not zero out the return - the existing default is kept.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 0, AboveGroundBiomassDryWeight = 1000});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(35, crop.PercentageOfProductYieldReturnedToSoil);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsIgnoresSilageHarvestLoss()
        {
            // Only hayed harvests are wired; a silage harvest's (placeholder) loss must NOT drive the return.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Silage, HarvestLossPercentage = 65, AboveGroundBiomassDryWeight = 1000});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(35, crop.PercentageOfProductYieldReturnedToSoil);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemCopiesFertilizerApplicationsRatherThanSharingThem()
        {
            // The loop mapped the item into a copy, stamped the copy with the target year, then added the ORIGINAL.
            // The stamp was applied to a discarded object and every year shared one instance, so editing a fertilizer
            // application in one year silently changed it in all of them.
            var source = new CropViewItem() {CropType = CropType.Wheat, Year = 2020};
            var fertilizerApplication = new FertilizerApplicationViewItem()
                {DateCreated = new DateTime(2020, 5, 15), AmountOfNitrogenApplied = 75};
            source.FertilizerApplicationViewItems.Add(fertilizerApplication);

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            var copied = mapped.FertilizerApplicationViewItems.Single();
            Assert.AreNotSame(fertilizerApplication, copied);
            Assert.AreEqual(1995, copied.DateCreated.Year);
            Assert.AreEqual(2020, fertilizerApplication.DateCreated.Year, "the source item must not be restamped");
        }

        [TestMethod]
        public void MapDetailsScreenViewItemCopiesDigestateApplicationsRatherThanSharingThem()
        {
            // Same defect as the fertilizer loop.
            var source = new CropViewItem() {CropType = CropType.Wheat, Year = 2020};
            var digestateApplication = new DigestateApplicationViewItem()
                {DateCreated = new DateTime(2020, 6, 10), AmountAppliedPerHectare = 40};
            source.DigestateApplicationViewItems.Add(digestateApplication);

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            var copied = mapped.DigestateApplicationViewItems.Single();
            Assert.AreNotSame(digestateApplication, copied);
            Assert.AreEqual(1995, copied.DateCreated.Year);
            Assert.AreEqual(2020, digestateApplication.DateCreated.Year, "the source item must not be restamped");
        }

        [TestMethod]
        public void HarvestRepeatsInEveryYearByDefault()
        {
            // The algorithm document builds the historical period from the management the user specifies once, so
            // repeating is the default and "this year only" is the exception. Farms saved before this property existed
            // deserialize without it and keep this default deliberately.
            Assert.IsTrue(new HarvestViewItem().RepeatsInEveryYear);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemCarriesARepeatingHarvestIntoOtherYears()
        {
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};
            source.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(2020, 8, 1),
                End = new DateTime(2020, 8, 2),
                ForageActivity = ForageActivities.Hayed,
                RepeatsInEveryYear = true,
            });

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            var copied = mapped.HarvestViewItems.Single();
            Assert.AreEqual(1995, copied.Start.Year, "the year has to land on Start - GetHayHarvestsByYear filters on it");
            Assert.AreEqual(1995, copied.End.Year);
            Assert.AreEqual(8, copied.Start.Month, "only the year changes; the cut keeps its day of the year");
        }

        [TestMethod]
        public void MapDetailsScreenViewItemDoesNotCarryAOneOffHarvestIntoAnotherYear()
        {
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};
            source.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(2020, 8, 1),
                End = new DateTime(2020, 8, 2),
                ForageActivity = ForageActivities.Hayed,
                RepeatsInEveryYear = false,
            });

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            Assert.AreEqual(0, mapped.HarvestViewItems.Count,
                "an empty collection is what 'there was no harvest that year' means downstream");
        }

        [TestMethod]
        public void MapDetailsScreenViewItemKeepsAOneOffHarvestInItsOwnYear()
        {
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};
            source.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(2020, 8, 1),
                End = new DateTime(2020, 8, 2),
                ForageActivity = ForageActivities.Hayed,
                RepeatsInEveryYear = false,
            });

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 2020);

            Assert.AreEqual(1, mapped.HarvestViewItems.Count);
            Assert.AreEqual(2020, mapped.HarvestViewItems.Single().Start.Year);
        }

        [TestMethod]
        public void EveryRepeatableActivityRepeatsByDefault()
        {
            // Repeating is the norm - the algorithm document builds the historical period from the management the user
            // specifies once. Items saved before these properties existed deserialize without them and keep this
            // default deliberately, so their results do not change.
            Assert.IsTrue(new HarvestViewItem().RepeatsInEveryYear);
            Assert.IsTrue(new ManureApplicationViewItem().RepeatsInEveryYear);
            Assert.IsTrue(new FertilizerApplicationViewItem().RepeatsInEveryYear);
            Assert.IsTrue(new DigestateApplicationViewItem().RepeatsInEveryYear);
            Assert.IsTrue(new HayImportViewItem().RepeatsInEveryYear);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemDoesNotCarryOneOffEntriesIntoAnotherYear()
        {
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};

            source.ManureApplicationViewItems.Add(new ManureApplicationViewItem()
                {DateOfApplication = new DateTime(2020, 4, 1), RepeatsInEveryYear = false});
            source.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem()
                {DateCreated = new DateTime(2020, 5, 15), RepeatsInEveryYear = false});
            source.DigestateApplicationViewItems.Add(new DigestateApplicationViewItem()
                {DateCreated = new DateTime(2020, 6, 10), RepeatsInEveryYear = false});
            source.HayImportViewItems.Add(new HayImportViewItem()
                {Date = new DateTime(2020, 7, 1), RepeatsInEveryYear = false});

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            Assert.AreEqual(0, mapped.ManureApplicationViewItems.Count);
            Assert.AreEqual(0, mapped.FertilizerApplicationViewItems.Count);
            Assert.AreEqual(0, mapped.DigestateApplicationViewItems.Count);
            Assert.AreEqual(0, mapped.HayImportViewItems.Count);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemKeepsOneOffEntriesInTheirOwnYear()
        {
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};

            source.ManureApplicationViewItems.Add(new ManureApplicationViewItem()
                {DateOfApplication = new DateTime(2020, 4, 1), RepeatsInEveryYear = false});
            source.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem()
                {DateCreated = new DateTime(2020, 5, 15), RepeatsInEveryYear = false});
            source.DigestateApplicationViewItems.Add(new DigestateApplicationViewItem()
                {DateCreated = new DateTime(2020, 6, 10), RepeatsInEveryYear = false});
            source.HayImportViewItems.Add(new HayImportViewItem()
                {Date = new DateTime(2020, 7, 1), RepeatsInEveryYear = false});

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 2020);

            Assert.AreEqual(1, mapped.ManureApplicationViewItems.Count);
            Assert.AreEqual(1, mapped.FertilizerApplicationViewItems.Count);
            Assert.AreEqual(1, mapped.DigestateApplicationViewItems.Count);
            Assert.AreEqual(1, mapped.HayImportViewItems.Count);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemKeepsSingleYearFertilizerAndDigestateWithoutRelyingOnDateCreated()
        {
            // Fertilizer and digestate carry no management date. DateCreated is a creation timestamp that defaults to
            // DateTime.MinValue, so keying off its year excluded a single-year entry from every year INCLUDING its own.
            // They belong to the year of the crop item they were entered against.
            var source = new CropViewItem() {CropType = CropType.Wheat, Year = 2026};

            source.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem()
                {AmountOfNitrogenApplied = 500, RepeatsInEveryYear = false});
            source.DigestateApplicationViewItems.Add(new DigestateApplicationViewItem()
                {AmountAppliedPerHectare = 40, RepeatsInEveryYear = false});

            Assert.AreEqual(1, source.FertilizerApplicationViewItems[0].DateCreated.Year,
                "guards against the assumption this test exists to prevent: DateCreated is not a management date");

            var ownYear = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 2026);
            Assert.AreEqual(1, ownYear.FertilizerApplicationViewItems.Count, "kept in the year it was entered against");
            Assert.AreEqual(1, ownYear.DigestateApplicationViewItems.Count);

            var otherYear = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);
            Assert.AreEqual(0, otherYear.FertilizerApplicationViewItems.Count, "not carried into any other year");
            Assert.AreEqual(0, otherYear.DigestateApplicationViewItems.Count);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemCarriesRepeatingEntriesIntoOtherYears()
        {
            // Regression guard for the default: every collection still reaches a year it was not entered in.
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};

            source.ManureApplicationViewItems.Add(new ManureApplicationViewItem() {DateOfApplication = new DateTime(2020, 4, 1)});
            source.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem() {DateCreated = new DateTime(2020, 5, 15)});
            source.DigestateApplicationViewItems.Add(new DigestateApplicationViewItem() {DateCreated = new DateTime(2020, 6, 10)});
            source.HayImportViewItems.Add(new HayImportViewItem() {Date = new DateTime(2020, 7, 1)});

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            Assert.AreEqual(1, mapped.ManureApplicationViewItems.Count);
            Assert.AreEqual(1, mapped.FertilizerApplicationViewItems.Count);
            Assert.AreEqual(1, mapped.DigestateApplicationViewItems.Count);
            Assert.AreEqual(1, mapped.HayImportViewItems.Count);
        }

        [TestMethod]
        public void MapDetailsScreenViewItemCopiesEveryCollectionRatherThanSharingInstances()
        {
            // Guard for all six collections at once: no generated year may share an instance with the source, or an
            // edit in one year leaks into every other year.
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2020};
            var manure = new ManureApplicationViewItem() {DateOfApplication = new DateTime(2020, 4, 1)};
            var harvest = new HarvestViewItem() {Start = new DateTime(2020, 8, 1), ForageActivity = ForageActivities.Hayed};
            var grazing = new GrazingViewItem() {Start = new DateTime(2020, 6, 1)};
            var hayImport = new HayImportViewItem() {Date = new DateTime(2020, 7, 1)};
            var fertilizer = new FertilizerApplicationViewItem() {DateCreated = new DateTime(2020, 5, 15)};
            var digestate = new DigestateApplicationViewItem() {DateCreated = new DateTime(2020, 6, 10)};

            source.ManureApplicationViewItems.Add(manure);
            source.HarvestViewItems.Add(harvest);
            source.GrazingViewItems.Add(grazing);
            source.HayImportViewItems.Add(hayImport);
            source.FertilizerApplicationViewItems.Add(fertilizer);
            source.DigestateApplicationViewItems.Add(digestate);

            var mapped = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            Assert.AreNotSame(manure, mapped.ManureApplicationViewItems.Single());
            Assert.AreNotSame(harvest, mapped.HarvestViewItems.Single());
            Assert.AreNotSame(grazing, mapped.GrazingViewItems.Single());
            Assert.AreNotSame(hayImport, mapped.HayImportViewItems.Single());
            Assert.AreNotSame(fertilizer, mapped.FertilizerApplicationViewItems.Single());
            Assert.AreNotSame(digestate, mapped.DigestateApplicationViewItems.Single());
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsSetsReturnFromGrazingUtilization()
        {
            // Grazed: what stays on the field is what the animals did not eat. 60% utilization leaves 40% returned.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 6, 1), Utilization = 60});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(40, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsAveragesGrazingUtilization()
        {
            // Two grazing periods: the returned fraction comes from the average utilization (50 and 70 -> 60 -> 40%).
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 6, 1), Utilization = 50});
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 8, 1), Utilization = 70});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(40, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsGrazingTakesPrecedenceOverHarvestLoss()
        {
            // Grazed and hayed in the same year: utilization describes the whole standing crop, so it wins over the
            // hayed harvest's loss percentage.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 25, AboveGroundBiomassDryWeight = 1000});
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 6, 1), Utilization = 60});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(40, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsKeepsDefaultWhenGrazingUtilizationUninitialized()
        {
            // Guard mirroring the harvest-loss case: an uninitialized utilization (0) must not silently mean "100%
            // returned" - the existing default is kept instead.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 6, 1), Utilization = 0});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(35, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsIgnoresGrazingFromAnotherYear()
        {
            // The utilization average is scoped to the item's own year, matching the condition that selects this branch.
            // Grazing in 1984 with a hayed harvest in 1985 must take the harvest-loss route, not the grazing route.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, HarvestLossPercentage = 25, AboveGroundBiomassDryWeight = 1000});
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1984, 6, 1), Utilization = 60});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(25, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestSetsYieldFromHayedHarvest()
        {
            // Custom + hay/forage perennial. The bale dry matter is re-expressed on the crop's moisture basis, because
            // the pipeline multiplies Yield by (1 - crop moisture): 17000 kg DM over 10 ha = 1700 kg DM/ha, and at 80%
            // crop moisture that is a standing-crop yield of 1700 / 0.2 = 8500 kg/ha.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.8};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 17000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(8500, crop.Yield, 0.0001);
            Assert.AreEqual(1700, crop.DryYield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestSumsMultipleCuts()
        {
            // Two cuts (12000 + 8000 = 20000 kg DM) over 10 ha at 80% crop moisture = 20000 / 0.2 / 10 = 10000 kg/ha.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.8};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 6, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 12000});
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 8000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(10000, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestLeavesYieldWhenNoHarvest()
        {
            // Custom + perennial but no harvest entered -> keep the existing (typed/modelled) yield.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985};

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(1234, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestDoesNotChangeAnnualCrops()
        {
            // Grain / annual crops keep their (typed) yield - the derivation is perennial hay/forage only.
            var crop = new CropViewItem()
                {CropType = CropType.Barley, Area = 10, Yield = 1234, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomass = 20000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(1234, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void HasHayedHarvestWithNoUsableWeightSpotsACutThatCannotSetAYield()
        {
            // The contradiction M2 asks Holos to speak up about: a cut is recorded, so product left the field, but
            // there is no weight behind it for the yield to be worked out from.
            var crop = new CropViewItem() {CropType = CropType.TameGrass, Area = 10, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed});

            Assert.IsTrue(crop.HasHayedHarvestWithNoUsableWeight());

            // And it must not fire on the ordinary cases: a real cut, or no cut at all.
            var weighed = new CropViewItem() {CropType = CropType.TameGrass, Area = 10, Year = 1985};
            weighed.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(1985, 8, 1),
                ForageActivity = ForageActivities.Hayed,
                AboveGroundBiomassDryWeight = 20000,
            });
            Assert.IsFalse(weighed.HasHayedHarvestWithNoUsableWeight());

            Assert.IsFalse(new CropViewItem() {CropType = CropType.TameGrass, Area = 10, Year = 1985}
                .HasHayedHarvestWithNoUsableWeight());
        }

        [TestMethod]
        public void UpdateYieldFromHarvestDerivesUnderAModelledMethodToo()
        {
            // A recorded cut is the most direct measurement of what left the field, so it sets the yield whichever
            // method is selected. This used to keep the Small Area Data estimate and ignore the cut entirely.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.8};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 20000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(10000, crop.Yield, 0.0001, "the cut overrides the estimate");
        }

        [TestMethod]
        public void UpdateYieldFromHarvestConvertsBaleWetWeightToTheCropMoistureBasis()
        {
            // A bale is dried (15% moisture) while Yield means the standing crop (80% moisture), and C_p multiplies
            // Yield by (1 - crop moisture). Feeding the bale's wet weight straight in would strip 80% off material
            // holding only 15% water. 17500 kg wet at 15% = 14875 kg DM; over 15 ha at 80% crop moisture that is
            // 14875 / 0.2 / 15 = 4958.33 kg/ha - not the 1166.67 the raw wet weight would have given.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 15, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.8};
            crop.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(1985, 8, 1),
                ForageActivity = ForageActivities.Hayed,

                // Built from bales rather than assigned directly: setting the bale count, weight or moisture recomputes
                // both biomass figures, so assigning AboveGroundBiomass first would simply be overwritten.
                TotalNumberOfBalesHarvested = 35,
                BaleWeight = 500,
                MoistureContentAsPercentage = 15,
            });

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(4958.3333, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestYieldTimesDryFractionRecoversTheBaledDryMatter()
        {
            // The property the pipeline depends on: whatever Yield we set, multiplying it by (1 - crop moisture) must
            // give back the dry matter per hectare that was actually baled off the field.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 12, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.75};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 9000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(9000d / 12d, crop.Yield * (1 - crop.MoistureContentOfCrop), 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestToleratesMoistureStoredAsAPercentage()
        {
            // Some saved farms hold the crop moisture as a percentage rather than a fraction; the carbon calculator
            // corrects that later, so this method has to cope with both forms rather than dividing by a negative.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, MoistureContentOfCrop = 80};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 2000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(1000, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestDoesNotDeriveForGrazedField()
        {
            // Grazed + hayed under a custom yield: the algorithm document (note under Eq. 2.1.2-1) takes the entered
            // yield to be the total biomass grown - eaten plus left standing - so deriving it from the baled hay alone
            // would discard everything the animals consumed.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomass = 20000});
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 6, 1)});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(1234, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestDerivesWhenGrazingIsInAnotherYear()
        {
            // The grazing exclusion is scoped to the year: grazing in a different year must not block the derivation
            // for this year's hay harvest.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.8};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 20000});
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1984, 6, 1)});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(10000, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestGuardsAgainstZeroBiomass()
        {
            // A harvest with no biomass (uninitialized) must not zero out the yield.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985};
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomass = 0});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(1234, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestSkipsFrozenYield()
        {
            // Advanced override (Change 3b): a manually-frozen yield is not overwritten by the harvest derivation.
            var crop = new CropViewItem()
            {
                CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, DoNotRecalculateYield = true
            };
            crop.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomass = 20000});

            _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

            Assert.AreEqual(1234, crop.Yield, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsSkipsFrozenPercentage()
        {
            // Advanced override (Change 3b): a manually-frozen percentage returned to soil is not overwritten
            // (a no-harvest / no-grazing perennial would otherwise be forced to 100).
            var crop = new CropViewItem()
            {
                CropType = CropType.TameGrass, Yield = 1200, Year = 1985,
                PercentageOfProductYieldReturnedToSoil = 42, DoNotRecalculatePercentageReturnedToSoil = true
            };

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(42, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdateYieldFromHarvestDoesNotDependOnTheAssignmentMethodAtAll()
        {
            // The derivation used to resolve the method per field, so that field-level assignment picked the same
            // branch as everywhere else. There is no branch left to pick: every method derives from the cut.
            foreach (var method in new[]
                     {
                         YieldAssignmentMethod.Custom,
                         YieldAssignmentMethod.SmallAreaData,
                         YieldAssignmentMethod.Average,
                         YieldAssignmentMethod.InputFile,
                     })
            {
                var crop = new CropViewItem()
                    {CropType = CropType.TameGrass, Area = 10, Yield = 1234, Year = 1985, MoistureContentOfCrop = 0.8};
                crop.HarvestViewItems.Add(new HarvestViewItem()
                    {Start = new DateTime(1985, 8, 1), ForageActivity = ForageActivities.Hayed, AboveGroundBiomassDryWeight = 20000});

                _resultsService.UpdateYieldFromHarvest(new List<CropViewItem>() {crop});

                Assert.AreEqual(10000, crop.Yield, 0.0001, $"derivation must not depend on {method}");
            }
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsDoesNotForce100PercentWhenGrazed()
        {
            // Regression guard: grazing removes product, so the all-returned rule must never apply to a grazed field.
            // Fully utilized (100%) is the extreme case - the animals ate everything, so nothing is returned.
            var crop = new CropViewItem()
                {CropType = CropType.TameGrass, PercentageOfProductYieldReturnedToSoil = 35, Yield = 1200, Year = 1985};
            crop.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(1985, 6, 1), Utilization = 100});

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(0, crop.PercentageOfProductYieldReturnedToSoil, 0.0001);
        }

        [TestMethod]
        public void UpdatePercentageReturnsForPerennialsDoesNotChangeAnnualCrops()
        {
            // Regression guard: the 100% rule is perennial-specific; annual crops must be left untouched even with no
            // harvest and no grazing.
            var crop = new CropViewItem()
                {CropType = CropType.Barley, PercentageOfProductYieldReturnedToSoil = 2, Yield = 3000, Year = 1985};

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});

            Assert.AreEqual(2, crop.PercentageOfProductYieldReturnedToSoil);
        }

        [TestMethod]
        public void NoHarvestNoGrazingPerennialUsesYieldDirectlyEndToEnd()
        {
            // End-to-end guard for the fix: after UpdatePercentageReturnsForPerennials raises the return to 100% for a
            // no-harvest / no-grazing perennial, plant C is computed from the yield directly (no gross-up) even for a
            // non-Custom yield assignment method - i.e. the same result Custom would give.
            var crop = new CropViewItem()
            {
                CropType = CropType.TameGrass,
                PercentageOfProductYieldReturnedToSoil = 35,
                Yield = 1000,
                CarbonConcentration = 0.45,
                MoistureContentOfCrop = 0.12,
                Year = 1985,
            };

            _resultsService.UpdatePercentageReturnsForPerennials(new List<CropViewItem>() {crop});
            Assert.AreEqual(100, crop.PercentageOfProductYieldReturnedToSoil);

            var farm = new Farm(); // default (non-Custom) yield assignment method
            var carbonInputCalculator = new ICBMCarbonInputCalculator();

            var plantCarbon = carbonInputCalculator.CalculatePlantCarbonInAgriculturalProduct(null, crop, farm);

            // Yield used directly: 1000 * (1 - 0.12) * 0.45 = 396 (NOT grossed up to [1000 / (1 - 0.35)] * ... = 609)
            Assert.AreEqual(396, plantCarbon, delta: 1);
        }

        #endregion

        #region AssignPerennialStandIds Tests


        #endregion

        #region CreateDetailViewItems Tests

        [TestMethod]
        public void CreateDetailViewItemsWhenUserSelectsToOrderFromStartYear()
        {
            var componentSelectionScreenViewItems = new List<CropViewItem>();

            componentSelectionScreenViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Wheat,
                Year = 2016,
            });

            componentSelectionScreenViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Oats,
                Year = 2017,
            });

            var fieldSystemComponent = new FieldSystemComponent();
            fieldSystemComponent.CropViewItems.AddRange(componentSelectionScreenViewItems);
            fieldSystemComponent.StartYear = 2014;
            fieldSystemComponent.BeginOrderingAtStartYearOfRotation = true;

            var farm = new Farm()
            {
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.ICBM,
                },

                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                }
            };
            farm.Components.Add(fieldSystemComponent);

            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            var result = stageState.DetailsScreenViewCropViewItems;

            var itemAt2014 = result.Single(x => x.Year == 2014);
            var itemAt2015 = result.Single(x => x.Year == 2015);
            var itemAt2016 = result.Single(x => x.Year == 2016);
            var itemAt2017 = result.Single(x => x.Year == 2017);

            Assert.AreEqual(CropType.Wheat, itemAt2014.CropType);
            Assert.AreEqual(CropType.Oats, itemAt2015.CropType);
            Assert.AreEqual(CropType.Wheat, itemAt2016.CropType);
            Assert.AreEqual(CropType.Oats, itemAt2017.CropType);
        }

        [TestMethod]
        public void CreateDetailViewItemsKeepsSingleYearFertilizerOutOfTheRepeatedYears()
        {
            // The whole GUI path, not just the mapper: a rotation replays one component-screen item across several
            // years, so this is where a cleared 'Repeats every year' has to actually take effect.
            var wheat = new CropViewItem() {CropType = CropType.Wheat, Year = 2016};
            var application = new FertilizerApplicationViewItem() {RepeatsInEveryYear = false};
            wheat.FertilizerApplicationViewItems.Add(application);

            // Set the amount after adding, as the interface does, so the crop item's cached N rate is updated by its
            // own change handler. Setting it in an object initializer would leave that rate at zero and the assertions
            // below would hold no matter what the mapper did.
            application.AmountOfNitrogenApplied = 500;
            Assert.AreEqual(500, wheat.NitrogenFertilizerRate, 0.0001, "test setup: the source must carry the rate");

            var fieldSystemComponent = new FieldSystemComponent();
            fieldSystemComponent.CropViewItems.Add(wheat);
            fieldSystemComponent.CropViewItems.Add(new CropViewItem() {CropType = CropType.Oats, Year = 2017});
            fieldSystemComponent.StartYear = 2014;
            fieldSystemComponent.EndYear = 2017;
            fieldSystemComponent.BeginOrderingAtStartYearOfRotation = true;

            var farm = new Farm()
            {
                Defaults = new Defaults() {CarbonModellingStrategy = CarbonModellingStrategies.ICBM},
                GeographicData = new GeographicData() {DefaultSoilData = new SoilData()},
            };
            farm.Components.Add(fieldSystemComponent);

            _resultsService.CreateDetailViewItems(farm);

            var result = _resultsService.GetStageState(farm).DetailsScreenViewCropViewItems;

            var entered = result.Single(x => x.Year == 2016);
            var replayed = result.Single(x => x.Year == 2014);

            Assert.AreEqual(1, entered.FertilizerApplicationViewItems.Count, "the year it was entered against keeps it");
            Assert.AreEqual(0, replayed.FertilizerApplicationViewItems.Count,
                "the same crop replayed in an earlier year must not pick it up");

            // The collection alone proves nothing: the nitrogen calculations read this cached rate, not the collection,
            // so an emptied collection beside an untouched rate still put the fertilizer into every year's N2O.
            Assert.AreEqual(500, entered.NitrogenFertilizerRate, 0.0001);
            Assert.AreEqual(0, replayed.NitrogenFertilizerRate, 0.0001,
                "a year with no application must carry no synthetic N rate");
        }

        [TestMethod]
        public void MapDetailsScreenViewItemClearsTheCachedFlagsForAYearThatGetsNoCopy()
        {
            // The flags are cached fields kept current by the collections' change handlers. A year that adds nothing
            // runs no handler, so the value the mapper copied has to be corrected explicitly.
            var source = new CropViewItem() {CropType = CropType.TameGrass, Year = 2026, Area = 1};

            source.HarvestViewItems.Add(new HarvestViewItem()
                {Start = new DateTime(2026, 8, 1), End = new DateTime(2026, 8, 1), RepeatsInEveryYear = false});
            source.ManureApplicationViewItems.Add(new ManureApplicationViewItem()
                {DateOfApplication = new DateTime(2026, 5, 1), RepeatsInEveryYear = false});
            source.HayImportViewItems.Add(new HayImportViewItem()
                {Date = new DateTime(2026, 9, 1), RepeatsInEveryYear = false});

            Assert.IsTrue(source.HasHarvestViewItems, "test setup: the source's flags must be set");

            var otherYear = _resultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(source, 1995);

            Assert.IsFalse(otherYear.HasHarvestViewItems, "an empty harvest table must not report that it has one");
            Assert.IsFalse(otherYear.HasManureApplicationViewItems);
            Assert.IsFalse(otherYear.HasHayImportViewItems);

            // What the stale flag actually broke: Eq 11.4.4-1 summed the empty table instead of using the yield.
            otherYear.Yield = 3000;
            Assert.AreEqual(3000, _resultsService.CalculateHarvest(otherYear), 0.0001);
        }

        [TestMethod]
        public void CreateDetailViewItemsWhenUserSelectsToOrderFromEndYearYear()
        {
            var componentSelectionScreenViewItems = new List<CropViewItem>();

            componentSelectionScreenViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Wheat,
                Year = 2021,
            });

            componentSelectionScreenViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Oats,
                Year = 2020,
            });

            componentSelectionScreenViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Barley,
                Year = 2019,
            });

            var fieldSystemComponent = new FieldSystemComponent();
            fieldSystemComponent.CropViewItems.AddRange(componentSelectionScreenViewItems);
            fieldSystemComponent.StartYear = 2000;
            fieldSystemComponent.EndYear = 2021;
            fieldSystemComponent.BeginOrderingAtStartYearOfRotation = false;

            var farm = new Farm()
            {
                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                }
            };
            farm.Components.Add(fieldSystemComponent);

            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            var result = stageState.DetailsScreenViewCropViewItems;

            var itemAt2021 = result.Single(x => x.Year == 2021);
            var itemAt2020 = result.Single(x => x.Year == 2020);
            var itemAt2019 = result.Single(x => x.Year == 2019);

            Assert.AreEqual(CropType.Wheat, itemAt2021.CropType);
            Assert.AreEqual(CropType.Oats, itemAt2020.CropType);
            Assert.AreEqual(CropType.Barley, itemAt2019.CropType);
        }

        [TestMethod]
        public void CreateDetailsViewItemsReturnsNonEmptyList()
        {
            const int StartYear = 1985;

            var farm = new Farm()
            {
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.ICBM,
                },

                Components = new ObservableCollection<ComponentBase>()
                {
                    new FieldSystemComponent()
                    {
                        StartYear = 1985,
                        CropViewItems = new ObservableCollection<CropViewItem>()
                        {
                            new CropViewItem() {CropType = CropType.Barley, Year = 2021},
                            new CropViewItem() {CropType = CropType.Oats, Year = 2020},
                        }
                    },
                }
            };

            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            var expectedNumberOfItems = DateTime.Now.Year - StartYear + 1;
            Assert.AreEqual(expectedNumberOfItems, stageState.DetailsScreenViewCropViewItems.Count);
        }

        #endregion

        #region CalculateAmountOfProductRequired Tests



        #endregion

        #region CalculateCarbonDioxideEmissionsFromCroppingFuelUse Tests

        /// <summary>
        /// </summary>
        [TestMethod]
        public void CalculateCarbonDioxideEmissionsFromCroppingFuelUseReturnsCorrectValue()
        {
            var energyFromFuelUse = 36.875;
            var areaOfCrop = 117.125;
            var dieselConversion = 121.125;
            var result =
                _resultsService.CalculateCarbonDioxideEmissionsFromCroppingFuelUse(energyFromFuelUse, areaOfCrop,
                    dieselConversion);
            Assert.AreEqual(523136.982421875, result);
        }

        /// <summary>
        /// </summary>
        [TestMethod]
        public void CalculateTotalCarbonDioxideEmissionsFromFallowingFuelUseReturnsCorrectValue()
        {
            var energyFromFuelUse = 60.750;
            var areaOfFallow = 68.875;
            var dieselConversion = 89.000;
            var result =
                _resultsService.CalculateCarbonDioxideEmissionsFromCroppingFuelUse(energyFromFuelUse, areaOfFallow,
                    dieselConversion);
            Assert.AreEqual(372389.90625, result);
        }

        #endregion

        #region CalculateCarbonDioxideEmissionsFromCroppingHerbicideProductionReturnsCorrectValue Tests

        /// <summary>
        /// Equation 4.1.2-1
        /// </summary>
        [TestMethod]
        public void CalculateCarbonDioxideEmissionsFromCroppingHerbicideProductionReturnsCorrectValue()
        {
            var energyForHerbicideProduction = 12.125;
            var areaOfCrop = 27.375;
            var herbicideConversion = 240.625;
            var result =
                _resultsService.CalculateCarbonDioxideEmissionsFromCroppingHerbicideProduction(
                    energyForHerbicideProduction, areaOfCrop, herbicideConversion);
            Assert.AreEqual(79868.701171875, result);
        }

        #endregion


        /// <summary>
        ///  Equation 6.1.4-1 Test
        /// </summary>
        [TestMethod]
        public void CalculateTotalCarbonDioxideEmissionsFromIrrigationReturnsCorrectValueElectricPump()
        {
            var areaOfCropIrrigated = 87.375;
            var irrigationConversion = 93.625;

            var farm = new Farm();
            farm.Defaults.DefaultPumpType = PumpType.ElectricPump;


            var carboxDioxideEmission = _resultsService.CalculateTotalCarbonDioxideEmissionsFromIrrigation(areaOfCropIrrigated,
                                                                                                           irrigationConversion,
                                                                                                           farm.Defaults.PumpEmissionFactor);
            var result = System.Math.Round(carboxDioxideEmission, 2);
            Assert.AreEqual(2176.01, result);
        }


        /// <summary>
        ///  Equation 6.1.4-1 Test
        /// </summary>
        [TestMethod]
        public void CalculateTotalCarbonDioxideEmissionsFromIrrigationReturnsCorrectValueGasPump()
        {
            var areaOfCropIrrigated = 87.375;
            var irrigationConversion = 93.625;

            var farm = new Farm();
            farm.Defaults.DefaultPumpType = PumpType.NaturalGasPump;

            var carboxDioxideEmission = _resultsService.CalculateTotalCarbonDioxideEmissionsFromIrrigation(areaOfCropIrrigated,
                                                                                                           irrigationConversion,
                                                                                                           farm.Defaults.PumpEmissionFactor);
            var result = System.Math.Round(carboxDioxideEmission, 2);
            Assert.AreEqual(9366.65, result);
        }


        /// <summary>
        ///  Equation 4.1.5-1
        /// </summary>
        [TestMethod]
        public void CalculateCarbonDioxideEmissionsFromCroppingEnergyUseCorrectValue()
        {
            var result = _resultsService.CalculateCarbonDioxideEmissionsFromCroppingEnergyUse(1.23, 2.34, 3.45, 4.56, 5.67);
            var truncResult = System.Math.Round(result, 2);
            Assert.AreEqual(17.25, truncResult);
        }

        /// <summary>
        /// </summary>
        [TestMethod]
        public void CalculateCarbonDioxideEmissionsFromCroppingEnergyUseReturnsCorrectValue()
        {
            var totalCarbonDioxideEmissionsFromFallowingFuelUse = 101.625;
            var totalCarbonDioxideEmissionsFromCroppingHerbicideProduction = 99.375;
            var totalCarbonDioxideEmissionsFromFallowHerbicideProduction = 60.456;
            var totalCarbonDioxideEmissionsFromNitrogenFertilizerProduction = 246.000;
            var totalCarbonDioxideEmissionsFromP2O5FertilizerProduction = 94.750;
            var totalCarbonDioxideEmissionsFromPotassiumProduction = 92.460;
            var totalCarbonDioxideEmissionsFromIrrigation = 62.125;

            var result = _resultsService.CalculateTotalCarbonDioxideEmissionsFromCroppingEnergyUse(
                totalCarbonDioxideEmissionsFromFallowingFuelUse,
                totalCarbonDioxideEmissionsFromCroppingHerbicideProduction,
                totalCarbonDioxideEmissionsFromFallowHerbicideProduction,
                totalCarbonDioxideEmissionsFromNitrogenFertilizerProduction,
                totalCarbonDioxideEmissionsFromP2O5FertilizerProduction,
                totalCarbonDioxideEmissionsFromPotassiumProduction,
                totalCarbonDioxideEmissionsFromIrrigation);
            Assert.AreEqual(756.791, result);
        }

        #region AssignCarbonInputs Tests

        [TestMethod]
        public void AssignCarbonInputsSetsCarbonInputWhenThereIsMissingYieldDataForFirstYear()
        {
            var farm = new Farm()
            {
                Province = Province.Manitoba,
                ClimateData = new ClimateData()
                {
                    PrecipitationData = new PrecipitationData()
                    {
                        January = 100,
                        May = 200,
                    },

                    EvapotranspirationData = new EvapotranspirationData()
                    {
                        January = 300,
                        May = 600,
                    }
                },

                DefaultSoilData =
                {
                    SoilFunctionalCategory = SoilFunctionalCategory.Black,
                }
            };

            var orderedViewItems = new List<CropViewItem>()
            {
                new CropViewItem()
                {
                    Year = 1985,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct =
                        0, // Simulate a year when there is no yield input available (and thus no value for plant carbon in agricultural product either). We then can calculate that value using next year's data (but only when we are considering perennials)
                },

                new CropViewItem()
                {
                    Year = 1986,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct =
                        100, // This year does have a yield and therefore a C_p value that will be used to back-calculate the C_p for the previous year.
                },
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(orderedViewItems) };


            _resultsService.AssignCarbonInputs(orderedViewItems, farm);

            // Now we should have carbon input from product values for all items/years
            Assert.IsTrue(orderedViewItems.All(x => x.CarbonInputFromProduct > 0));
        }

        [TestMethod]
        public void AssignCarbonInputsSetsCarbonInputWhenThereIsMissingYieldDataForAYearInMiddleOfPerennialStand()
        {
            var farm = new Farm()
            {
                Province = Province.Manitoba,
                ClimateData = new ClimateData()
                {
                    PrecipitationData = new PrecipitationData()
                    {
                        January = 100,
                        May = 200,
                    },

                    EvapotranspirationData = new EvapotranspirationData()
                    {
                        January = 300,
                        May = 600,
                    }
                },

                DefaultSoilData =
                {
                    SoilFunctionalCategory = SoilFunctionalCategory.Black,
                }
            };

            var orderedViewItems = new List<CropViewItem>()
            {
                new CropViewItem()
                {
                    Year = 1985,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct = 200,
                },

                new CropViewItem()
                {
                    Year = 1986,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct =
                        0, // Simulate a year when there is no yield input available (and thus no value for plant carbon in agricultural product either). We then can calculate that value using next year's data (but only when we are considering perennials)
                },

                new CropViewItem()
                {
                    Year = 1987,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct =
                        100, // This year does have a yield and therefore a C_p value that will be used to back-calculate the C_p for the previous year.
                },
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(orderedViewItems) };

            _resultsService.AssignCarbonInputs(orderedViewItems, farm);

            // Now we should have carbon input from product values for all items/years
            Assert.IsTrue(orderedViewItems.All(x => x.CarbonInputFromProduct > 0));
        }

        [TestMethod]
        public void AssignCarbonInputsWhenACoverCropIsUsed()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Lentils, Year = 2000},
                new CropViewItem() {CropType = CropType.AlfalfaMedicagoSativaL, Year = 2000},
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            _resultsService.AssignCarbonInputs(viewItems, new Farm());
        }

        [TestMethod]
        public void AssignCarbonInputsWhenThereIsMissingYieldDataForFinalYearOfPerennialStand()
        {
            var farm = new Farm()
            {
                Province = Province.Manitoba,
                ClimateData = new ClimateData()
                {
                    PrecipitationData = new PrecipitationData()
                    {
                        January = 100,
                        May = 200,
                    },

                    EvapotranspirationData = new EvapotranspirationData()
                    {
                        January = 300,
                        May = 600,
                    }
                },

                DefaultSoilData =
                {
                    SoilFunctionalCategory = SoilFunctionalCategory.Black,
                }
            };

            var orderedViewItems = new List<CropViewItem>()
            {
                new CropViewItem()
                {
                    Year = 1985,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct = 200,
                },

                new CropViewItem()
                {
                    Year = 1986,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct = 100,
                },

                new CropViewItem()
                {
                    Year = 1987,
                    CropType = CropType.TameGrass,
                    PercentageOfProductYieldReturnedToSoil = 35,
                    MoistureContentOfCrop = 0.12,
                    CarbonConcentration = 0.45,
                    PlantCarbonInAgriculturalProduct =
                        0, // Simulate a year when there is no yield input available (and thus no value for plant carbon in agricultural product either). We then can calculate that value using next year's data (but only when we are considering perennials)
                },
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(orderedViewItems) };

            _resultsService.AssignCarbonInputs(orderedViewItems, farm);

            // Now we should have carbon input from product values for all items/years
            Assert.IsTrue(orderedViewItems.All(x => x.CarbonInputFromProduct > 0));
        }

        [TestMethod]
        public void AssignCarbonInputsUsingTier2StrategySetsInputs()
        {
            var guid = Guid.NewGuid();

            var farm = new Farm()
            {
                YieldAssignmentMethod = YieldAssignmentMethod.Custom,

                DefaultSoilData =
                {
                    ProportionOfSandInSoil = 0.25,
                },

                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.IPCCTier2,
                    DefaultRunInPeriod = 2,
                }
            };

            var orderedViewItems = new List<CropViewItem>()
            {
                new CropViewItem()
                {
                    Year = 1985,
                    CropType = CropType.Barley,
                    FieldSystemComponentGuid = guid,
                    DryYield = 1000,
                },

                new CropViewItem()
                {
                    Year = 1986,
                    CropType = CropType.Barley,
                    FieldSystemComponentGuid = guid,
                    DryYield = 2000,
                },

                new CropViewItem()
                {
                    Year = 1987,
                    CropType = CropType.Barley,
                    FieldSystemComponentGuid = guid,
                    DryYield = 3000,
                },
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(orderedViewItems), Guid = guid };

            farm.Components.Add(component);

            _resultsService.AssignCarbonInputs(orderedViewItems, farm);

        }

        #endregion

        #region MergeDetailViewItems Tests

        [TestMethod]
        public void MergeDetailViewItems()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {Year = 2000, CropType = CropType.Lentils},
                new CropViewItem() {Year = 2000, CropType = CropType.AlfalfaMedicagoSativaL}
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            var result = _resultsService.MergeDetailViewItems(viewItems, component);

            Assert.AreEqual(1, result.Count());
        }

        [TestMethod]
        public void MergeDetailViewItemsForSingleItem()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {Year = 2000, CropType = CropType.Lentils},
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            var result = _resultsService.MergeDetailViewItems(viewItems, component);

            Assert.AreEqual(1, result.Where(x => x.Year == 2000).Count());
        }

        [TestMethod]
        public void MergeDetailViewItemsForSingleItemWithFollowingYearViewItem()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {Year = 2000, CropType = CropType.Lentils},
                new CropViewItem() {Year = 2001, CropType = CropType.AlfalfaMedicagoSativaL}
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            var result = _resultsService.MergeDetailViewItems(viewItems, component);

            Assert.AreEqual(1, result.Where(x => x.Year == 2000).Count());
            Assert.AreEqual(1, result.Where(x => x.Year == 2001).Count());
        }

        #endregion

        #region CombineInputsForAllCropsInSameYear Tests

        [TestMethod]
        public void CombineInputsForAllCropsInSameYear()
        {
            var viewItem1 = new CropViewItem() { Name = "Main crop", CropType = CropType.Barley, Year = 2000, AboveGroundCarbonInput = 200, BelowGroundCarbonInput = 50 };
            var viewItem2 = new CropViewItem() { Name = "Undersown crop", CropType = CropType.TameGrass, Year = 2000, AboveGroundCarbonInput = 100, BelowGroundCarbonInput = 75, IsSecondaryCrop = true };

            // Inputs from this item should not be considered because it is for the following year
            var viewItem3 = new CropViewItem() { Name = "Main crop for following year", CropType = CropType.TameGrass, Year = 2001, AboveGroundCarbonInput = 1000, BelowGroundCarbonInput = 2000 };

            // Inputs from this item should not be considered because it is for the previous year
            var viewItem4 = new CropViewItem() { Name = "Main crop for previous year", CropType = CropType.TameGrass, Year = 1999, AboveGroundCarbonInput = 1000, BelowGroundCarbonInput = 2000 };

            var viewItems = new List<CropViewItem>()
            {
                viewItem2,
                viewItem1,
                viewItem3,
                viewItem4
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            _resultsService.CombineInputsForAllCropsInSameYear(base.GetTestFarm(), viewItems);

            // The main crop gets the total inputs from all other crops added to its inputs since ICBM will use this main crop when calculating final results
            Assert.AreEqual(300, viewItem1.CombinedAboveGroundInput);
            Assert.AreEqual(100, viewItem2.AboveGroundCarbonInput);

            // Inputs from other crops in same year remain the same
            Assert.AreEqual(50, viewItem1.BelowGroundCarbonInput);
            Assert.AreEqual(75, viewItem2.BelowGroundCarbonInput);

            // These values should remain the same since there is only one item for 2001
            Assert.AreEqual(1000, viewItem3.AboveGroundCarbonInput);
            Assert.AreEqual(2000, viewItem3.BelowGroundCarbonInput);

            // These values should remain the same since there is only one item for 1999
            Assert.AreEqual(1000, viewItem4.AboveGroundCarbonInput);
            Assert.AreEqual(2000, viewItem4.BelowGroundCarbonInput);
        }

        [TestMethod]
        public void CombineInputsForAllCropsInSameYearForSingleItem()
        {
            var viewItem1 = new CropViewItem() { Name = "Main crop", CropType = CropType.Barley, Year = 2000, AboveGroundCarbonInput = 200, BelowGroundCarbonInput = 50 };

            var viewItems = new List<CropViewItem>()
            {
                viewItem1
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            _resultsService.CombineInputsForAllCropsInSameYear(base.GetTestFarm(), viewItems);

            Assert.AreEqual(200, viewItem1.AboveGroundCarbonInput);
            Assert.AreEqual(50, viewItem1.BelowGroundCarbonInput);
        }

        #endregion

        #region CreateOrderedViewItems

        [TestMethod]
        public void CreateOrderedViewItemsReturnsCorrectOrderingWhenUserSelectsToOrderFromStartYear()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Oats, Year = 1989},
                new CropViewItem() {CropType = CropType.Wheat, Year = 1990},
            };

            var component = new FieldSystemComponent()
            {
                StartYear = 1980,
                EndYear = 1990,
                BeginOrderingAtStartYearOfRotation = true,
            };

            var result = _resultsService.CreateOrderedViewItems(component, viewItems, new Farm() { Defaults = new Defaults { CarbonModellingStrategy = CarbonModellingStrategies.ICBM } });

            Assert.AreEqual(CropType.Oats, result.Single(x => x.Year == 1980).CropType);
            Assert.AreEqual(CropType.Wheat, result.Single(x => x.Year == 1981).CropType);
        }

        [TestMethod]
        public void CreateOrderedViewItemsReturnsCorrectOrderingWhenUserSelectsToOrderFromEndYear()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Oats, Year = 1990},
                new CropViewItem() {CropType = CropType.Wheat, Year = 1989},
            };

            var component = new FieldSystemComponent()
            {
                StartYear = 1980,
                EndYear = 1990,
                BeginOrderingAtStartYearOfRotation = false,
            };

            var result = _resultsService.CreateOrderedViewItems(component, viewItems, new Farm());

            Assert.AreEqual(CropType.Oats, result.Single(x => x.Year == 1990).CropType);
            Assert.AreEqual(CropType.Wheat, result.Single(x => x.Year == 1989).CropType);
        }

        [TestMethod]
        public void CreateOrderedViewItemsBeginningFromStartYearForAnnualCrops()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 1985,
                EndYear = 1990,
                BeginOrderingAtStartYearOfRotation = true,
            };

            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Lentils, Year = 1989},
                new CropViewItem() {CropType = CropType.Oats, Year = 1990},
            };

            var result = _resultsService.CreateOrderedViewItems(fieldSystemComponent, viewItems, new Farm() { Defaults = new Defaults { CarbonModellingStrategy = CarbonModellingStrategies.ICBM } });

            Assert.IsTrue(result.Single(x => x.Year == 1985).CropType == CropType.Lentils);
            Assert.IsTrue(result.Single(x => x.Year == 1986).CropType == CropType.Oats);
            Assert.IsTrue(result.Single(x => x.Year == 1987).CropType == CropType.Lentils);
            Assert.IsTrue(result.Single(x => x.Year == 1988).CropType == CropType.Oats);
            Assert.IsTrue(result.Single(x => x.Year == 1989).CropType == CropType.Lentils);
            Assert.IsTrue(result.Single(x => x.Year == 1990).CropType == CropType.Oats);
        }

        [TestMethod]
        public void CreateOrderedViewItemsBeginningFromEndYearForAnnualCrops()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 1985,
                EndYear = 1990,
                BeginOrderingAtStartYearOfRotation = false,
            };

            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Lentils, Year = 1989},
                new CropViewItem() {CropType = CropType.Oats, Year = 1990},
            };

            var result = _resultsService.CreateOrderedViewItems(fieldSystemComponent, viewItems, new Farm());

            Assert.IsTrue(result.Single(x => x.Year == 1990).CropType == CropType.Oats);
            Assert.IsTrue(result.Single(x => x.Year == 1989).CropType == CropType.Lentils);
            Assert.IsTrue(result.Single(x => x.Year == 1988).CropType == CropType.Oats);
            Assert.IsTrue(result.Single(x => x.Year == 1987).CropType == CropType.Lentils);
            Assert.IsTrue(result.Single(x => x.Year == 1986).CropType == CropType.Oats);
            Assert.IsTrue(result.Single(x => x.Year == 1985).CropType == CropType.Lentils);
        }

        [TestMethod]
        public void CreateOrderedViewItemsBeginningFromStartYearForUndersownCrops()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2000,
                EndYear = 2004,
                BeginOrderingAtStartYearOfRotation = true,
            };

            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Barley, Year = 2000},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2000},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2001},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2002},
            };

            var result = _resultsService.CreateOrderedViewItems(fieldSystemComponent, viewItems, new Farm() { Defaults = new Defaults { CarbonModellingStrategy = CarbonModellingStrategies.ICBM } });

            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.TameGrass)); // Undersown from 2001
            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2002 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2003 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2003 && x.CropType == CropType.TameGrass)); // Undersown from 2004
            Assert.IsTrue(result.Any(x => x.Year == 2004 && x.CropType == CropType.TameGrass));
        }

        [TestMethod]
        public void CreateOrderedViewItemsBeginningFromEndYearUndersownCrops()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 1998,
                EndYear = 2001,
                BeginOrderingAtStartYearOfRotation = false,
            };

            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Barley, Year = 2000},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2000},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2001},
            };

            var result = _resultsService.CreateOrderedViewItems(fieldSystemComponent, viewItems, new Farm());

            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.TameGrass)); // Undersown from 2001
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 1999 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 1998 && x.CropType == CropType.TameGrass)); // Undersown from 1999
            Assert.IsTrue(result.Any(x => x.Year == 1998 && x.CropType == CropType.Barley));
        }

        #endregion

        #region AssignUndersownCropViewItemsDescription Tests

        [TestMethod]
        public void AssignUndersownCropViewItemsDescriptionSetsDescriptionForUndersownYearOnly()
        {
            var viewItem1 = new CropViewItem() { CropType = CropType.TameMixed, YearInPerennialStand = 1, UnderSownCropsUsed = true, IsSecondaryCrop = true };
            var viewItem2 = new CropViewItem() { CropType = CropType.TameMixed, YearInPerennialStand = 2, UnderSownCropsUsed = true, IsSecondaryCrop = true };

            var viewItems = new List<CropViewItem>()
            {
                viewItem1, viewItem2
            };

            _resultsService.AssignUndersownCropViewItemsDescription(viewItems);

            Assert.IsTrue(viewItem1.Description.IndexOf("undersown", StringComparison.InvariantCultureIgnoreCase) >= 0);
            Assert.IsTrue(string.IsNullOrWhiteSpace(viewItem2.Description));
        }

        #endregion

        #region PreProcessViewItems

        [TestMethod]
        public void PreProcessViewItemsConsidersSingleUndersownSequence()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2000,
                EndYear = 2005,
                CropViewItems = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.Barley, Year = 2000},
                    new CropViewItem() {CropType = CropType.TameGrass, Year = 2001},
                },

                CoverCrops = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.TameGrass, Year = 2000},
                }
            };

            var result = _resultsService.PreProcessViewItems(fieldSystemComponent);

            Assert.AreEqual(3, result.Count());
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.TameGrass));
        }

        [TestMethod]
        public void PreProcessViewItemsConsidersMultipleUndersownSequences()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                CropViewItems = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.Barley, Year = 2000},
                    new CropViewItem() {CropType = CropType.TameGrass, Year = 2001},

                    new CropViewItem() {CropType = CropType.Lentils, Year = 2002},
                    new CropViewItem() {CropType = CropType.TameMixed, Year = 2003},
                },

                CoverCrops = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.TameGrass, Year = 2000 },   // Hay grass is undersown into the barley
                    new CropViewItem() {CropType = CropType.TameMixed, Year = 2002, },  // Hay mixed is undersown into the lentils
                }
            };

            var result = _resultsService.PreProcessViewItems(fieldSystemComponent);

            Assert.AreEqual(6, result.Count());

            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2002 && x.CropType == CropType.Lentils));
            Assert.IsTrue(result.Any(x => x.Year == 2003 && x.CropType == CropType.TameMixed));
            Assert.IsTrue(result.Any(x => x.Year == 2003 && x.CropType == CropType.TameMixed));
        }

        [TestMethod]
        public void PreProcessViewItemsAddsCoverCropItems()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2000,
                EndYear = 2005,
                CropViewItems = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.Lentils, Year = 2000},
                },

                CoverCrops = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.AlfalfaMedicagoSativaL, Year = 2000},
                }
            };

            var result = _resultsService.PreProcessViewItems(fieldSystemComponent);

            Assert.AreEqual(2, result.Count());
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Lentils));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.AlfalfaMedicagoSativaL));
        }

        #endregion

        #region CreateItems Tests

        [TestMethod]
        public void CreateItemsForCoverCrops()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2000,
                EndYear = 2001,
                CropViewItems = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.Barley, Year = 2000},
                },

                CoverCrops = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.AlfalfaMedicagoSativaL, Year = 2000}
                }
            };

            var result = _resultsService.CreateItems(fieldSystemComponent, new Farm() { Defaults = new Defaults { CarbonModellingStrategy = CarbonModellingStrategies.ICBM } });

            Assert.AreEqual(4, result.Count());

            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.AlfalfaMedicagoSativaL));
            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.AlfalfaMedicagoSativaL));
        }

        [TestMethod]
        public void CreateItemsForUndersownCrops()
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2000,
                EndYear = 2001,
                CropViewItems = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.Barley, Year = 2000},
                    new CropViewItem() {CropType = CropType.TameGrass, Year = 2001}
                },

                CoverCrops = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem() {CropType = CropType.TameGrass, Year = 2000}
                }
            };

            var result = _resultsService.CreateItems(fieldSystemComponent, new Farm() { Defaults = new Defaults { CarbonModellingStrategy = CarbonModellingStrategies.ICBM } });

            Assert.AreEqual(3, result.Count());

            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.Barley));
            Assert.IsTrue(result.Any(x => x.Year == 2000 && x.CropType == CropType.TameGrass));
            Assert.IsTrue(result.Any(x => x.Year == 2001 && x.CropType == CropType.TameGrass));
        }

        #endregion

        #region GetAdjoiningYears Test

        [TestMethod]
        public void GetAdjoiningYearsForPerennials()
        {
            var standId = Guid.NewGuid();

            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Lentils, Year = 2000},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2000, UnderSownCropsUsed = true, PerennialStandGroupId = standId},

                new CropViewItem() {CropType = CropType.TameGrass, Year = 2001, PerennialStandGroupId = standId},
                new CropViewItem() {CropType = CropType.TameGrass, Year = 2002, PerennialStandGroupId = standId},
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            // In the year 2000 we have two crops being grown, this is why careful consideration must be made so that we return the undersown perennial and not the annual being grown in the year 2000
            var result = _fieldComponentHelper.GetAdjoiningYears(viewItems, 2001);

            Assert.AreEqual(CropType.TameGrass, result.PreviousYearViewItem.CropType);
            Assert.AreEqual(2000, result.PreviousYearViewItem.Year);

            Assert.AreEqual(CropType.TameGrass, result.CurrentYearViewItem.CropType);
            Assert.AreEqual(2001, result.CurrentYearViewItem.Year);

            Assert.AreEqual(CropType.TameGrass, result.NextYearViewItem.CropType);
            Assert.AreEqual(2002, result.NextYearViewItem.Year);
        }

        [TestMethod]
        public void GetAdjoiningYearsForAnnuals()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Lentils, Year = 2000},
                new CropViewItem() {CropType = CropType.Lentils, Year = 2001},
                new CropViewItem() {CropType = CropType.Lentils, Year = 2002},
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            var result = _fieldComponentHelper.GetAdjoiningYears(viewItems, 2001);

            Assert.IsNotNull(result.PreviousYearViewItem);

            Assert.AreEqual(CropType.Lentils, result.CurrentYearViewItem.CropType);
            Assert.AreEqual(2001, result.CurrentYearViewItem.Year);

            Assert.IsNotNull(result.NextYearViewItem);
        }

        /// <summary>
        /// Edge case test when there is only one view item
        /// </summary>
        [TestMethod]
        public void GetAdjoiningYearsForSingleYear()
        {
            var viewItems = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Lentils, Year = 2000},
            };

            var component = new FieldSystemComponent() { CropViewItems = new ObservableCollection<CropViewItem>(viewItems) };

            var result = _fieldComponentHelper.GetAdjoiningYears(viewItems, 2000);

            Assert.IsNull(result.PreviousYearViewItem);
            Assert.AreEqual(CropType.Lentils, result.CurrentYearViewItem.CropType);
            Assert.IsNull(result.NextYearViewItem);
        }

        #endregion

        #region CreateDetailViewItems Tests

        [TestMethod]
        public void CreateDetailViewItemsAddsMainCropsToStageState()
        {
            var farm = new Farm();

            var mainCrops = new List<CropViewItem>() { new CropViewItem() };

            var fieldComponent = new FieldSystemComponent()
            { CropViewItems = new ObservableCollection<CropViewItem>(mainCrops) };

            _resultsService.CreateDetailViewItems(
                fieldSystemComponent: fieldComponent,
                farm: farm);

            var stageState = farm.StageStates.OfType<FieldSystemDetailsStageState>().Single();

            Assert.IsTrue(stageState.DetailsScreenViewCropViewItems.Any());
        }

        #endregion

        #region GetRunInItems Tests

        [TestMethod]
        public void GetRunInItems()
        {
            // The rotation-based run-in: the first rotation continued backwards from the start year.
            var farm = new Farm()
            {
                Defaults = new Defaults()
                {
                    DefaultRunInPeriod = 3,
                    RunInPeriodYieldSource = RunInPeriodYieldSource.YieldAssignmentMethod,
                }
            };

            const int startYear = 1985;

            var viewItemsInRotation = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Barley},
                new CropViewItem() {CropType = CropType.Wheat},
                new CropViewItem() {CropType = CropType.TameGrass},
                new CropViewItem() {CropType = CropType.TameGrass},
            };

            var viewItemsForField = new List<CropViewItem>()
            {
                new CropViewItem() {CropType = CropType.Barley, Year = startYear + 0},
                new CropViewItem() {CropType = CropType.Wheat, Year = startYear + 1},
                new CropViewItem() {CropType = CropType.TameGrass, Year = startYear + 2},
                new CropViewItem() {CropType = CropType.TameGrass, Year = startYear + 3},
            };

            var items = _resultsService.GetRunInPeriodItems(
                farm: farm,
                viewItemsForRotation: viewItemsInRotation,
                startYearOfField: startYear,
                viewItemsForField: viewItemsForField, fieldComponent: new FieldSystemComponent());

            // Assert that 3 items were created
            Assert.AreEqual(3, items.Count);

            // Assert that the correct years were assigned
            Assert.AreEqual(1982, items[0].Year);
            Assert.AreEqual(1983, items[1].Year);
            Assert.AreEqual(1984, items[2].Year);

            // Assert that the correct crop types were assigned. The history continues back in time so the result should be W-H-H
            Assert.AreEqual(items[0].CropType, CropType.Wheat);
            Assert.AreEqual(items[1].CropType, CropType.TameGrass);
            Assert.AreEqual(items[2].CropType, CropType.TameGrass);
        }

        /// <summary>
        /// Under the default, the run-in period repeats the first years of the field history, as many as it is long, in
        /// order: the run-in year just before the history begins repeats the last of them.
        /// </summary>
        [TestMethod]
        public void GetRunInItemsRepeatsTheFirstYearsOfTheFieldHistory()
        {
            var farm = new Farm() { Defaults = new Defaults() { DefaultRunInPeriod = 3 } };
            Assert.AreEqual(RunInPeriodYieldSource.FieldHistory, farm.Defaults.RunInPeriodYieldSource, "the default changed");

            var items = _resultsService.GetRunInPeriodItems(
                farm: farm,
                viewItemsForRotation: new List<CropViewItem>() { new CropViewItem() { CropType = CropType.Barley } },
                startYearOfField: 1985,
                viewItemsForField: FieldHistory(1985, CropType.Barley, CropType.Wheat, CropType.TameGrass, CropType.Canola),
                fieldComponent: new FieldSystemComponent());

            CollectionAssert.AreEqual(new[] { 1982, 1983, 1984 }, items.Select(x => x.Year).ToList());
            CollectionAssert.AreEqual(new[] { CropType.Barley, CropType.Wheat, CropType.TameGrass }, items.Select(x => x.CropType).ToList());
        }

        /// <summary>
        /// A field history shorter than the run-in period is repeated to fill it.
        /// </summary>
        [TestMethod]
        public void GetRunInItemsRepeatsAShortFieldHistory()
        {
            var farm = new Farm() { Defaults = new Defaults() { DefaultRunInPeriod = 5 } };

            var items = _resultsService.GetRunInPeriodItems(
                farm: farm,
                viewItemsForRotation: new List<CropViewItem>() { new CropViewItem() { CropType = CropType.Barley } },
                startYearOfField: 1985,
                viewItemsForField: FieldHistory(1985, CropType.Barley, CropType.Wheat, CropType.Canola),
                fieldComponent: new FieldSystemComponent());

            CollectionAssert.AreEqual(new[] { 1980, 1981, 1982, 1983, 1984 }, items.Select(x => x.Year).ToList());
            CollectionAssert.AreEqual(
                new[] { CropType.Barley, CropType.Wheat, CropType.Canola, CropType.Barley, CropType.Wheat },
                items.Select(x => x.CropType).ToList());
        }

        /// <summary>
        /// A field can have more crop rows than details screen rows, for instance a crop entered for the year before the
        /// field's start year. The run-in is still built from copies of the details screen rows: the field's own crop rows
        /// carry no year in a perennial stand, so a perennial's root input built on them grows every run-in year without
        /// limit, and the calculation would write its results onto the field's crops.
        /// </summary>
        [TestMethod]
        public void GetRunInItemsCopiesTheHistoryWhenTheFieldHasMoreCropRowsThanDetailsRows()
        {
            var farm = new Farm() { Defaults = new Defaults() { DefaultRunInPeriod = 15 } };
            var fieldCropRows = Enumerable.Range(2015, 11).Select(year => new CropViewItem() { CropType = CropType.RangelandNative, Year = year }).ToList();
            var detailsRows = Enumerable.Range(2016, 10).Select(year => new CropViewItem() { CropType = CropType.RangelandNative, Year = year, YearInPerennialStand = year - 2015 }).ToList();

            var items = _resultsService.GetRunInPeriodItems(farm, fieldCropRows, 2016, detailsRows, new FieldSystemComponent());

            CollectionAssert.AreEqual(Enumerable.Range(2001, 15).ToList(), items.Select(x => x.Year).ToList());
            Assert.IsFalse(items.Any(item => fieldCropRows.Any(row => ReferenceEquals(row, item))), "a field crop row was used as a run-in item");
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 1, 2, 3, 4, 5 },
                items.Select(x => x.YearInPerennialStand).ToList(),
                "each run-in year takes the year in the stand of the history year it repeats");
        }

        /// <summary>
        /// The same holds when the run-in repeats the rotation: a rotation longer than the field history is repeated from
        /// the history that exists.
        /// </summary>
        [TestMethod]
        public void GetRunInItemsFromTheRotationCopiesTheHistoryWhenTheRotationIsLongerThanTheHistory()
        {
            var farm = new Farm() { Defaults = new Defaults() { DefaultRunInPeriod = 4, RunInPeriodYieldSource = RunInPeriodYieldSource.YieldAssignmentMethod } };
            var fieldCropRows = FieldHistory(1984, CropType.Barley, CropType.Wheat, CropType.Canola);
            var detailsRows = FieldHistory(1985, CropType.Wheat, CropType.Canola);

            var items = _resultsService.GetRunInPeriodItems(farm, fieldCropRows, 1985, detailsRows, new FieldSystemComponent());

            Assert.AreEqual(4, items.Count);
            CollectionAssert.AreEquivalent(new[] { 1981, 1982, 1983, 1984 }, items.Select(x => x.Year).ToList());
            Assert.IsFalse(items.Any(item => fieldCropRows.Any(row => ReferenceEquals(row, item))), "a field crop row was used as a run-in item");
            Assert.IsTrue(items.All(x => x.CropType == CropType.Wheat || x.CropType == CropType.Canola), "the run-in repeats crops from the history");
        }

        /// <summary>
        /// Under the default each run-in year uses the weather of the history year it repeats; otherwise its own.
        /// </summary>
        [TestMethod]
        public void GetRunInPeriodWeatherYearsPairsEachRunInYearWithTheHistoryYearItRepeats()
        {
            var history = FieldHistory(1985, CropType.Barley, CropType.Wheat, CropType.Canola);
            var farm = new Farm() { Defaults = new Defaults() { DefaultRunInPeriod = 3 } };

            var items = _resultsService.GetRunInPeriodItems(farm, new List<CropViewItem>() { new CropViewItem() }, 1985, history, new FieldSystemComponent());
            var weatherYears = _resultsService.GetRunInPeriodWeatherYears(farm, items, history);

            CollectionAssert.AreEquivalent(new[] { 1982, 1983, 1984 }, weatherYears.Keys.ToList());
            Assert.AreEqual(1985, weatherYears[1982]);
            Assert.AreEqual(1986, weatherYears[1983]);
            Assert.AreEqual(1987, weatherYears[1984]);

            farm.Defaults.RunInPeriodYieldSource = RunInPeriodYieldSource.YieldAssignmentMethod;
            var ownYears = _resultsService.GetRunInPeriodWeatherYears(farm, _resultsService.GetRunInPeriodItems(farm, new List<CropViewItem>() { new CropViewItem() }, 1985, history, new FieldSystemComponent()), history);
            Assert.AreEqual(0, ownYears.Count, "the yield assignment method option should keep every run-in year's own weather");
        }

        /// <summary>
        /// A run-in year repeats a grazed history year with that year's grazing: its yield is held at the grazing
        /// moisture, not the crop's, as in the history year, so both give the same dry matter.
        /// </summary>
        [TestMethod]
        public void ARunInCopyOfAGrazedYearUsesThatYearsGrazing()
        {
            var farm = new Farm() { Defaults = new Defaults() { DefaultRunInPeriod = 3 } };
            var history = FieldHistory(2018, CropType.Oats, CropType.Oats);
            foreach (var row in history)
            {
                row.MoistureContentOfCropPercentage = 20;
            }

            history[0].GrazingViewItems.Add(new GrazingViewItem() { Start = new DateTime(2018, 11, 1), End = new DateTime(2019, 2, 15), MoistureContentAsPercentage = 80, Utilization = 60 });
            history[1].GrazingViewItems.Add(new GrazingViewItem() { Start = new DateTime(2018, 11, 1), End = new DateTime(2019, 2, 15), MoistureContentAsPercentage = 80, Utilization = 60 });

            var items = _resultsService.GetRunInPeriodItems(farm, history, 2018, history, new FieldSystemComponent());

            var copiesOfTheGrazedYear = items.Where(x => x.FieldHistoryYear == 2018).ToList();
            var copiesOfTheUngrazedYear = items.Where(x => x.FieldHistoryYear == 2019).ToList();
            Assert.IsTrue(copiesOfTheGrazedYear.Any() && copiesOfTheUngrazedYear.Any(), "the run-in repeats both history years");

            foreach (var copy in copiesOfTheGrazedYear)
            {
                Assert.IsTrue(copy.HasGrazingItemsForTheCurrentYear(), $"run-in year {copy.Year} lost its history year's grazing");
                Assert.AreEqual(history[0].GetMoistureContentOfYield(), copy.GetMoistureContentOfYield(), 1e-9);
                Assert.AreEqual(80, copy.GetAverageMoistureContentOfGrazedForage(), 1e-9);
                Assert.AreEqual(60, copy.GetAverageUtilizationFromGrazingAnimals(), 1e-9);
            }

            foreach (var copy in copiesOfTheUngrazedYear)
            {
                Assert.IsFalse(copy.HasGrazingItemsForTheCurrentYear(), $"run-in year {copy.Year} took grazing from another history year");
                Assert.AreEqual(0.2, copy.GetMoistureContentOfYield(), 1e-9);
            }
        }

        private static List<CropViewItem> FieldHistory(int startYear, params CropType[] crops)
        {
            return crops.Select((crop, index) => new CropViewItem() { CropType = crop, Year = startYear + index }).ToList();
        }

        /// <summary>
        /// A hayed perennial's details screen rows carry the hay's moisture once the screen is built, while their yield
        /// is the standing crop's. The run-in items are copied from those rows and calculate their carbon afresh, so
        /// with the hay's moisture they took a crop at 80% water to be 15% water - over four times the carbon - and the
        /// Tier 2 starting soil carbon is built from them.
        /// </summary>
        [TestMethod]
        public void GetRunInItemsUsesTheEnteredCropMoistureForAHayedPerennial()
        {
            var crop = new CropViewItem()
            {
                CropType = CropType.TameMixed,
                Year = 2020,
                Area = 1,
                MoistureContentOfCropPercentage = 80,
            };

            crop.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(2020, 7, 15),
                End = new DateTime(2020, 7, 15),
                ForageActivity = ForageActivities.Hayed,
                TotalNumberOfBalesHarvested = 8,
                BaleWeight = 500,
                MoistureContentAsPercentage = 15,
            });

            var field = new FieldSystemComponent() { StartYear = 2018 };
            field.CropViewItems.Add(crop);

            var farm = new Farm()
            {
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.IPCCTier2,
                    DefaultRunInPeriod = 3,
                },

                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                }
            };
            farm.Components.Add(field);

            _resultsService.CreateDetailViewItems(farm);

            var rows = _resultsService.GetStageState(farm).DetailsScreenViewCropViewItems
                .Where(x => x.FieldSystemComponentGuid == field.Guid)
                .OrderBy(x => x.Year)
                .ToList();

            Assert.IsTrue(rows.Any(x => Math.Abs(x.MoistureContentOfCropPercentage - 15) < 1e-9),
                "the details screen rows no longer carry the hay's moisture, so this test no longer reproduces the case");

            var runInItems = _resultsService.GetRunInPeriodItems(
                farm: farm,
                viewItemsForRotation: field.CropViewItems,
                startYearOfField: field.StartYear,
                viewItemsForField: rows,
                fieldComponent: field);

            Assert.AreEqual(3, runInItems.Count);
            foreach (var runInItem in runInItems)
            {
                Assert.AreEqual(80, runInItem.MoistureContentOfCropPercentage, 1e-9, $"run-in year {runInItem.Year} took the hay's moisture");
                Assert.AreEqual(0.8, runInItem.MoistureContentOfCrop, 1e-9, $"run-in year {runInItem.Year} took the hay's moisture as a fraction");
            }
        }

        #endregion


        [TestMethod]
        public void CalculateCarbonUptakeByGrazingAnimals()
        {
            var farm = new Farm();
            var fieldSystemComponent = new FieldSystemComponent();
            fieldSystemComponent.Name = "Test";
            var cropViewItem = new CropViewItem();
            cropViewItem.Year = DateTime.Now.Year;

            var cowCalfComponent = new CowCalfComponent();
            
            var cowCalfComponentGuid = Guid.NewGuid();
            cowCalfComponent.Guid = cowCalfComponentGuid;

            var animalGroup = new AnimalGroup();
            var animalGroupGuid = Guid.NewGuid();
            animalGroup.Guid = animalGroupGuid;
            animalGroup.GroupType = AnimalType.Beef;

            var managementPeriod = base.GetTestManagementPeriod();
            managementPeriod.HousingDetails.HousingType = HousingType.Pasture;
            managementPeriod.HousingDetails.PastureLocation = fieldSystemComponent;

            var managementPeriodGuid = Guid.NewGuid();
            managementPeriod.Guid = managementPeriodGuid;

            var grazingViewItem = new GrazingViewItem()
            {
                AnimalComponentGuid = cowCalfComponentGuid,
                AnimalGroupGuid = animalGroupGuid,
                ManagementPeriodGuid = managementPeriodGuid,
                Start = managementPeriod.Start,
                Utilization = 50,
            };

            cropViewItem.GrazingViewItems.Add(grazingViewItem);
            fieldSystemComponent.CropViewItems.Add(cropViewItem);

            animalGroup.ManagementPeriods.Add(managementPeriod);
            cowCalfComponent.Groups.Add(animalGroup);

            farm.Components.Add(fieldSystemComponent);
            farm.Components.Add(cowCalfComponent);

            var animalResults = new AnimalGroupEmissionResults()
            {
                AnimalGroup = animalGroup,
                GroupEmissionsByMonths = new List<GroupEmissionsByMonth>()
                {
                    new GroupEmissionsByMonth(new MonthsAndDaysData() {ManagementPeriod = managementPeriod},
                        new List<GroupEmissionsByDay>()
                        {
                            new GroupEmissionsByDay()
                            {
                                TotalCarbonUptakeForGroup = 10,
                            },

                            new GroupEmissionsByDay()
                            {
                                TotalCarbonUptakeForGroup = 20,
                            },
                        })
                }
            };

            var animalComponentEmissionsResults = new ObservableCollection<AnimalComponentEmissionsResults>()
            {
                new AnimalComponentEmissionsResults()
                {
                    Component = cowCalfComponent,
                    EmissionResultsForAllAnimalGroupsInComponent = new List<AnimalGroupEmissionResults>()
                    {
              animalResults,
                    }
                }
            };

            _mockAnimalResultsService.Setup(x => x.GetResultsForManagementPeriod(It.IsAny<AnimalGroup>(), It.IsAny<Farm>(), It.IsAny<AnimalComponentBase>(), It.IsAny<ManagementPeriod>())).Returns(animalResults);
            _resultsService.AnimalResultsService = _mockAnimalResultsService.Object;
            carbonService.CalculateCarbonLostByGrazingAnimals(farm, fieldSystemComponent, animalComponentEmissionsResults, new List<CropViewItem>() {cropViewItem});

            Assert.AreEqual(298.3, cropViewItem.TotalCarbonLossesByGrazingAnimals, 0.1);
        }

        [TestMethod]
        public void CalculateAmmoniaEmissionFromLandAppliedManureForPoultry()
        {
            var date = DateTime.Now.Subtract(TimeSpan.FromDays(30));

            var animalComponentResults = new AnimalComponentEmissionsResults();
            animalComponentResults.EmissionResultsForAllAnimalGroupsInComponent = new List<AnimalGroupEmissionResults>() { new AnimalGroupEmissionResults() };

            var animalGroupEmissionResults = new AnimalGroupEmissionResults();
            animalGroupEmissionResults.GroupEmissionsByMonths = new List<GroupEmissionsByMonth>();

            var dailyEmissions = new GroupEmissionsByDay();
            dailyEmissions.DateTime = date;
            dailyEmissions.AccumulatedTANAvailableForLandApplicationOnDay = 5;
            dailyEmissions.TotalVolumeOfManureAvailableForLandApplication = 200;

            var groupEmissionsByMonth = new GroupEmissionsByMonth(new MonthsAndDaysData(), new List<GroupEmissionsByDay>() { dailyEmissions });

            animalGroupEmissionResults.GroupEmissionsByMonths.Add(groupEmissionsByMonth);
            animalComponentResults.EmissionResultsForAllAnimalGroupsInComponent.Add(animalGroupEmissionResults);

            var field = new FieldSystemComponent();

            var crop = new CropViewItem();

            var manureApplication = new ManureApplicationViewItem();
            manureApplication.AnimalType = AnimalType.Poultry;
            manureApplication.DateOfApplication = date;
            manureApplication.ManureLocationSourceType = ManureLocationSourceType.Livestock;
            manureApplication.AmountOfManureAppliedPerHectare = 100;

            crop.ManureApplicationViewItems.Add(manureApplication);
            field.CropViewItems.Add(crop);

            var farm = new Farm();
            farm.Components.Add(field);
        }

        [TestMethod]
        public void SetSpinUpTillageTypeTest()
        {
        }

        [TestMethod]
        public void PostProcessPerennialsTest()
        {
            var farm = base.GetTestFarm();
            var field = base.GetTestFieldComponent();
            var stageState = farm.GetFieldSystemDetailsStageState();
            farm.StageStates.Add(stageState);

            var viewItem1 = new CropViewItem() {FieldSystemComponentGuid = field.Guid, CropType = CropType.TameGrass, YearInPerennialStand = 1, PerennialStandLength = 2, Year = 2000};
            var viewItem2 = new CropViewItem() { FieldSystemComponentGuid = field.Guid, CropType = CropType.TameGrass, YearInPerennialStand = 2, PerennialStandLength = 2, Year = 2001, PercentageOfRootsReturnedToSoil = 100};
            var viewItem3 = new CropViewItem() { FieldSystemComponentGuid = field.Guid, CropType = CropType.RangelandNative, YearInPerennialStand = 1, PerennialStandLength = 2, Year = 2002 };
            var viewItem4 = new CropViewItem() { FieldSystemComponentGuid = field.Guid , CropType = CropType.RangelandNative, YearInPerennialStand = 1, PerennialStandLength = 2, Year = 2003, PercentageOfRootsReturnedToSoil = 1};

            stageState.DetailsScreenViewCropViewItems.AddRange(new List<CropViewItem>() {viewItem1, viewItem2, viewItem3, viewItem4});

            _resultsService.PostProcessPerennials(field, farm);

            Assert.AreEqual(100, viewItem2.PercentageOfRootsReturnedToSoil);
            Assert.AreEqual(1, viewItem4.PercentageOfRootsReturnedToSoil);
        }

        #region Reset overrides

        /// <summary>
        /// The reset button on the details screen. Clearing the flags is not enough on its own: the results pipeline
        /// merges the details items into copies and calculates over those, so the screen would go on showing the
        /// number the user typed, no longer marked as an override and free to change at the next recalculation.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsPutsAnOverriddenYieldBack()
        {
            var farm = BuildFarmWithDetailsScreenItems(out var viewItem);

            var calculatedYield = viewItem.Yield;

            viewItem.Yield = 4242;
            viewItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(viewItem.DoNotRecalculateYield, "the override flag was not cleared");
            Assert.AreNotEqual(4242, viewItem.Yield, 0.0001,
                "the typed value survived the reset, so the cell would show it as though it were calculated");
            Assert.AreEqual(calculatedYield, viewItem.Yield, 0.1,
                "the yield did not return to the value Holos calculates");
        }

        /// <summary>
        /// The assertion that stops the tempting fix. Rebuilding the stage state would also restore the overridden
        /// values, and would discard every other input on the screen while doing it.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsLeavesOtherInputsOnTheRowAlone()
        {
            var farm = BuildFarmWithDetailsScreenItems(out var viewItem);

            viewItem.Yield = 4242;
            viewItem.DoNotRecalculateYield = true;

            viewItem.PercentageOfStrawReturnedToSoil = 17;
            viewItem.TillageType = TillageType.NoTill;
            viewItem.PercentageOfRootsReturnedToSoil = 23;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(17, viewItem.PercentageOfStrawReturnedToSoil, 0.0001,
                "an unrelated input on the same row was reset as well");
            Assert.AreEqual(TillageType.NoTill, viewItem.TillageType);
            Assert.AreEqual(23, viewItem.PercentageOfRootsReturnedToSoil, 0.0001);
        }

        /// <summary>
        /// The reset clears every override on the screen, not only the yield.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsClearsEveryOverrideFlag()
        {
            var farm = BuildFarmWithDetailsScreenItems(out var viewItem);

            viewItem.DoNotRecalculateYield = true;
            viewItem.DoNotRecalculatePlantCarbonInAgriculturalProduct = true;
            viewItem.DoNotRecalculatePercentageReturnedToSoil = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(viewItem.DoNotRecalculateYield);
            Assert.IsFalse(viewItem.DoNotRecalculatePlantCarbonInAgriculturalProduct);
            Assert.IsFalse(viewItem.DoNotRecalculatePercentageReturnedToSoil);
        }

        /// <summary>
        /// Under Custom yield assignment there is nothing to re-derive - InitializeYieldForYear returns without
        /// touching the yield, and UpdateYieldFromHarvest only derives a perennial's - so the value has to be put back
        /// from the crop the row was created with. Clearing the flag alone would leave the typed number in a cell that
        /// no longer shows it as an override.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsPutsAnOverriddenYieldBackOnACustomYieldFarm()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out var viewItem,
                yieldAssignmentMethod: YieldAssignmentMethod.Custom,
                yieldOnComponentSelectionScreenCrops: 3000);

            Assert.AreEqual(3000, viewItem.Yield, 0.0001, "this test needs the row to start from the entered yield");

            viewItem.Yield = 4242;
            viewItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(viewItem.DoNotRecalculateYield, "the override flag was not cleared");
            Assert.AreEqual(3000, viewItem.Yield, 0.0001,
                "the typed value survived the reset on a Custom farm, so the cell would show it as though it were entered");
        }

        /// <summary>
        /// Only a perennial's percentage returned to soil is derived (UpdatePercentageReturnsForPerennials skips
        /// everything else), so an annual's has to be put back from the crop the row was created with. The percentage
        /// is read by the carbon calculation, so a stale override is not only a display problem.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsPutsAnOverriddenPercentageReturnedBackOnAnAnnualCrop()
        {
            var farm = BuildFarmWithDetailsScreenItems(out var viewItem);

            Assert.IsTrue(viewItem.CropType.IsAnnual(), "this test is about the crops the perennial derivation skips");

            var calculatedPercentage = viewItem.PercentageOfProductYieldReturnedToSoil;

            viewItem.PercentageOfProductYieldReturnedToSoil = 42;
            viewItem.DoNotRecalculatePercentageReturnedToSoil = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(viewItem.DoNotRecalculatePercentageReturnedToSoil, "the override flag was not cleared");
            Assert.AreEqual(calculatedPercentage, viewItem.PercentageOfProductYieldReturnedToSoil, 0.0001,
                "the typed percentage survived the reset, and the carbon calculation reads it");
        }

        /// <summary>
        /// Every row of a field carries the current period's guid, so the period a row belongs to has to be resolved
        /// from the crop it was created from. An Average yield is the mean of its own period's rotation, so resolving
        /// this wrongly rewrites a historical row's yield with the current rotation's mean - a row the user never
        /// overrode.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsUsesEachManagementPeriodsOwnRotationForAnAverageYield()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out var viewItem,
                yieldOnComponentSelectionScreenCrops: 1000);

            var currentPeriod = farm.FieldSystemComponents.Single();

            var historicalPeriod = new FieldSystemComponent()
            {
                CurrentPeriodComponentGuid = currentPeriod.Guid,
                TimePeriodCategory = TimePeriodCategory.Past,
                StartYear = 2014,
                EndYear = 2015,
                BeginOrderingAtStartYearOfRotation = true,
            };

            historicalPeriod.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Wheat,
                Year = 2014,
                Area = 1,
                Yield = 100,
            });

            currentPeriod.HistoricalComponents.Add(historicalPeriod);

            _resultsService.InitializeStageState(farm);

            var stageState = _resultsService.GetStageState(farm);
            var historicalItem = stageState.DetailsScreenViewCropViewItems.Single(x => x.Year == 2014);

            Assert.AreEqual(100, historicalItem.Yield, 0.0001,
                "this test needs the historical period to start from its own rotation's average");

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(100, historicalItem.Yield, 0.0001,
                "the reset gave a historical row the current rotation's average instead of its own period's");
        }

        /// <summary>
        /// A perennial establishment year estimates its own plant carbon from the following year's, and the carbon
        /// pass works forwards through the years, so the row holding a discarded override is still holding it when the
        /// establishment year is calculated. Resetting has to put that value back before the pass, not only clear the
        /// flag, or the establishment year's carbon is derived from the number the user threw away.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsDoesNotLetADiscardedPlantCarbonOverrideReachTheEstablishmentYear()
        {
            var untouchedFarm = BuildPerennialFarmWithAnEstablishmentYear(out var untouchedEstablishmentYear, out _);
            _resultsService.ResetOverriddenInputs(untouchedFarm);

            var establishmentYearCarbonWithNoOverride = untouchedEstablishmentYear.PlantCarbonInAgriculturalProduct;

            Assert.IsTrue(establishmentYearCarbonWithNoOverride > 0,
                "this test needs an establishment year whose plant carbon comes from the following year");

            var farm = BuildPerennialFarmWithAnEstablishmentYear(out var establishmentYear, out var followingYear);

            followingYear.PlantCarbonInAgriculturalProduct = 99999;
            followingYear.DoNotRecalculatePlantCarbonInAgriculturalProduct = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(establishmentYearCarbonWithNoOverride, establishmentYear.PlantCarbonInAgriculturalProduct, 0.0001,
                "the establishment year's plant carbon was derived from the override that had just been discarded");
        }

        /// <summary>
        /// A two year perennial stand whose first year has no yield of its own, which is the shape that makes the
        /// establishment year read the following year's plant carbon.
        /// </summary>
        private Farm BuildPerennialFarmWithAnEstablishmentYear(
            out CropViewItem establishmentYear,
            out CropViewItem followingYear)
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2016,
                EndYear = 2017,
                BeginOrderingAtStartYearOfRotation = true,
            };

            fieldSystemComponent.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.TameGrass,
                Year = 2016,
                Area = 1,
                Yield = 0,
            });

            fieldSystemComponent.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.TameGrass,
                Year = 2017,
                Area = 1,
                Yield = 2500,
            });

            var farm = new Farm()
            {
                YieldAssignmentMethod = YieldAssignmentMethod.Custom,
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.ICBM,
                },
                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                },
            };

            farm.Components.Add(fieldSystemComponent);

            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            establishmentYear = stageState.DetailsScreenViewCropViewItems.Single(x => x.Year == 2016);
            followingYear = stageState.DetailsScreenViewCropViewItems.Single(x => x.Year == 2017);

            return farm;
        }

        /// <summary>
        /// A yield under the Custom method is an ordinary editable input outside advanced input editing, so a row the
        /// user typed one into without overriding anything is not the reset's business. Resetting an override
        /// somewhere else on the screen must leave it alone.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsLeavesAYieldTheUserTypedWithoutOverridingIt()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out var viewItem,
                yieldAssignmentMethod: YieldAssignmentMethod.Custom,
                yieldOnComponentSelectionScreenCrops: 3000);

            // Typed in, not overridden - no flag is set for a cell that is editable without advanced input editing.
            viewItem.Yield = 5000;

            // Something else on the screen is overridden, which is what the user presses the button for.
            viewItem.DoNotRecalculatePlantCarbonInAgriculturalProduct = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(5000, viewItem.Yield, 0.0001,
                "the reset discarded a yield the user entered normally rather than overrode");
        }

        /// <summary>
        /// An annual crop's percentage of product returned to soil is an editable residue parameter outside advanced
        /// input editing, so the same rule applies to it.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsLeavesAnAnnualPercentageReturnedTheUserTypedWithoutOverridingIt()
        {
            var farm = BuildFarmWithDetailsScreenItems(out var viewItem);

            Assert.IsTrue(viewItem.CropType.IsAnnual(), "an annual's percentage returned is editable in normal mode");

            viewItem.PercentageOfProductYieldReturnedToSoil = 42;

            viewItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(42, viewItem.PercentageOfProductYieldReturnedToSoil, 0.0001,
                "the reset discarded a percentage the user entered normally rather than overrode");
        }

        /// <summary>
        /// The nitrogen in a crop's residues is derived from its carbon inputs, and in GUI mode the final results are
        /// calculated on the understanding that both passes already ran when the screen was built. Leaving the
        /// nitrogen pass out of the reset would combine restored carbon with the nitrogen derived from the value the
        /// user discarded.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsRefreshesNitrogenInputs()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out var viewItem,
                yieldOnComponentSelectionScreenCrops: 1000);

            // Residue nitrogen is the crop's carbon inputs at the crop's nitrogen concentrations, and a crop built
            // for a test carries neither the coefficients that turn a yield into carbon nor the concentrations.
            viewItem.BiomassCoefficientProduct = 0.4;
            viewItem.BiomassCoefficientStraw = 0.3;
            viewItem.PercentageOfProductYieldReturnedToSoil = 2;
            viewItem.PercentageOfStrawReturnedToSoil = 100;
            viewItem.NitrogenContentInProduct = 0.02;
            viewItem.NitrogenContentInStraw = 0.01;

            var viewItems = new List<CropViewItem>() { viewItem };

            _resultsService.AssignCarbonInputs(viewItems, farm);
            _resultsService.AssignNitrogenInputs(viewItems, farm);

            var calculatedNitrogenInputs = viewItem.AbovegroundNitrogenInputs;

            Assert.IsTrue(calculatedNitrogenInputs > 0, "this test needs a row with residue nitrogen to begin with");

            viewItem.Yield = 40000;
            viewItem.DoNotRecalculateYield = true;

            _resultsService.AssignCarbonInputs(viewItems, farm);
            _resultsService.AssignNitrogenInputs(viewItems, farm);

            Assert.AreNotEqual(calculatedNitrogenInputs, viewItem.AbovegroundNitrogenInputs, 0.0001,
                "this test needs the override to have moved the residue nitrogen first");

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(calculatedNitrogenInputs, viewItem.AbovegroundNitrogenInputs, 0.0001,
                "the residue nitrogen still came from the yield the user discarded");
        }

        /// <summary>
        /// A secondary crop's row is created from a throwaway copy of the crop the user entered, so without carrying
        /// that crop's identity the row cannot say where it came from - and the reset has nothing to restore it from.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsPutsASecondaryCropsOverriddenYieldBack()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out _,
                yieldAssignmentMethod: YieldAssignmentMethod.Custom,
                yieldOnComponentSelectionScreenCrops: 3000);

            var fieldSystemComponent = farm.FieldSystemComponents.Single();

            fieldSystemComponent.CoverCrops.Add(new CropViewItem()
            {
                CropType = CropType.WinterWheat,
                Year = 2016,
                Area = 1,
                Yield = 800,
            });

            _resultsService.InitializeStageState(farm);

            var stageState = _resultsService.GetStageState(farm);
            var secondaryItem = stageState.DetailsScreenViewCropViewItems.Single(x => x.IsSecondaryCrop);

            Assert.AreEqual(800, secondaryItem.Yield, 0.0001, "this test needs the secondary row to start from the entered yield");

            secondaryItem.Yield = 4242;
            secondaryItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(secondaryItem.DoNotRecalculateYield, "the override flag was not cleared");
            Assert.AreEqual(800, secondaryItem.Yield, 0.0001,
                "a secondary crop's row could not be traced back to the crop it was created from");
        }

        /// <summary>
        /// A hayed perennial's yield is its harvested dry matter scaled up by the standing crop's moisture, and the
        /// moisture on the row is replaced with the hay's once the yield has been derived from it. Repeating the
        /// derivation on the row as it stands therefore scales by the wrong number, which would change the yield of a
        /// row nobody had overridden.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsLeavesAHayedPerennialYieldThatWasNotOverridden()
        {
            var farm = BuildFarmWithHayedPerennial(out var viewItem);

            var yieldAfterTheScreenWasBuilt = viewItem.Yield;
            var moistureAfterTheScreenWasBuilt = viewItem.MoistureContentOfCrop;
            var plantCarbonAfterTheScreenWasBuilt = viewItem.PlantCarbonInAgriculturalProduct;

            Assert.IsTrue(yieldAfterTheScreenWasBuilt > 0, "this test needs a yield derived from the harvest");

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(yieldAfterTheScreenWasBuilt, viewItem.Yield, 0.0001,
                "the reset changed a hayed perennial's yield on a row with no override");
            Assert.AreEqual(moistureAfterTheScreenWasBuilt, viewItem.MoistureContentOfCrop, 0.0001,
                "the row was left showing the standing crop's moisture rather than the hay's, as a rebuilt screen would show");
            Assert.AreEqual(plantCarbonAfterTheScreenWasBuilt, viewItem.PlantCarbonInAgriculturalProduct, 0.0001,
                "the carbon derived from the row moved even though nothing on it was overridden");
        }

        /// <summary>
        /// The same row once the user has overridden it: the reset has to land back on the yield the harvest gives,
        /// which is only reachable with the moisture the derivation originally read.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsPutsAHayedPerennialYieldBackToTheHarvestDerivedValue()
        {
            var farm = BuildFarmWithHayedPerennial(out var viewItem);

            var yieldAfterTheScreenWasBuilt = viewItem.Yield;

            viewItem.Yield = 4242;
            viewItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(yieldAfterTheScreenWasBuilt, viewItem.Yield, 0.0001,
                "the reset did not put the hayed perennial's yield back to what the harvest gives");
        }

        /// <summary>
        /// A row whose source crop cannot be found - a stage state saved before a secondary crop's row recorded a
        /// resolvable one, or a rotation the user has since changed - has nothing to be put back to. Clearing its flag
        /// would leave the user's number in the calculation with nothing marking it as theirs, which is the state the
        /// reset exists to prevent, so the override stands.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsKeepsAnOverrideItCannotPutBack()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out var viewItem,
                yieldAssignmentMethod: YieldAssignmentMethod.Custom,
                yieldOnComponentSelectionScreenCrops: 3000);

            // The row can no longer say which crop it came from.
            viewItem.DetailViewItemToComponentSelectionViewItemMap = Guid.NewGuid();

            viewItem.Yield = 4242;
            viewItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsTrue(viewItem.DoNotRecalculateYield,
                "the override was cleared on a row the reset had nothing to put back, so the typed value is now indistinguishable from a calculated one");
            Assert.AreEqual(4242, viewItem.Yield, 0.0001, "the value and its marking have to agree either way");
        }

        /// <summary>
        /// A perennial field cut for hay, built through the same path the details screen uses so that the moisture the
        /// yield was derived from has already been replaced by the hay's by the time the reset runs.
        /// </summary>
        private Farm BuildFarmWithHayedPerennial(out CropViewItem viewItem)
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2016,
                EndYear = 2016,
                BeginOrderingAtStartYearOfRotation = true,
            };

            var crop = new CropViewItem()
            {
                CropType = CropType.TameGrass,
                Year = 2016,
                Area = 1,
                Yield = 1200,
                MoistureContentOfCropPercentage = 80,
            };

            crop.HarvestViewItems.Add(new HarvestViewItem()
            {
                Start = new DateTime(2016, 8, 1),
                ForageActivity = ForageActivities.Hayed,
                TotalNumberOfBalesHarvested = 10,
                BaleWeight = 100,
                MoistureContentAsPercentage = 15,
                HarvestLossPercentage = 10,
            });

            fieldSystemComponent.CropViewItems.Add(crop);

            var farm = new Farm()
            {
                YieldAssignmentMethod = YieldAssignmentMethod.Custom,
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.ICBM,
                },
                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                },
            };

            farm.Components.Add(fieldSystemComponent);

            // The whole build, so PostProcessPerennials runs and replaces the crop moisture with the hay's.
            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            viewItem = stageState.DetailsScreenViewCropViewItems.Single(x => x.Year == 2016);

            return farm;
        }

        /// <summary>
        /// The crops the rows were created from are what a rebuilt screen starts from, so an override marker left on
        /// one of them would pin the value again on the new rows. The reset clears them itself: a caller that cleared
        /// them beforehand would also clear the row flags, and the reset reads those to decide which inputs to put
        /// back.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsClearsTheOverrideFlagsOnTheCropsTheRowsCameFrom()
        {
            var farm = BuildFarmWithDetailsScreenItems(out var viewItem);

            var componentSelectionScreenCrop = farm.FieldSystemComponents
                .Single()
                .CropViewItems
                .Single(crop => crop.Guid == viewItem.DetailViewItemToComponentSelectionViewItemMap);

            componentSelectionScreenCrop.DoNotRecalculateYield = true;
            componentSelectionScreenCrop.DoNotRecalculatePlantCarbonInAgriculturalProduct = true;
            componentSelectionScreenCrop.DoNotRecalculatePercentageReturnedToSoil = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(componentSelectionScreenCrop.DoNotRecalculateYield);
            Assert.IsFalse(componentSelectionScreenCrop.DoNotRecalculatePlantCarbonInAgriculturalProduct);
            Assert.IsFalse(componentSelectionScreenCrop.DoNotRecalculatePercentageReturnedToSoil);
        }

        /// <summary>
        /// The carbon pass freezes a plant carbon it estimated for a later year itself, so a row can come out of the
        /// reset's own derivation carrying a flag the user never set - and the cell would be marked as an override
        /// immediately after the button that clears overrides.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsLeavesNothingMarkedAfterItsOwnDerivation()
        {
            var farm = BuildPerennialFarmWithNoYieldInEitherYear(out var establishmentYear, out var followingYear);

            _resultsService.ResetOverriddenInputs(farm);

            Assert.IsFalse(establishmentYear.DoNotRecalculatePlantCarbonInAgriculturalProduct);
            Assert.IsFalse(followingYear.DoNotRecalculatePlantCarbonInAgriculturalProduct,
                "the carbon pass froze the plant carbon it estimated for this year and the reset left it marked");
        }

        /// <summary>
        /// A stand with nothing to work from in either year, which is the shape that makes the carbon pass estimate a
        /// plant carbon for the following year and freeze it.
        /// </summary>
        private Farm BuildPerennialFarmWithNoYieldInEitherYear(
            out CropViewItem establishmentYear,
            out CropViewItem followingYear)
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2016,
                EndYear = 2017,
                BeginOrderingAtStartYearOfRotation = true,
            };

            fieldSystemComponent.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.TameGrass,
                Year = 2016,
                Area = 1,
                Yield = 0,
            });

            fieldSystemComponent.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.TameGrass,
                Year = 2017,
                Area = 1,
                Yield = 0,
            });

            var farm = new Farm()
            {
                YieldAssignmentMethod = YieldAssignmentMethod.Custom,
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.ICBM,
                },
                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                },
            };

            farm.Components.Add(fieldSystemComponent);

            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            establishmentYear = stageState.DetailsScreenViewCropViewItems.Single(x => x.Year == 2016);
            followingYear = stageState.DetailsScreenViewCropViewItems.Single(x => x.Year == 2017);

            return farm;
        }

        /// <summary>
        /// The button resets every field on the farm, so a second field must not be left out - or missed rows would
        /// keep a value whose marking had been cleared.
        /// </summary>
        [TestMethod]
        public void ResetOverriddenInputsReachesEveryFieldOnTheFarm()
        {
            var farm = BuildFarmWithDetailsScreenItems(
                out var firstFieldItem,
                yieldAssignmentMethod: YieldAssignmentMethod.Custom,
                yieldOnComponentSelectionScreenCrops: 3000);

            var secondField = new FieldSystemComponent()
            {
                StartYear = 2016,
                EndYear = 2016,
                BeginOrderingAtStartYearOfRotation = true,
            };

            secondField.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Barley,
                Year = 2016,
                Area = 1,
                Yield = 1500,
            });

            farm.Components.Add(secondField);

            _resultsService.InitializeStageState(farm);

            var stageState = _resultsService.GetStageState(farm);

            firstFieldItem = stageState.DetailsScreenViewCropViewItems
                .First(x => x.FieldSystemComponentGuid != secondField.Guid);

            var secondFieldItem = stageState.DetailsScreenViewCropViewItems
                .Single(x => x.FieldSystemComponentGuid == secondField.Guid);

            firstFieldItem.Yield = 4242;
            firstFieldItem.DoNotRecalculateYield = true;

            secondFieldItem.Yield = 9999;
            secondFieldItem.DoNotRecalculateYield = true;

            _resultsService.ResetOverriddenInputs(farm);

            Assert.AreEqual(3000, firstFieldItem.Yield, 0.0001, "the first field was not reset");
            Assert.AreEqual(1500, secondFieldItem.Yield, 0.0001, "the second field on the farm was left out of the reset");
        }

        /// <summary>
        /// A farm whose details screen has been built, so the reset has the items the grid binds to rather than the
        /// field's own crop view items.
        /// </summary>
        private Farm BuildFarmWithDetailsScreenItems(
            out CropViewItem viewItem,
            YieldAssignmentMethod yieldAssignmentMethod = YieldAssignmentMethod.Average,
            double yieldOnComponentSelectionScreenCrops = 0)
        {
            var fieldSystemComponent = new FieldSystemComponent()
            {
                StartYear = 2016,
                EndYear = 2017,
                BeginOrderingAtStartYearOfRotation = true,
            };

            fieldSystemComponent.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Wheat,
                Year = 2016,
                Area = 1,
                Yield = yieldOnComponentSelectionScreenCrops,
            });

            fieldSystemComponent.CropViewItems.Add(new CropViewItem()
            {
                CropType = CropType.Oats,
                Year = 2017,
                Area = 1,
                Yield = yieldOnComponentSelectionScreenCrops,
            });

            var farm = new Farm()
            {
                YieldAssignmentMethod = yieldAssignmentMethod,
                Defaults = new Defaults()
                {
                    CarbonModellingStrategy = CarbonModellingStrategies.ICBM,
                },
                GeographicData = new GeographicData()
                {
                    DefaultSoilData = new SoilData(),
                },
            };

            farm.Components.Add(fieldSystemComponent);

            _resultsService.CreateDetailViewItems(farm);

            var stageState = _resultsService.GetStageState(farm);

            viewItem = stageState.DetailsScreenViewCropViewItems.First(x => x.Year == 2016);

            return farm;
        }

        #endregion

        #endregion
    }
}