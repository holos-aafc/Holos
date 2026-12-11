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
                Yield = 1000,
                MoistureContentOfCropPercentage = 0,
                PercentageOfStrawReturnedToSoil = 50,
                PercentageOfProductYieldReturnedToSoil = 50,
            };

            cropViewItem.GrazingViewItems.Add(new GrazingViewItem() {Utilization = 75});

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
                PercentageOfProductYieldReturnedToSoil = 30,
                PercentageOfStrawReturnedToSoil = 0,
            };
            viewItem.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(2025, 11, 1), Utilization = 70, MoistureContentAsPercentage = 20 });
            field.CropViewItems.Add(viewItem);
            farm.Components.Add(field);

            return farm;
        }

        #endregion
    }
}
