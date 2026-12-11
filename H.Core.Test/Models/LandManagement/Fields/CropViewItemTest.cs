using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.ObjectModel;
using H.Core.Enumerations;
using H.Core.Models.LandManagement.Fields;

namespace H.Core.Test.Models.LandManagement.Fields
{
    [TestClass]
    public class CropViewItemTest
    {
        #region Fields

        private CropViewItem _sut;

        #endregion

        #region Initialization

        [TestInitialize]
        public void TestInitialize()
        {
            _sut = new CropViewItem
            {
                Year = 2025,
                GrazingViewItems = new ObservableCollection<GrazingViewItem>()
            };
        }

        #endregion

        #region Tests

        [TestMethod]
        public void HasGrazingItemsForTheCurrentYear_WhenNoGrazingItems_ReturnsFalse()
        {
            var result = _sut.HasGrazingItemsForTheCurrentYear();

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void HasGrazingItemsForTheCurrentYear_WhenGrazingItemMatchesYear_ReturnsTrue()
        {
            _sut.GrazingViewItems.Add(new GrazingViewItem
            {
                Start = new DateTime(_sut.Year, 6, 1)
            });

            var result = _sut.HasGrazingItemsForTheCurrentYear();

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void HasGrazingItemsForTheCurrentYear_WhenGrazingItemIsFromDifferentYear_ReturnsFalse()
        {
            _sut.GrazingViewItems.Add(new GrazingViewItem
            {
                Start = new DateTime(_sut.Year - 1, 6, 1)
            });

            var result = _sut.HasGrazingItemsForTheCurrentYear();

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void HasGrazingItemsForTheCurrentYear_WhenMultipleItemsOnlyOneMatchesYear_ReturnsTrue()
        {
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year - 2, 1, 1) });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year, 8, 15) });

            var result = _sut.HasGrazingItemsForTheCurrentYear();

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void HasGrazingItemsForTheCurrentYear_WhenMultipleItemsNoneMatchYear_ReturnsFalse()
        {
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year - 1, 1, 1) });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year + 1, 1, 1) });

            var result = _sut.HasGrazingItemsForTheCurrentYear();

            Assert.IsFalse(result);
        }


        /// <summary>
        /// The harvest tab quotes this figure as the yield the Details screen will show, so it has to be the number the
        /// results set - and asking for it must not set anything, because that screen only reports.
        /// </summary>
        [TestMethod]
        public void GetYieldFromHayHarvests_MatchesWhatCalculateSetsWithoutChangingTheItem()
        {
            _sut.Area = 10;
            _sut.MoistureContentOfCrop = 0.6;
            _sut.HarvestViewItems.Add(new HarvestViewItem
            {
                Start = new DateTime(_sut.Year, 8, 1),
                ForageActivity = ForageActivities.Hayed,
                TotalNumberOfBalesHarvested = 6,
                BaleWeight = 500,
                MoistureContentAsPercentage = 15,
            });

            var yieldBefore = _sut.Yield;
            var dryYieldBefore = _sut.DryYield;
            var totalBiomassBefore = _sut.TotalBiomassHarvest;

            var reported = _sut.GetYieldFromHayHarvests();

            Assert.AreEqual(yieldBefore, _sut.Yield, "asking for the yield changed it");
            Assert.AreEqual(dryYieldBefore, _sut.DryYield, "asking for the yield changed the dry yield");
            Assert.AreEqual(totalBiomassBefore, _sut.TotalBiomassHarvest, "asking for the yield changed the total biomass");

            Assert.IsTrue(_sut.CalculateYieldFromHayHarvests());

            // 3,000 kg baled at 15% moisture is 2,550 kg dry matter: 255 kg per hectare, or 637.5 kg of standing crop
            // at 60% moisture.
            Assert.AreEqual(637.5, reported, 0.0001);
            Assert.AreEqual(_sut.Yield, reported, 0.0001);
            Assert.AreEqual(255, _sut.DryYield, 0.0001);
            Assert.AreEqual(3000, _sut.TotalBiomassHarvest, 0.0001);
        }

        [TestMethod]
        public void GetYieldFromHayHarvests_WithNoUsableHarvest_ReturnsZero()
        {
            _sut.Area = 10;
            _sut.MoistureContentOfCrop = 0.6;
            _sut.HarvestViewItems.Add(new HarvestViewItem
            {
                Start = new DateTime(_sut.Year, 8, 1),
                ForageActivity = ForageActivities.Hayed,
            });

            Assert.AreEqual(0, _sut.GetYieldFromHayHarvests());
        }

        [TestMethod]
        public void GetMoistureContentOfYield_WhenNotGrazed_ReturnsTheCropMoistureContent()
        {
            _sut.MoistureContentOfCrop = 0.8;

            Assert.AreEqual(0.8, _sut.GetMoistureContentOfYield(), 1e-9);
        }

        [TestMethod]
        public void GetMoistureContentOfYield_WhenGrazedThisYear_ReturnsTheGrazingMoistureContentAsAFraction()
        {
            _sut.MoistureContentOfCrop = 0.8;
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year, 6, 1), MoistureContentAsPercentage = 70 });

            Assert.AreEqual(0.7, _sut.GetMoistureContentOfYield(), 1e-9);
        }

        [TestMethod]
        public void GetMoistureContentOfYield_WhenGrazedOnlyInAnotherYear_ReturnsTheCropMoistureContent()
        {
            _sut.MoistureContentOfCrop = 0.8;
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year - 1, 6, 1), MoistureContentAsPercentage = 70 });

            Assert.AreEqual(0.8, _sut.GetMoistureContentOfYield(), 1e-9);
        }

        /// <summary>
        /// A details screen row holds a copy of every grazing period on the field, so only the periods that start in the
        /// row's own year may set its moisture.
        /// </summary>
        [TestMethod]
        public void GetMoistureContentOfYield_WhenGrazedInSeveralYears_AveragesOnlyThisYearsGrazing()
        {
            _sut.MoistureContentOfCrop = 0.8;
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year - 1, 11, 1), MoistureContentAsPercentage = 80 });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year, 11, 1), MoistureContentAsPercentage = 20 });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year + 1, 11, 1), MoistureContentAsPercentage = 60 });

            Assert.AreEqual(0.2, _sut.GetMoistureContentOfYield(), 1e-9);
        }

        [TestMethod]
        public void GetAverageUtilizationFromGrazingAnimals_WhenGrazedInSeveralYears_AveragesOnlyThisYearsGrazing()
        {
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year - 1, 7, 1), Utilization = 40 });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year, 7, 1), Utilization = 60 });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year, 9, 1), Utilization = 80 });
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year + 1, 7, 1), Utilization = 90 });

            Assert.AreEqual(70, _sut.GetAverageUtilizationFromGrazingAnimals(), 1e-9);
        }

        [TestMethod]
        public void GetAverageUtilizationFromGrazingAnimals_WhenGrazedOnlyInAnotherYear_IsZero()
        {
            _sut.GrazingViewItems.Add(new GrazingViewItem { Start = new DateTime(_sut.Year - 1, 7, 1), Utilization = 40 });

            Assert.AreEqual(0, _sut.GetAverageUtilizationFromGrazingAnimals(), 1e-9);
        }

        #endregion
    }
}
