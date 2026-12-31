using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using H.Core.Calculators.Carbon;
using H.Core.Calculators.Infrastructure;
using H.Core.Calculators.Nitrogen;
using H.Core.Emissions.Results;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.Animals.Beef;
using H.Core.Models.Animals.Dairy;
using H.Core.Models.Animals.Sheep;
using H.Core.Models.Infrastructure;
using H.Core.Models.LandManagement.Fields;
using H.Core.Models.LandManagement.Rotation;
using H.Core.Models.LandManagement.Shelterbelt;
using H.Core.Providers;
using H.Core.Providers.Animals;
using H.Core.Providers.Climate;
using H.Core.Providers.Feed;
using H.Core.Providers.Soil;
using H.Core.Services;
using H.Core.Services.Animals;
using H.Core.Services.LandManagement;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Prism.Events;

namespace H.Core.Test.Services
{
    [TestClass]
    public class FarmResultsServiceTest : UnitTestBase
    {
        #region Fields

        private FarmResultsService _farmResultsService;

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
            var fieldResultsServiceFactory = new Mock<IFieldResultsServiceFactory>();
            fieldResultsServiceFactory.Setup(x => x.Create(It.IsAny<ManureTankStore>()))
                .Returns(() => new FieldCalculationGraph(_fieldResultsService, _n2OEmissionFactorCalculator));

            _farmResultsService = new FarmResultsService(new EventAggregator(), fieldResultsServiceFactory.Object, new ADCalculator(), new Mock<IManureService>().Object, new Mock<IAnimalService>().Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
        }

        #endregion

        #region Tests

        [TestMethod]
        public void TestReplicateFarm()
        {
            #region Init Farm
            var geographicDataProvider = new GeographicDataProvider();
            geographicDataProvider.Initialize();

            var farmToReplicate = new Farm()
            {
                Name = "Farm 1",
                StageStates = new List<StageStateBase>()
                {
                    new FieldSystemDetailsStageState()
                    {
                        DetailsScreenViewCropViewItems = new ObservableCollection<CropViewItem>()
                        {
                            new CropViewItem()
                            {
                                Year = 1985,
                                CropType = CropType.Barley,
                                CropEconomicData =
                                {
                                    ExpectedMarketPrice = 0.88,
                                }
                            }
                        }
                    }
                },
                Longitude = -112,
                Latitude = 49,
                GeographicData = geographicDataProvider.GetGeographicalData(793011),
                PolygonId = 793011,
            };

            farmToReplicate.ClimateData =
                _climateProvider.Get(49, -112, TimeFrame.NineteenNinetyToTwoThousand, farmToReplicate);

            farmToReplicate.GeographicData.CustomYieldData = new List<CustomUserYieldData> { new CustomUserYieldData() };
            farmToReplicate.Components.Add(new SheepComponent());
            farmToReplicate.Components.Add(new FieldSystemComponent()
            {
                CropViewItems = new ObservableCollection<CropViewItem>()
                {
                    new CropViewItem()
                    {
                        Year = 1985,
                        CropType = CropType.Barley,
                        CropEconomicData =
                        {
                            ExpectedMarketPrice = 0.88,
                        }
                    }
                }
                
            });
            #endregion

            // if farmToReplicate.ClimateData is null, there was an exception thrown (i.e. 502 Gateway Error) or etc. during the NASA Api Call 
            // return early to prevent unhandled exceptions or errors that lead to a failed test
            if (farmToReplicate.ClimateData == null)
            {
                return;
            } 

            var result = _farmResultsService.ReplicateFarm(farmToReplicate);

            //GUID
            Assert.AreNotEqual(result.Guid, farmToReplicate.Guid);

            //Defaults
            farmToReplicate.Defaults.CarbonConcentration = 55;
            Assert.AreNotEqual(result.Defaults.CarbonConcentration, 55, "Assert that a copy of the defaults are made (they don't reference same object");

            //Stage States
            Assert.AreEqual(result.StageStates.OfType<FieldSystemDetailsStageState>().Single().DetailsScreenViewCropViewItems.Count, 1, "Assert that stage state was copied");

            //climate data
            Assert.AreEqual(result.ClimateData.TemperatureData.GetMeanAnnualTemperature(), farmToReplicate.ClimateData.TemperatureData.GetMeanAnnualTemperature());
            farmToReplicate.ClimateData = _climateProvider.Get(50, -105, TimeFrame.NineteenNinetyToTwoThousand, farmToReplicate);

            if (farmToReplicate.ClimateData == null)
            {
                return;
            }

            Assert.AreNotEqual(result.ClimateData.TemperatureData.GetMeanAnnualTemperature(), farmToReplicate.ClimateData.TemperatureData.GetMeanAnnualTemperature(), "Assert that climate data was copied");

            //DailyClimateData
            Assert.AreNotEqual(result.ClimateData.DailyClimateData[0].MeanDailyAirTemperature, farmToReplicate.ClimateData.DailyClimateData[0].MeanDailyAirTemperature);

            //latitude & Longitude
            Assert.AreEqual(result.Latitude, farmToReplicate.Latitude);
            farmToReplicate.Latitude = 11;
            farmToReplicate.Longitude = 11;
            Assert.AreNotEqual(result.Latitude, farmToReplicate.Latitude);
            Assert.AreNotEqual(result.Longitude, farmToReplicate.Longitude);

            //DefaultSoilData
            Assert.AreEqual(result.GeographicData.DefaultSoilData.BulkDensity, farmToReplicate.GeographicData.DefaultSoilData.BulkDensity);
            farmToReplicate.GeographicData.DefaultSoilData.BulkDensity = 22;
            Assert.AreNotEqual(result.GeographicData.DefaultSoilData.BulkDensity, farmToReplicate.GeographicData.DefaultSoilData.BulkDensity);

            //CustomUserYieldData
            Assert.AreEqual(result.GeographicData.CustomYieldData[0].Yield, farmToReplicate.GeographicData.CustomYieldData[0].Yield);
            farmToReplicate.GeographicData.CustomYieldData[0].Yield = 2323;
            Assert.AreNotEqual(result.GeographicData.CustomYieldData[0].Yield, farmToReplicate.GeographicData.CustomYieldData[0].Yield);

            //Components
            Assert.AreEqual(result.Components.Count, farmToReplicate.Components.Count);
            Assert.AreEqual(result.Components[0].ComponentCategory, farmToReplicate.Components[0].ComponentCategory);
            farmToReplicate.Components.Add(new CowCalfComponent());
            Assert.AreNotEqual(result.Components.Count, farmToReplicate.Components.Count);

            //economics
            //check the economics copied over correctly
            Assert.AreEqual(
                farmToReplicate.FieldSystemComponents.ElementAt(0).CropViewItems[0].CropEconomicData
                    .ExpectedMarketPrice,
                result.FieldSystemComponents.ElementAt(0).CropViewItems[0].CropEconomicData.ExpectedMarketPrice);
            result.FieldSystemComponents.ElementAt(0).CropViewItems[0].CropEconomicData.ExpectedMarketPrice = 99;
            //true copy won't affect the original
            Assert.AreNotEqual(
                farmToReplicate.FieldSystemComponents.ElementAt(0).CropViewItems[0].CropEconomicData
                    .ExpectedMarketPrice,
                result.FieldSystemComponents.ElementAt(0).CropViewItems[0].CropEconomicData.ExpectedMarketPrice);
        }

        [TestMethod]
        public void TestCopiedAnimalGroupsInReplicatedFarm()
        {
            Farm farm = new Farm()
            {
                Components = new ObservableCollection<ComponentBase>()
                {
                    new DairyComponent()
                },
                ClimateData = new ClimateData(),
                GeographicData = new GeographicData(),
            };
            var farmDairyComponent = (DairyComponent)farm.Components[0];
            var farmGroups = farmDairyComponent.Groups;
            farmGroups.Add(new AnimalGroup()
            {
                GroupType = AnimalType.Dairy,
            });

            var replicateFarm = _farmResultsService.ReplicateFarm(farm);

            var replicateComponent = (DairyComponent)replicateFarm.Components[0];
            var replicateGroups = replicateComponent.Groups;
            Assert.AreEqual(farmGroups.Count, replicateGroups.Count);
        }

        [TestMethod]
        public void TestCalculateAdResults()
        {
            var farm = new Farm();
            var animalGroup = new AnimalGroup()
            {
                GroupType = AnimalType.BeefCow,
                Name = "Test Beef Cows",
            };

            var managementPeriod = new ManagementPeriod()
            {
                AnimalGroupGuid = animalGroup.Guid,
                Name = "Test Management Period #1",
            };

            animalGroup.ManagementPeriods.Add(managementPeriod);

            var animalComponent = new CowCalfComponent();
            animalComponent.Groups.Add(animalGroup);
            farm.Components.Add(animalComponent);

            var componentToReplicate = new AnaerobicDigestionComponent()
            {
                ManagementPeriodViewItems = new ObservableCollection<ADManagementPeriodViewItem>()
                {
                    new ADManagementPeriodViewItem()
                    {
                        ManagementPeriod = managementPeriod,
                        AnimalComponent = animalComponent,
                        AnimalGroup = animalGroup,
                        DailyPercentageOfManureAdded = 11,
                        FlowRate = 11,
                    },
                },
                AnaerobicDigestionViewItem = new AnaerobicDigestionViewItem()
                {
                    ManureSubstrateViewItems = new ObservableCollection<ManureSubstrateViewItem>()
                    {
                        new ManureSubstrateViewItem()
                        {
                            FlowRate = 11,
                            ManureStateType = ManureStateType.SolidStorage,
                        }
                    },
                    CropResiduesSubstrateViewItems = new ObservableCollection<CropResidueSubstrateViewItem>()
                    {
                        new CropResidueSubstrateViewItem()
                        {
                            CropType = CropType.Barley,
                            FlowRate = 11,
                        }
                    },
                    FarmResiduesSubstrateViewItems = new ObservableCollection<FarmResiduesSubstrateViewItem>()
                    {
                        new FarmResiduesSubstrateViewItem()
                        {
                            FlowRate = 11,
                            FarmResidueType = FarmResidueType.FoodWaste,
                        }
                    },
                }
            };

            farm.Components.Add(componentToReplicate);

            var replicateFarm = _farmResultsService.ReplicateFarm(farm);

            // Check that replicated animal components have been copied in to new AD component correctly and old animal components were not modified
            Assert.IsTrue(farm.AnimalComponents.Contains(animalComponent));

            // Check that animal component in the AD Component is the same as the animal component in the farm
            Assert.IsTrue(replicateFarm.AnimalComponents.Contains(replicateFarm.GetAnaerobicDigestionComponent().ManagementPeriodViewItems[0].AnimalComponent));

            // Ensure that the animal component in the original AD component has different GUID to the animal component in the replicated AD component
            Assert.AreNotEqual(farm.GetAnaerobicDigestionComponent().ManagementPeriodViewItems[0].AnimalComponent.Guid, replicateFarm.GetAnaerobicDigestionComponent().ManagementPeriodViewItems[0].AnimalComponent.Guid);
        }

        #endregion

        #region Replicated field inputs

        /// <summary>
        /// A farm with a hay field and a pasture. The pasture's crop holds a hay import taken from the hay field and a
        /// digestate application, and the pasture has a cover crop with a fertilizer application of its own.
        /// </summary>
        private static Farm CreateFarmWithFieldInputs(out FieldSystemComponent hayField, out FieldSystemComponent pasture)
        {
            var farm = new Farm { Name = "Original" };

            hayField = new FieldSystemComponent { Name = "Hay field" };
            hayField.CropViewItems.Add(new CropViewItem { CropType = CropType.TameLegume, Year = 2024 });
            farm.Components.Add(hayField);

            pasture = new FieldSystemComponent { Name = "Pasture" };

            var crop = new CropViewItem { CropType = CropType.TameGrass, Year = 2024 };
            crop.HayImportViewItems.Add(new HayImportViewItem
            {
                NumberOfBales = 30,
                BaleWeight = 450,
                SourceOfBales = ResourceSourceLocation.OnFarm,
                FieldSourceGuid = hayField.Guid,
            });
            crop.DigestateApplicationViewItems.Add(new DigestateApplicationViewItem { AmountAppliedPerHectare = 1000 });
            pasture.CropViewItems.Add(crop);

            var coverCrop = new CropViewItem { CropType = CropType.Oats, Year = 2024 };
            coverCrop.FertilizerApplicationViewItems.Add(new FertilizerApplicationViewItem { AmountOfBlendedProductApplied = 25 });
            pasture.CoverCrops.Add(coverCrop);

            farm.Components.Add(pasture);

            return farm;
        }

        private static FieldSystemComponent GetField(Farm farm, string name)
        {
            return farm.FieldSystemComponents.Single(x => x.Name == name);
        }

        [TestMethod]
        public void ReplicateFarmCopiesHayImports()
        {
            var farm = CreateFarmWithFieldInputs(out _, out _);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var hayImports = GetField(copy, "Pasture").CropViewItems.Single().HayImportViewItems;
            Assert.AreEqual(1, hayImports.Count, "the copy should hold the hay import");
            Assert.AreEqual(30, hayImports.Single().NumberOfBales);
            Assert.AreEqual(450, hayImports.Single().BaleWeight);
        }

        [TestMethod]
        public void ReplicateFarmGivesTheCopyItsOwnHayImports()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var original = pasture.CropViewItems.Single().HayImportViewItems.Single();

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copied = GetField(copy, "Pasture").CropViewItems.Single().HayImportViewItems.FirstOrDefault();
            Assert.IsNotNull(copied, "the copy holds no hay import");
            Assert.AreNotSame(original, copied, "the copy holds the original farm's hay import, so editing one farm edits the other");
        }

        [TestMethod]
        public void ReplicateFarmPointsHayImportsAtTheCopiedSourceField()
        {
            var farm = CreateFarmWithFieldInputs(out var hayField, out _);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copied = GetField(copy, "Pasture").CropViewItems.Single().HayImportViewItems.FirstOrDefault();
            Assert.IsNotNull(copied, "the copy holds no hay import");
            Assert.AreEqual(GetField(copy, "Hay field").Guid, copied.FieldSourceGuid,
                "the copy's hay import should name the copy's own hay field as its source");
            Assert.AreNotEqual(hayField.Guid, copied.FieldSourceGuid);
            Assert.AreEqual(hayField.Guid, GetField(farm, "Pasture").CropViewItems.Single().HayImportViewItems.Single().FieldSourceGuid,
                "the hay import of the farm being copied should still name its own hay field");
        }

        [TestMethod]
        public void ReplicateFarmCopiesDigestateApplications()
        {
            var farm = CreateFarmWithFieldInputs(out _, out _);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var applications = GetField(copy, "Pasture").CropViewItems.Single().DigestateApplicationViewItems;
            Assert.AreEqual(1, applications.Count, "the copy should hold the digestate application");
            Assert.AreEqual(1000, applications.Single().AmountAppliedPerHectare);
        }

        [TestMethod]
        public void ReplicateFarmGivesTheCopyItsOwnDigestateApplications()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var original = pasture.CropViewItems.Single().DigestateApplicationViewItems.Single();

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copied = GetField(copy, "Pasture").CropViewItems.Single().DigestateApplicationViewItems.FirstOrDefault();
            Assert.IsNotNull(copied, "the copy holds no digestate application");
            Assert.AreNotSame(original, copied, "the copy holds the original farm's digestate application, so editing one farm edits the other");
        }

        [TestMethod]
        public void ReplicateFarmCopiesCoverCrops()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var coverCrops = GetField(copy, "Pasture").CoverCrops;
            Assert.AreEqual(1, coverCrops.Count, "the copy should hold the cover crop");
            Assert.AreEqual(CropType.Oats, coverCrops.Single().CropType);
            Assert.AreEqual(2024, coverCrops.Single().Year);
            Assert.AreNotSame(pasture.CoverCrops.Single(), coverCrops.Single(), "the copy should hold a cover crop of its own");
        }

        [TestMethod]
        public void ReplicateFarmCopiesTheEntriesOnACoverCrop()
        {
            var farm = CreateFarmWithFieldInputs(out _, out _);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var coverCrop = GetField(copy, "Pasture").CoverCrops.FirstOrDefault();
            Assert.IsNotNull(coverCrop, "the copy holds no cover crop");
            Assert.AreEqual(1, coverCrop.FertilizerApplicationViewItems.Count, "the copy's cover crop should hold its fertilizer application");
            Assert.AreEqual(25, coverCrop.FertilizerApplicationViewItems.Single().AmountOfBlendedProductApplied);
        }

        /// <summary>
        /// A fertilizer application recalculates the amounts applied when its blend changes, so the copy needs a
        /// blend of its own that it listens to, holding the same values.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmGivesFertilizerApplicationsTheirOwnBlend()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var original = pasture.CoverCrops.Single().FertilizerApplicationViewItems.Single();
            original.FertilizerBlendData.PercentageNitrogen = 46;
            original.AmountOfBlendedProductApplied = 100;

            // An amount other than the blend's share of the product, as when the amount of nitrogen is entered
            original.AmountOfNitrogenApplied = 40;

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copied = GetField(copy, "Pasture").CoverCrops.Single().FertilizerApplicationViewItems.Single();
            Assert.AreNotSame(original.FertilizerBlendData, copied.FertilizerBlendData, "the copy holds the original farm's fertilizer blend");
            Assert.AreEqual(46, copied.FertilizerBlendData.PercentageNitrogen, 1e-9);
            Assert.AreEqual(100, copied.AmountOfBlendedProductApplied, 1e-9);
            Assert.AreEqual(40, copied.AmountOfNitrogenApplied, 1e-9, "the copy should hold the amount of nitrogen of the application it was copied from");

            copied.FertilizerBlendData.PercentageNitrogen = 20;

            Assert.AreEqual(46, original.FertilizerBlendData.PercentageNitrogen, 1e-9, "changing the copy's blend changed the original farm's");
            Assert.AreEqual(40, original.AmountOfNitrogenApplied, 1e-9, "changing the copy's blend changed the original farm's application");
            Assert.AreEqual(20, copied.AmountOfNitrogenApplied, 1e-9, "the copy's application should follow its own blend");
        }

        [TestMethod]
        public void ReplicateFarmGivesManureAndDigestateApplicationsTheirOwnComposition()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var crop = pasture.CropViewItems.Single();

            var manureApplication = new ManureApplicationViewItem();
            manureApplication.DefaultManureCompositionData.NitrogenContent = 0.7;
            crop.ManureApplicationViewItems.Add(manureApplication);

            var digestateApplication = crop.DigestateApplicationViewItems.Single();
            digestateApplication.DefaultManureCompositionData = new DefaultManureCompositionData { NitrogenContent = 0.3 };

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedCrop = GetField(copy, "Pasture").CropViewItems.Single();

            var copiedManureComposition = copiedCrop.ManureApplicationViewItems.Single().DefaultManureCompositionData;
            Assert.AreNotSame(manureApplication.DefaultManureCompositionData, copiedManureComposition, "the copy holds the original farm's manure composition");
            Assert.AreEqual(0.7, copiedManureComposition.NitrogenContent, 1e-9);

            var copiedDigestateComposition = copiedCrop.DigestateApplicationViewItems.Single().DefaultManureCompositionData;
            Assert.AreNotSame(digestateApplication.DefaultManureCompositionData, copiedDigestateComposition, "the copy holds the original farm's digestate composition");
            Assert.AreEqual(0.3, copiedDigestateComposition.NitrogenContent, 1e-9);
        }

        /// <summary>
        /// The IPCC Tier 2 calculation writes its factors and results into the objects a crop holds, so a crop and a
        /// details screen row of the copy each need their own.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmGivesCropsAndDetailsScreenRowsTheirOwnIpccTier2FactorsAndResults()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var crop = pasture.CropViewItems.Single();
            SetIpccTier2Values(crop);

            var row = new CropViewItem { CropType = CropType.TameGrass, Year = 2024, FieldSystemComponentGuid = pasture.Guid };
            SetIpccTier2Values(row);
            var stageState = new FieldSystemDetailsStageState { IsInitialized = true };
            stageState.DetailsScreenViewCropViewItems.Add(row);
            farm.StageStates.Add(stageState);

            var copy = _farmResultsService.ReplicateFarm(farm);

            AssertOwnIpccTier2Values(crop, GetField(copy, "Pasture").CropViewItems.Single());
            AssertOwnIpccTier2Values(row, copy.StageStates.OfType<FieldSystemDetailsStageState>().Single().DetailsScreenViewCropViewItems.Single());
        }

        private static void SetIpccTier2Values(CropViewItem cropViewItem)
        {
            cropViewItem.IpccTier2CarbonResults.ActivePool = 12;
            cropViewItem.IpccTier2NitrogenResults.SlowPool = 3;
            cropViewItem.MonthlyIpccTier2WaterFactors.January = 0.7;
            cropViewItem.MonthlyIpccTier2TemperatureFactors.July = 0.9;
        }

        private static void AssertOwnIpccTier2Values(CropViewItem original, CropViewItem copied)
        {
            Assert.AreNotSame(original.IpccTier2CarbonResults, copied.IpccTier2CarbonResults, "the copy holds the original farm's carbon results");
            Assert.AreNotSame(original.IpccTier2NitrogenResults, copied.IpccTier2NitrogenResults, "the copy holds the original farm's nitrogen results");
            Assert.AreNotSame(original.MonthlyIpccTier2WaterFactors, copied.MonthlyIpccTier2WaterFactors, "the copy holds the original farm's water factors");
            Assert.AreNotSame(original.MonthlyIpccTier2TemperatureFactors, copied.MonthlyIpccTier2TemperatureFactors, "the copy holds the original farm's temperature factors");

            Assert.AreEqual(12, copied.IpccTier2CarbonResults.ActivePool, 1e-9);
            Assert.AreEqual(3, copied.IpccTier2NitrogenResults.SlowPool, 1e-9);
            Assert.AreEqual(0.7, copied.MonthlyIpccTier2WaterFactors.January, 1e-9);
            Assert.AreEqual(0.9, copied.MonthlyIpccTier2TemperatureFactors.July, 1e-9);
        }

        /// <summary>
        /// The copy holds the climate normals of the farm it was copied from, including a growing season total that
        /// is not the sum of its months, in objects of its own that recalculate that total when a month changes.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmGivesTheCopyItsOwnClimateNormals()
        {
            var farm = CreateFarmWithFieldInputs(out _, out _);
            var climateData = farm.ClimateData;
            climateData.PrecipitationData.January = 10;
            climateData.PrecipitationData.GrowingSeasonPrecipitation = 321;
            climateData.EvapotranspirationData.June = 95;
            climateData.EvapotranspirationData.GrowingSeasonEvapotranspiration = 432;
            climateData.TemperatureData.July = 18;
            climateData.BarnTemperatureData.January = 5;

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedClimateData = copy.ClimateData;
            Assert.AreNotSame(climateData.PrecipitationData, copiedClimateData.PrecipitationData, "the copy holds the original farm's precipitation normals");
            Assert.AreNotSame(climateData.EvapotranspirationData, copiedClimateData.EvapotranspirationData, "the copy holds the original farm's evapotranspiration normals");
            Assert.AreNotSame(climateData.TemperatureData, copiedClimateData.TemperatureData, "the copy holds the original farm's temperature normals");
            Assert.AreNotSame(climateData.BarnTemperatureData, copiedClimateData.BarnTemperatureData, "the copy holds the original farm's barn temperature normals");

            Assert.AreEqual(10, copiedClimateData.PrecipitationData.January, 1e-9);
            Assert.AreEqual(321, copiedClimateData.PrecipitationData.GrowingSeasonPrecipitation, 1e-9);
            Assert.AreEqual(95, copiedClimateData.EvapotranspirationData.June, 1e-9);
            Assert.AreEqual(432, copiedClimateData.EvapotranspirationData.GrowingSeasonEvapotranspiration, 1e-9);
            Assert.AreEqual(18, copiedClimateData.TemperatureData.July, 1e-9);
            Assert.AreEqual(5, copiedClimateData.BarnTemperatureData.January, 1e-9);

            copiedClimateData.PrecipitationData.June = 99;

            Assert.AreEqual(0, climateData.PrecipitationData.June, 1e-9, "changing the copy's precipitation changed the original farm's");
            Assert.AreEqual(321, climateData.PrecipitationData.GrowingSeasonPrecipitation, 1e-9, "changing the copy's precipitation changed the original farm's growing season total");
            Assert.AreEqual(copiedClimateData.PrecipitationData.CalculateGrowingSeasonPrecipitation(), copiedClimateData.PrecipitationData.GrowingSeasonPrecipitation, 1e-9,
                "the copy should recalculate its growing season total when a month changes");
        }

        /// <summary>
        /// The details screen rebuilds its rows from the fields when the stage state is not initialized, which discards
        /// every value entered on that screen.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmKeepsTheDetailsScreenRowsInitialized()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var stageState = new FieldSystemDetailsStageState { IsInitialized = true };
            stageState.DetailsScreenViewCropViewItems.Add(new CropViewItem
            {
                CropType = CropType.TameGrass,
                Year = 2024,
                FieldSystemComponentGuid = pasture.Guid,
            });
            farm.StageStates.Add(stageState);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedStageState = copy.StageStates.OfType<FieldSystemDetailsStageState>().Single();
            Assert.AreEqual(1, copiedStageState.DetailsScreenViewCropViewItems.Count);
            Assert.IsTrue(copiedStageState.IsInitialized, "the copy's details screen rows are marked as not yet built");
        }

        /// <summary>
        /// A details screen row names the crop or cover crop it was created from, which is how the row is put back to
        /// the values entered for that crop.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmPointsDetailsScreenRowsAtTheCopiedCrops()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            var stageState = new FieldSystemDetailsStageState { IsInitialized = true };
            stageState.DetailsScreenViewCropViewItems.Add(new CropViewItem
            {
                CropType = CropType.TameGrass,
                Year = 2024,
                FieldSystemComponentGuid = pasture.Guid,
                DetailViewItemToComponentSelectionViewItemMap = pasture.CropViewItems.Single().Guid,
            });
            stageState.DetailsScreenViewCropViewItems.Add(new CropViewItem
            {
                CropType = CropType.Oats,
                Year = 2024,
                IsSecondaryCrop = true,
                FieldSystemComponentGuid = pasture.Guid,
                DetailViewItemToComponentSelectionViewItemMap = pasture.CoverCrops.Single().Guid,
            });
            farm.StageStates.Add(stageState);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedPasture = GetField(copy, "Pasture");
            var rows = copy.StageStates.OfType<FieldSystemDetailsStageState>().Single().DetailsScreenViewCropViewItems;
            Assert.AreEqual(copiedPasture.CropViewItems.Single().Guid, rows.Single(x => x.IsSecondaryCrop == false).DetailViewItemToComponentSelectionViewItemMap,
                "the main crop's row should name the copy's own crop");
            Assert.AreEqual(copiedPasture.CoverCrops.Single().Guid, rows.Single(x => x.IsSecondaryCrop).DetailViewItemToComponentSelectionViewItemMap,
                "the cover crop's row should name the copy's own cover crop");
        }

        [TestMethod]
        public void ReplicateFarmGivesDetailsScreenRowsTheirOwnEntries()
        {
            var farm = CreateFarmWithFieldInputs(out var hayField, out var pasture);
            var row = new CropViewItem { CropType = CropType.TameGrass, Year = 2024, FieldSystemComponentGuid = pasture.Guid };
            row.ManureApplicationViewItems.Add(new ManureApplicationViewItem { AmountOfManureAppliedPerHectare = 500 });
            row.HayImportViewItems.Add(new HayImportViewItem { NumberOfBales = 30, FieldSourceGuid = hayField.Guid });

            var stageState = new FieldSystemDetailsStageState { IsInitialized = true };
            stageState.DetailsScreenViewCropViewItems.Add(row);
            farm.StageStates.Add(stageState);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedRow = copy.StageStates.OfType<FieldSystemDetailsStageState>().Single().DetailsScreenViewCropViewItems.Single();
            Assert.AreEqual(row.Guid, copiedRow.Guid, "a row keeps its guid");
            Assert.AreEqual(500, copiedRow.ManureApplicationViewItems.Single().AmountOfManureAppliedPerHectare);
            Assert.AreNotSame(row.ManureApplicationViewItems.Single(), copiedRow.ManureApplicationViewItems.Single(),
                "the copy's row holds the original farm's manure application");
            Assert.AreNotSame(row.HayImportViewItems.Single(), copiedRow.HayImportViewItems.Single(),
                "the copy's row holds the original farm's hay import");
            Assert.AreEqual(GetField(copy, "Hay field").Guid, copiedRow.HayImportViewItems.Single().FieldSourceGuid,
                "the hay import on the copy's row should name the copy's own hay field as its source");
            Assert.AreEqual(hayField.Guid, row.HayImportViewItems.Single().FieldSourceGuid,
                "the hay import on the row of the farm being copied should still name its own hay field");
        }

        /// <summary>
        /// A grazing period on a crop names the animal component, group and management period that graze it, which is
        /// how the animals' results are found for the field.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmPointsGrazingPeriodsAtTheCopiedAnimals()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);

            var managementPeriod = new ManagementPeriod { Name = "Summer pasture" };
            var group = new AnimalGroup { Name = "Cows" };
            group.ManagementPeriods.Add(managementPeriod);
            var animalComponent = new CowCalfComponent();
            animalComponent.Groups.Add(group);
            farm.Components.Add(animalComponent);

            pasture.CropViewItems.Single().GrazingViewItems.Add(new GrazingViewItem
            {
                AnimalComponentGuid = animalComponent.Guid,
                AnimalGroupGuid = group.Guid,
                ManagementPeriodGuid = managementPeriod.Guid,
            });

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedAnimalComponent = copy.AnimalComponents.Single();
            var copiedGroup = copiedAnimalComponent.Groups.Single();
            var copiedGrazingPeriod = GetField(copy, "Pasture").CropViewItems.Single().GrazingViewItems.Single();
            Assert.AreEqual(copiedAnimalComponent.Guid, copiedGrazingPeriod.AnimalComponentGuid, "the grazing period should name the copy's own animal component");
            Assert.AreEqual(copiedGroup.Guid, copiedGrazingPeriod.AnimalGroupGuid, "the grazing period should name the copy's own animal group");
            Assert.AreEqual(copiedGroup.ManagementPeriods.Single().Guid, copiedGrazingPeriod.ManagementPeriodGuid, "the grazing period should name the copy's own management period");
        }

        [TestMethod]
        public void ReplicateFarmCopiesFieldLevelSoilData()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            pasture.UseFieldLevelSoilData = true;
            pasture.SoilData.ProportionOfClayInSoil = 0.42;

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedPasture = GetField(copy, "Pasture");
            Assert.IsTrue(copiedPasture.UseFieldLevelSoilData, "the copy's field should still use its own soil");
            Assert.AreEqual(0.42, copiedPasture.SoilData.ProportionOfClayInSoil, 1e-9);
            Assert.AreNotSame(pasture.SoilData, copiedPasture.SoilData, "the copy's field should hold soil data of its own");
        }

        [TestMethod]
        public void ReplicateFarmCopiesHistoricalAndProjectedPeriods()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);

            var historical = new FieldSystemComponent { Name = "Pasture (historical)", StartYear = 1985, EndYear = 2000 };
            historical.CropViewItems.Add(new CropViewItem { CropType = CropType.Barley, Year = 2000 });
            pasture.HistoricalComponents.Add(historical);

            var projected = new FieldSystemComponent { Name = "Pasture (projected)", StartYear = 2025, EndYear = 2040 };
            projected.CropViewItems.Add(new CropViewItem { CropType = CropType.Wheat, Year = 2040 });
            pasture.ProjectedComponents.Add(projected);

            var copy = _farmResultsService.ReplicateFarm(farm);

            var copiedPasture = GetField(copy, "Pasture");
            Assert.AreEqual(1, copiedPasture.HistoricalComponents.Count, "the copy should hold the field's historical period");
            Assert.AreEqual(1, copiedPasture.ProjectedComponents.Count, "the copy should hold the field's projected period");

            var copiedHistorical = (FieldSystemComponent)copiedPasture.HistoricalComponents.Single();
            Assert.AreNotSame(historical, copiedHistorical, "the copy should hold a historical period of its own");
            Assert.AreEqual(1985, copiedHistorical.StartYear);
            Assert.AreEqual(2000, copiedHistorical.EndYear);
            Assert.AreEqual(historical.Start, copiedHistorical.Start);
            Assert.AreEqual(historical.End, copiedHistorical.End);
            Assert.AreEqual(CropType.Barley, copiedHistorical.CropViewItems.Single().CropType);
            Assert.AreEqual(copiedPasture.Guid, copiedHistorical.CurrentPeriodComponentGuid, "a period should name the copy's field as its current period");

            var copiedProjected = (FieldSystemComponent)copiedPasture.ProjectedComponents.Single();
            Assert.AreEqual(2025, copiedProjected.StartYear);
            Assert.AreEqual(2040, copiedProjected.EndYear);
            Assert.AreEqual(CropType.Wheat, copiedProjected.CropViewItems.Single().CropType);
            Assert.AreEqual(copiedPasture.Guid, copiedProjected.CurrentPeriodComponentGuid, "a period should name the copy's field as its current period");

            Assert.AreEqual(pasture.StartYear, copiedPasture.StartYear, "adding the periods should leave the field's own years as they were copied");
            Assert.AreEqual(pasture.EndYear, copiedPasture.EndYear, "adding the periods should leave the field's own years as they were copied");
        }

        [TestMethod]
        public void ReplicateFarmCopiesShelterbelts()
        {
            var farm = CreateFarmWithFieldInputs(out _, out _);
            var shelterbelt = new ShelterbeltComponent { Name = "Shelterbelt" };
            var row = shelterbelt.NewRowData();
            row.Length = 250;
            var treeGroup = row.NewTreeGroupData();
            treeGroup.PlantedTreeCount = 40;
            farm.Components.Add(shelterbelt);

            var copy = _farmResultsService.ReplicateFarm(farm);

            Assert.AreEqual(1, copy.Components.OfType<ShelterbeltComponent>().Count(), "the copy should hold the shelterbelt");

            var copiedShelterbelt = copy.Components.OfType<ShelterbeltComponent>().Single();
            Assert.AreNotSame(shelterbelt, copiedShelterbelt, "the copy should hold a shelterbelt of its own");
            Assert.AreEqual("Shelterbelt", copiedShelterbelt.Name);

            var copiedRow = copiedShelterbelt.RowData.Single();
            Assert.AreNotSame(row, copiedRow, "the copy's shelterbelt should hold a row of its own");
            Assert.AreEqual(250, copiedRow.Length, 1e-9);
            Assert.AreEqual(copiedShelterbelt.Guid, copiedRow.ParentShelterbeltComponent, "the row should name the shelterbelt it belongs to");

            var copiedTreeGroup = copiedRow.TreeGroupData.Single();
            Assert.AreNotSame(treeGroup, copiedTreeGroup, "the copy's row should hold a tree group of its own");
            Assert.AreEqual(40, copiedTreeGroup.PlantedTreeCount, 1e-9);
            Assert.AreEqual(copiedRow.Guid, copiedTreeGroup.ParentRowData, "the tree group should name the row it belongs to");
        }

        /// <summary>
        /// A rotation holds a stand-in for each field it created on the farm, which names that field by guid, and the
        /// fields it created are marked as belonging to it and are left out of the list of components.
        /// </summary>
        [TestMethod]
        public void ReplicateFarmCopiesRotations()
        {
            var farm = CreateFarmWithFieldInputs(out _, out var pasture);
            pasture.IsPartOfRotationComponent = true;
            pasture.HideComponentInListOfMyComponents = true;

            var rotation = new RotationComponent { Name = "Rotation" };
            var rotationCrop = new CropViewItem { CropType = CropType.TameGrass, Year = 2024 };
            rotation.FieldSystemComponent.CropViewItems.Add(rotationCrop);
            rotation.FieldSystemComponentsMappedByViewItems.Add(new MappedFieldComponents
            {
                CropViewItem = rotationCrop,
                FieldSystemComponent = new FieldSystemComponent { Guid = pasture.Guid, Name = pasture.Name },
            });
            farm.Components.Add(rotation);

            var copy = _farmResultsService.ReplicateFarm(farm);

            Assert.AreEqual(1, copy.Components.OfType<RotationComponent>().Count(), "the copy should hold the rotation");

            var copiedRotation = copy.Components.OfType<RotationComponent>().Single();
            var copiedPasture = GetField(copy, "Pasture");
            Assert.AreNotSame(rotation, copiedRotation, "the copy should hold a rotation of its own");
            Assert.AreEqual(CropType.TameGrass, copiedRotation.FieldSystemComponent.CropViewItems.Single().CropType);
            Assert.AreEqual(copiedPasture.Guid, copiedRotation.FieldSystemComponentsMappedByViewItems.Single().FieldSystemComponent.Guid,
                "the rotation should name the copy's own field");
            Assert.AreEqual(pasture.Guid, rotation.FieldSystemComponentsMappedByViewItems.Single().FieldSystemComponent.Guid,
                "the rotation of the farm being copied should still name its own field");
            Assert.IsTrue(copiedPasture.IsPartOfRotationComponent, "the copy's field should still belong to the rotation");
            Assert.IsTrue(copiedPasture.HideComponentInListOfMyComponents, "the copy's field should still be left out of the list of components");
            Assert.AreEqual(2, copy.FieldSystemComponents.Count(), "the rotation's own fields are not fields of the farm");
        }

        /// <summary>
        /// Follows a copied farm to the details screen, which builds its rows when the stage state is not initialized.
        /// The field's cover crop has a row for every year on the farm being copied and should have the same on the copy.
        /// </summary>
        [TestMethod]
        public void DetailsScreenRowsOfAReplicatedFarmKeepTheCoverCrop()
        {
            this.ReplicateAndOpenDetailsScreen(false, out var original, out var copy);

            Assert.AreEqual(original.CoverCropRows.Count, copy.CoverCropRows.Count,
                "the copy's details screen should hold the same cover crop rows");
        }

        /// <summary>
        /// The cover crop's residue is part of the carbon input of its year, so the year's input and soil carbon on
        /// the copy should match the farm it was copied from.
        /// </summary>
        [TestMethod]
        public void CarbonResultsOfAReplicatedFarmIncludeTheCoverCrop()
        {
            this.ReplicateAndOpenDetailsScreen(false, out var original, out var copy);

            Assert.AreEqual(original.TotalCarbonInputs, copy.TotalCarbonInputs, 1e-6,
                "the copy's carbon input for the cover crop's year should match the farm it was copied from");
            Assert.AreEqual(original.SoilCarbon, copy.SoilCarbon, 1e-6,
                "the copy's soil carbon for the cover crop's year should match the farm it was copied from");
        }

        /// <summary>
        /// Rows built again from the copy's fields come from the copied crops and cover crops alone, so they should
        /// give what the rows of the farm being copied give.
        /// </summary>
        [TestMethod]
        public void DetailsScreenRowsBuiltAgainOnAReplicatedFarmGiveTheSameCarbonResults()
        {
            this.ReplicateAndOpenDetailsScreen(true, out var original, out var copy);

            Assert.AreEqual(original.CoverCropRows.Count, copy.CoverCropRows.Count,
                "the copy's details screen should hold the same cover crop rows");
            Assert.AreEqual(original.TotalCarbonInputs, copy.TotalCarbonInputs, 1e-6,
                "the copy's carbon input for the cover crop's year should match the farm it was copied from");
            Assert.AreEqual(original.SoilCarbon, copy.SoilCarbon, 1e-6,
                "the copy's soil carbon for the cover crop's year should match the farm it was copied from");
        }

        private class DetailsScreenOutcome
        {
            public List<CropViewItem> CoverCropRows { get; set; }

            /// <summary>
            /// (kg C ha^-1) The carbon input of the main crop and any secondary crop of the year together.
            /// </summary>
            public double TotalCarbonInputs { get; set; }

            /// <summary>
            /// (kg C ha^-1)
            /// </summary>
            public double SoilCarbon { get; set; }
        }

        /// <summary>
        /// Gives a field of the Farm4 fixture an oats cover crop, builds the details screen rows, replicates the farm
        /// and then does for the copy what the details screen does when it opens: it builds the rows if the stage
        /// state is not initialized. The rows of the copy can also be built again regardless.
        /// </summary>
        private void ReplicateAndOpenDetailsScreen(bool buildRowsAgain, out DetailsScreenOutcome original, out DetailsScreenOutcome copy)
        {
            var farm = new Storage().GetFarmsFromExportFile(GetFixtureFilePath("Farm4.json")).Single();
            var field = GetField(farm, "Field #2");
            var coverCrop = field.CoverCrops.Single();
            coverCrop.CropType = CropType.Oats;

            base._initializationService.ReInitializeFarms(new[] { farm });

            var service = this.BuildFieldResultsService(farm);
            service.InitializeStageState(farm);

            original = GetOutcome(service, farm, field, coverCrop.Year);
            Assert.IsTrue(original.CoverCropRows.Any(), "the fixture's cover crop made no details screen row, so this test shows nothing");
            Assert.IsTrue(original.CoverCropRows.Any(x => x.AboveGroundCarbonInput + x.BelowGroundCarbonInput > 0),
                "the fixture's cover crop has no carbon input, so this test shows nothing");

            var replicatedFarm = _farmResultsService.ReplicateFarm(farm);

            var copyService = this.BuildFieldResultsService(replicatedFarm);
            if (buildRowsAgain || copyService.GetStageState(replicatedFarm).IsInitialized == false)
            {
                copyService.InitializeStageState(replicatedFarm);
            }

            copy = GetOutcome(copyService, replicatedFarm, GetField(replicatedFarm, "Field #2"), coverCrop.Year);
        }

        private static DetailsScreenOutcome GetOutcome(FieldResultsService service, Farm farm, FieldSystemComponent field, int year)
        {
            var result = service.CalculateFinalResults(farm).Single(x => x.FieldSystemComponentGuid == field.Guid && x.Year == year);

            return new DetailsScreenOutcome
            {
                CoverCropRows = service.GetStageState(farm).DetailsScreenViewCropViewItems
                    .Where(x => x.FieldSystemComponentGuid == field.Guid && x.IsSecondaryCrop)
                    .ToList(),
                TotalCarbonInputs = result.TotalCarbonInputs,
                SoilCarbon = result.SoilCarbon,
            };
        }

        private FieldResultsService BuildFieldResultsService(Farm farm)
        {
            farm.ResetAnimalResults();

            return new FieldResultsService(base._iCbmSoilCarbonCalculator, base._ipcc, base._n2OEmissionFactorCalculator, base._initializationService)
            {
                AnimalResults = new AnimalResultsService().GetAnimalResults(farm),
            };
        }

        private static string GetFixtureFilePath(string fileName, [CallerFilePath] string thisFile = "")
        {
            return Path.Combine(Path.GetDirectoryName(thisFile), "Animals", "Baselines", fileName);
        }

        #endregion
    }
}
