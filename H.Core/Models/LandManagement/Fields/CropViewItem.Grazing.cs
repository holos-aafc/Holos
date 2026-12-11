using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace H.Core.Models.LandManagement.Fields
{
    public partial class CropViewItem
    {
        #region Fields

        private double _totalCarbonLossesFromGrazingAnimals;

        private ObservableCollection<GrazingViewItem> _grazingViewItems;

        private int _fieldHistoryYear;

        #endregion

        #region Properties

        /// <summary>
        /// Every grazing period on the field, whatever its year: <see cref="H.Core.Services.Initialization.Crops.CropInitializationService.InitializeGrazingViewItems"/>
        /// fills it from all the management periods with animals on the field. For one year's grazing, use
        /// <see cref="GetGrazingViewItemsForTheCurrentYear"/> or the averages built on it.
        /// </summary>
        public ObservableCollection<GrazingViewItem> GrazingViewItems
        {
            get => _grazingViewItems;
            set => SetProperty(ref _grazingViewItems, value);
        }

        /// <summary>
        /// For a run-in item, the year of the field history row it repeats; 0 for any other item. A run-in item keeps that
        /// row's grazing periods, dated in that year, so its year's grazing is taken from that year.
        /// </summary>
        public int FieldHistoryYear
        {
            get => _fieldHistoryYear;
            set => SetProperty(ref _fieldHistoryYear, value);
        }

        /// <summary>
        /// (kg C)
        /// </summary>
        public double TotalCarbonLossesByGrazingAnimals
        {
            get => _totalCarbonLossesFromGrazingAnimals;
            set => SetProperty(ref _totalCarbonLossesFromGrazingAnimals, value);
        }

        /// <summary>
        /// (kg C ha^-1)
        /// </summary>
        public double TotalCarbonInputFromManureFromAnimalsGrazingOnPasture { get; set; }

        /// <summary>
        /// (kg N ha^-1)
        /// </summary>
        public double TotalNitrogenInputFromManureFromAnimalsGrazingOnPasture { get; set; }

        public double TotalCarbonUptakeByAnimals { get; set; }

        #endregion

        #region Public Methods

        /// <summary>
        /// The grazing periods that start in this item's year, or for a run-in item in the year of the field history row
        /// it repeats (<see cref="FieldHistoryYear"/>). A details screen row holds a copy of every grazing period on the
        /// field, whatever its year, so anything worked out for one year is taken from these.
        /// </summary>
        public List<GrazingViewItem> GetGrazingViewItemsForTheCurrentYear()
        {
            var yearOfGrazing = this.FieldHistoryYear > 0 ? this.FieldHistoryYear : this.Year;

            return this.GrazingViewItems.Where(x => x.Start.Year == yearOfGrazing).ToList();
        }

        /// <summary>
        /// The average utilization rate (%) of the grazing periods that start in this item's year; 0 when none do.
        /// </summary>
        public double GetAverageUtilizationFromGrazingAnimals()
        {
            var grazingForTheYear = this.GetGrazingViewItemsForTheCurrentYear();

            return grazingForTheYear.Any() ? grazingForTheYear.Average(x => x.Utilization) : 0;
        }

        /// <summary>
        /// The average moisture content (%) of the forage in the grazing periods that start in this item's year; 0 when
        /// none do.
        /// </summary>
        public double GetAverageMoistureContentOfGrazedForage()
        {
            var grazingForTheYear = this.GetGrazingViewItemsForTheCurrentYear();

            return grazingForTheYear.Any() ? grazingForTheYear.Average(x => x.MoistureContentAsPercentage) : 0;
        }

        /// <summary>
        /// True when any grazing period starts in this item's year, as <see cref="GetGrazingViewItemsForTheCurrentYear"/>
        /// selects them.
        /// </summary>
        public bool HasGrazingItemsForTheCurrentYear()
        {
            return this.GetGrazingViewItemsForTheCurrentYear().Any();
        }

        /// <summary>
        /// The moisture content the yield is held at (fraction): in a grazed year, the average over that year's grazing
        /// periods, otherwise <see cref="MoistureContentOfCrop"/>. Used wherever the yield is converted to dry matter
        /// (Eq. 2.1.1-1, Eq. 2.1.2-1) so those equations work from the same dry matter.
        /// </summary>
        public double GetMoistureContentOfYield()
        {
            if (this.HasGrazingItemsForTheCurrentYear())
            {
                return this.GetAverageMoistureContentOfGrazedForage() / 100.0;
            }

            return this.MoistureContentOfCrop;
        }

        #endregion
    }
}