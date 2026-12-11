using H.Core.Enumerations;
using H.Core.Models.LandManagement.Fields;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using H.Core.Calculators.Carbon;
using H.Core.Emissions.Results;
using H.Core.Models;

namespace H.Core.Test.Calculators.Carbon
{
    [TestClass]
    public class IPCCTier2CarbonInputCalculatorTest
    {
        #region Fields

        private IPCCTier2CarbonInputCalculator _sut = new IPCCTier2CarbonInputCalculator();

        #endregion

        #region Tests

        [TestMethod]
        public void CalculateAboveGroundResidueDryMatterExportedTestWithGrazingAnimals()
        {
            const double harvestRatio = 1;

            var cropViewItem = new CropViewItem()
            {
                Year = 2025,
                Yield = 1000,
                MoistureContentOfCropPercentage = 0,
                PercentageOfStrawReturnedToSoil = 50,
                PercentageOfProductYieldReturnedToSoil = 50,
            };

            cropViewItem.GrazingViewItems.Add(new GrazingViewItem() {Start = new DateTime(2025, 7, 1), Utilization = 75});

            var result = _sut.CalculateAboveGroundResidueDryMatterExported(harvestRatio: harvestRatio, cropViewItem: cropViewItem);

            Assert.AreEqual(750, result);
        }

        [TestMethod]
        public void CalculateAboveGroundResidueDryMatterExportedTest()
        {
            const double harvestRatio = 1;

            var cropViewItem = new CropViewItem()
            {
                Yield = 1000,
                MoistureContentOfCropPercentage = 0,
                PercentageOfStrawReturnedToSoil = 50,
                PercentageOfProductYieldReturnedToSoil = 50,
            };

            var result = _sut.CalculateAboveGroundResidueDryMatterExported(harvestRatio: harvestRatio, cropViewItem: cropViewItem);

            Assert.AreEqual(500, result);
        }

        [TestMethod]
        public void CalculateAboveGroundResidueDryMatterExportedTestAllStraw()
        {
            const double harvestRatio = 1;

            var cropViewItem = new CropViewItem()
            {
                Yield = 1000,
                MoistureContentOfCropPercentage = 0,
                PercentageOfStrawReturnedToSoil = 100,
                PercentageOfProductYieldReturnedToSoil = 100,
            };

            var result = _sut.CalculateAboveGroundResidueDryMatterExported(harvestRatio: harvestRatio, cropViewItem: cropViewItem);

            Assert.AreEqual(0, result);
        }

        [TestMethod]
        public void CalculateAboveGroundResidueDryMatterExportedTestNoStraw()
        {
            const double harvestRatio = 1;

            var cropViewItem = new CropViewItem()
            {
                Yield = 1000,
                MoistureContentOfCropPercentage = 0,
                PercentageOfStrawReturnedToSoil = 0,
                PercentageOfProductYieldReturnedToSoil = 0,
            };

            var result = _sut.CalculateAboveGroundResidueDryMatterExported(harvestRatio: harvestRatio, cropViewItem: cropViewItem);

            Assert.AreEqual(1000, result);
        }

        [TestMethod]
        public void CanCalculateInputsForCropReturnsTrue()
        {
            var result = _sut.CanCalculateInputsForCrop(new CropViewItem() {CropType = CropType.Barley});

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void CanCalculateInputsForCropReturnsFalse()
        {
            var result = _sut.CanCalculateInputsForCrop(new CropViewItem() {CropType = CropType.TameMixed});

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void CalculateInputs()
        {
            var viewItem = new CropViewItem()
            {
                CropType = CropType.Barley,
                Yield = 7018,
                PercentageOfStrawReturnedToSoil = 100,
                MoistureContentOfCrop = 0.12,
                BiomassCoefficientStraw = 0.2,
                BiomassCoefficientProduct = 0.6,
            };

            _sut.AssignInputs(
                viewItem: viewItem, farm: new Farm(), new List<AnimalComponentEmissionsResults>());

            Assert.AreEqual(2157.45888556357, viewItem.AboveGroundCarbonInput, 1);
            Assert.AreEqual(997.775453968351, viewItem.BelowGroundCarbonInput, 1);
            Assert.AreEqual(3155.23433953193, viewItem.TotalCarbonInputs, 1);
        }

        /// <summary>
        /// A grazed swathed crop leaves on the field what the animals did not eat: 100 - utilization.
        /// </summary>
        [TestMethod]
        public void AGrazedSwathedCropReturnsWhatTheAnimalsDidNotEat()
        {
            var farm = BuildFarmWithGrazedSwathedOats(out var viewItem);

            _sut.AssignInputs(viewItem, farm, new List<AnimalComponentEmissionsResults>());

            Assert.AreEqual(30, viewItem.PercentageOfProductYieldReturnedToSoil, 1e-9);
        }

        /// <summary>
        /// A product returned to soil the user entered on the details screen is kept.
        /// </summary>
        [TestMethod]
        public void AGrazedSwathedCropKeepsTheProductReturnedTheUserEntered()
        {
            var farm = BuildFarmWithGrazedSwathedOats(out var viewItem);
            viewItem.PercentageOfProductYieldReturnedToSoil = 45;
            viewItem.DoNotRecalculatePercentageReturnedToSoil = true;

            _sut.AssignInputs(viewItem, farm, new List<AnimalComponentEmissionsResults>());

            Assert.AreEqual(45, viewItem.PercentageOfProductYieldReturnedToSoil, 1e-9, "the value the user entered was replaced");
        }

        /// <summary>
        /// The product returned to soil and the product removed share the whole product, so their total is the same
        /// whether the product returned follows the grazing or the user entered it.
        /// </summary>
        [TestMethod]
        public void AGrazedSwathedCropsReturnedAndRemovedProductAddUpWhenTheUserEntersTheProductReturned()
        {
            var farm = BuildFarmWithGrazedSwathedOats(out var followsTheGrazing);
            _sut.AssignInputs(followsTheGrazing, farm, new List<AnimalComponentEmissionsResults>());

            var farmWithEnteredValue = BuildFarmWithGrazedSwathedOats(out var enteredByTheUser);
            enteredByTheUser.PercentageOfProductYieldReturnedToSoil = 45;
            enteredByTheUser.DoNotRecalculatePercentageReturnedToSoil = true;
            _sut.AssignInputs(enteredByTheUser, farmWithEnteredValue, new List<AnimalComponentEmissionsResults>());

            Assert.AreEqual(
                followsTheGrazing.AboveGroundResidueDryMatter + followsTheGrazing.AboveGroundResidueDryMatterExported,
                enteredByTheUser.AboveGroundResidueDryMatter + enteredByTheUser.AboveGroundResidueDryMatterExported,
                1e-6);
            Assert.IsTrue(enteredByTheUser.AboveGroundResidueDryMatter > followsTheGrazing.AboveGroundResidueDryMatter, "45% returned should leave more than 30%");
        }

        private static Farm BuildFarmWithGrazedSwathedOats(out CropViewItem viewItem)
        {
            var farm = new Farm();
            var field = new FieldSystemComponent { FieldArea = 10 };
            viewItem = new CropViewItem
            {
                Year = 2025,
                CropType = CropType.Oats,
                HarvestMethod = HarvestMethods.Swathing,
                FieldSystemComponentGuid = field.Guid,
                Area = 10,
                Yield = 4000,
                MoistureContentOfCropPercentage = 20,
                PercentageOfProductYieldReturnedToSoil = 100,
                PercentageOfStrawReturnedToSoil = 0,
            };
            viewItem.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2025, 11, 1), Utilization = 70, MoistureContentAsPercentage = 20 });
            field.CropViewItems.Add(viewItem);
            farm.Components.Add(field);

            return farm;
        }

        /// <summary>
        /// A field grazed in another year is not grazed in this one: the residue left uses the crop's own moisture.
        /// </summary>
        [TestMethod]
        public void AboveGroundResidueDryMatter_InAYearWithoutGrazing_IgnoresAnotherYearsGrazing()
        {
            var notGrazed = BuildSwathedOats();
            var grazedTheYearBefore = BuildSwathedOats();
            grazedTheYearBefore.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2024, 11, 1), MoistureContentAsPercentage = 80, Utilization = 70 });

            Assert.AreEqual(
                _sut.CalculateAboveGroundResidueDryMatter(harvestIndex: 0.5, viewItem: notGrazed),
                _sut.CalculateAboveGroundResidueDryMatter(harvestIndex: 0.5, viewItem: grazedTheYearBefore),
                1e-9);
        }

        /// <summary>
        /// A field grazed in another year is not grazed in this one: the share of product removed follows the product
        /// returned to soil, not another year's utilization.
        /// </summary>
        [TestMethod]
        public void AboveGroundResidueDryMatterExported_InAYearWithoutGrazing_IgnoresAnotherYearsGrazing()
        {
            var notGrazed = BuildSwathedOats();
            var grazedTheYearBefore = BuildSwathedOats();
            grazedTheYearBefore.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2024, 11, 1), MoistureContentAsPercentage = 80, Utilization = 70 });

            Assert.AreEqual(
                _sut.CalculateAboveGroundResidueDryMatterExported(harvestRatio: 0.5, cropViewItem: notGrazed),
                _sut.CalculateAboveGroundResidueDryMatterExported(harvestRatio: 0.5, cropViewItem: grazedTheYearBefore),
                1e-9);
        }

        /// <summary>
        /// In a grazed year the residue left uses the moisture of that year's grazing only.
        /// </summary>
        [TestMethod]
        public void AboveGroundResidueDryMatter_InAGrazedYear_UsesThatYearsGrazingMoisture()
        {
            var grazedThisYearOnly = BuildSwathedOats();
            grazedThisYearOnly.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2025, 11, 1), MoistureContentAsPercentage = 20 });
            var grazedThisYearAndTheYearBefore = BuildSwathedOats();
            grazedThisYearAndTheYearBefore.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2025, 11, 1), MoistureContentAsPercentage = 20 });
            grazedThisYearAndTheYearBefore.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2024, 11, 1), MoistureContentAsPercentage = 80 });

            Assert.AreEqual(
                _sut.CalculateAboveGroundResidueDryMatter(harvestIndex: 0.5, viewItem: grazedThisYearOnly),
                _sut.CalculateAboveGroundResidueDryMatter(harvestIndex: 0.5, viewItem: grazedThisYearAndTheYearBefore),
                1e-9);
        }

        private static CropViewItem BuildSwathedOats()
        {
            return new CropViewItem
            {
                Year = 2025,
                CropType = CropType.Oats,
                HarvestMethod = HarvestMethods.Swathing,
                Yield = 4000,
                MoistureContentOfCropPercentage = 20,
                PercentageOfProductYieldReturnedToSoil = 30,
                PercentageOfStrawReturnedToSoil = 0,
            };
        }

        #endregion
    }
}
