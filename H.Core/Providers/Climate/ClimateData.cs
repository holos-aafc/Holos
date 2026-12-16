using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Providers.Evapotranspiration;
using H.Core.Providers.Precipitation;
using H.Core.Providers.Temperature;
using H.Infrastructure;

namespace H.Core.Providers.Climate
{
    /// <summary>
    /// A container class to hold climate data (including temperature, precipitation, and evapotranspiration according to the farm location
    /// </summary>
    public class ClimateData : ModelBase
    {
        #region Fields

        private PrecipitationData _precipitationData;
        private TemperatureData _temperatureData;
        private EvapotranspirationData _evapotranspirationData;
        private TemperatureData _barnTemperatureData;

        private ObservableCollection<DailyClimateData> _dailyClimateData;

        /// <summary>
        /// Use a dictionary to lookup daily values since using a list with so many items is expensive
        /// </summary>
        private readonly Dictionary<Tuple<int, int>, List<DailyClimateData>> _dataByYearAndMonth = new Dictionary<Tuple<int, int>, List< DailyClimateData>>();
        private readonly Dictionary<Tuple<int, int, int>, DailyClimateData> _dataByDate = new Dictionary<Tuple<int, int, int>, DailyClimateData>();
        private readonly Dictionary<int, List<DailyClimateData>> _dailyClimateByYear = new Dictionary<int, List<DailyClimateData>>();
        private readonly Dictionary<int, double> _evapotranspirationByYear = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _precipitationByYear = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _growingSeasonPrecipitationByYear = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _growingSeasonEvapotranspirationByYear = new Dictionary<int, double>();
        private readonly Dictionary<Tuple<DateTime, DateTime>, List<double>> _temperaturesByDateRange = new Dictionary<Tuple<DateTime, DateTime>, List<double>>();

        #endregion

        #region Constructors

        public ClimateData() : this(new List<DailyClimateData>())
        {
            this.TemperatureData = new TemperatureData();
            this.PrecipitationData = new PrecipitationData();
            this.EvapotranspirationData = new EvapotranspirationData();
            this.BarnTemperatureData = new TemperatureData();
        }

        public ClimateData(List<DailyClimateData> dailyClimate)
        {
            this.DailyClimateData = new ObservableCollection<DailyClimateData>();

            foreach (var dailyClimateData in dailyClimate)
            {
                this.DailyClimateData.Add(dailyClimateData);
            }
        }

        /// <summary>
        /// Keeps the lookups and the per-year figures in step with the daily records. Added records are indexed and
        /// the figures for their years recalculated on the next read. Anything else - records cleared, removed or
        /// replaced, as when a farm's climate is downloaded again - rebuilds everything from the records as they now
        /// stand, so no figure outlives the records it was calculated from.
        /// </summary>
        private void DailyClimateData_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add)
            {
                foreach (var addedItem in e.NewItems.OfType<DailyClimateData>())
                {
                    this.IndexDailyClimateData(addedItem);
                    this.ForgetFiguresForYear(addedItem.Year);
                }

                _temperaturesByDateRange.Clear();
            }
            else
            {
                this.RebuildDailyClimateIndexes();
            }
        }

        private void RebuildDailyClimateIndexes()
        {
            _dataByYearAndMonth.Clear();
            _dataByDate.Clear();
            _dailyClimateByYear.Clear();
            _evapotranspirationByYear.Clear();
            _precipitationByYear.Clear();
            _growingSeasonPrecipitationByYear.Clear();
            _growingSeasonEvapotranspirationByYear.Clear();
            _temperaturesByDateRange.Clear();

            if (_dailyClimateData == null)
            {
                return;
            }

            foreach (var dailyClimateData in _dailyClimateData)
            {
                this.IndexDailyClimateData(dailyClimateData);
            }
        }

        private void ForgetFiguresForYear(int year)
        {
            _evapotranspirationByYear.Remove(year);
            _precipitationByYear.Remove(year);
            _growingSeasonPrecipitationByYear.Remove(year);
            _growingSeasonEvapotranspirationByYear.Remove(year);
        }

        private void IndexDailyClimateData(DailyClimateData addedItem)
        {
            var monthAndYearKey = new Tuple<int, int>(addedItem.Year, addedItem.Date.Month);
            var monthYearAndDayKey = new Tuple<int, int, int>(addedItem.Year, addedItem.Date.Month, addedItem.Date.Day);

            if (_dataByDate.ContainsKey(monthYearAndDayKey))
            {
                _dataByDate[monthYearAndDayKey] = addedItem;
            }
            else
            {
                _dataByDate.Add(new Tuple<int, int, int>(addedItem.Year, addedItem.Date.Month, addedItem.Date.Day), addedItem);
            }

            if (_dataByYearAndMonth.ContainsKey(monthAndYearKey))
            {
                _dataByYearAndMonth[monthAndYearKey].Add(addedItem);
            }
            else
            {
                _dataByYearAndMonth.Add(new Tuple<int, int>(addedItem.Year, addedItem.Date.Month), new List<DailyClimateData>() { addedItem });
            }

            if (_dailyClimateByYear.ContainsKey(addedItem.Year))
            {
                _dailyClimateByYear[addedItem.Year].Add(addedItem);
            }
            else
            {
                _dailyClimateByYear.Add(addedItem.Year, new List<DailyClimateData>() {addedItem});
            }
        }

        #endregion

        #region Properties

        /// <summary>
        /// Monthly precipitation normals
        /// </summary>
        public PrecipitationData PrecipitationData
        {
            get { return _precipitationData; }
            set { SetProperty(ref _precipitationData, value); }
        }

        /// <summary>
        /// Monthly temperature normals
        /// </summary>
        public TemperatureData TemperatureData
        {
            get { return _temperatureData; }
            set { SetProperty(ref _temperatureData, value); }
        }

        /// <summary>
        /// Monthly evapotranspiration normals
        /// </summary>
        public EvapotranspirationData EvapotranspirationData
        {
            get { return _evapotranspirationData; }
            set { SetProperty(ref _evapotranspirationData, value); }
        }

        /// <summary>
        /// The daily records. Assigning a new collection moves the indexing over to it and rebuilds the lookups from
        /// its records.
        /// </summary>
        public ObservableCollection<DailyClimateData> DailyClimateData
        {
            get { return _dailyClimateData; }
            set
            {
                if (_dailyClimateData != null)
                {
                    _dailyClimateData.CollectionChanged -= DailyClimateData_CollectionChanged;
                }

                SetProperty(ref _dailyClimateData, value);

                if (_dailyClimateData != null)
                {
                    _dailyClimateData.CollectionChanged += DailyClimateData_CollectionChanged;
                }

                this.RebuildDailyClimateIndexes();
            }
        }

        public TemperatureData BarnTemperatureData
        {
            get => _barnTemperatureData;
            set => SetProperty(ref _barnTemperatureData, value);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Used in calculation of perennial C inputs.
        /// </summary>
        public double ProportionOfPrecipitationFallingInMayThroughSeptember(int year)
        {
            var dailyClimateDataForYear = this.DailyClimateData.Where(x => x.Year == year).ToList();
            if (dailyClimateDataForYear.Any())
            {
                var dailyClimateDataForPeriod = dailyClimateDataForYear.Where(x => x.JulianDay >= CoreConstants.GrowingSeasonJulianStartDay && x.JulianDay <= CoreConstants.GrowingSeasonJulianEndDaySeptember).ToList();
                var totalPrecipitationForPeriod = dailyClimateDataForPeriod.Sum(x => x.MeanDailyPrecipitation);

                var proportion = totalPrecipitationForPeriod / dailyClimateDataForYear.Sum(x => x.MeanDailyPrecipitation);

                return proportion;
            }
            else
            {
                var precipitationForPeriod = this.PrecipitationData.May +
                                             this.PrecipitationData.June +
                                             this.PrecipitationData.July +
                                             this.PrecipitationData.August +
                                             this.PrecipitationData.September;

                var annualPrecipitation = this.PrecipitationData.GetTotalAnnualPrecipitation();
                if (annualPrecipitation == 0)
                {
                    // Don't divide by 0
                    annualPrecipitation = 1;
                }

                var proportion = precipitationForPeriod / annualPrecipitation;

                return proportion;
            }
        }

        public double GetGrowingSeasonPrecipitation(int year)
        {
            if (_growingSeasonPrecipitationByYear.ContainsKey(year))
            {
                return _growingSeasonPrecipitationByYear[year];
            }

            if (_dailyClimateByYear.ContainsKey(year))
            {
                var dailyDataForYear = _dailyClimateByYear[year];
                var count = dailyDataForYear.Count;

                /*
                 * Check for leap years
                 */
                if (count == 365 || count == 366)
                {
                    var dailyClimateDataForPeriod = dailyDataForYear.Where(x => x.JulianDay >= CoreConstants.GrowingSeasonJulianStartDay && x.JulianDay <= CoreConstants.GrowingSeasonJulianEndDaySeptember).ToList();
                    var growingSeasonPrecipitation = dailyClimateDataForPeriod.Sum(x => x.MeanDailyPrecipitation);

                    _growingSeasonPrecipitationByYear[year] = growingSeasonPrecipitation;

                    return growingSeasonPrecipitation;
                }
            }

            // Don't have enough daily data, return total using SLC normals
            return this.PrecipitationData.GrowingSeasonPrecipitation;
        }

        public double GetGrowingSeasonEvapotranspiration(int year)
        {
            if (_growingSeasonEvapotranspirationByYear.ContainsKey(year))
            {
                return _growingSeasonEvapotranspirationByYear[year];
            }

            if (_dailyClimateByYear.ContainsKey(year))
            {
                var dailyDataForYear = _dailyClimateByYear[year];

                var count = dailyDataForYear.Count;

                /*
                 * Check for leap years
                 */
                if (count == 365 || count == 366)
                {
                    var dailyClimateDataForPeriod = dailyDataForYear.Where(x => x.JulianDay >= CoreConstants.GrowingSeasonJulianStartDay && x.JulianDay <= CoreConstants.GrowingSeasonJulianEndDaySeptember).ToList();
                    var growingSeasonEvapotranspiration = dailyClimateDataForPeriod.Sum(x => x.MeanDailyPET);

                    _growingSeasonEvapotranspirationByYear[year] = growingSeasonEvapotranspiration;

                    return growingSeasonEvapotranspiration;
                }
            }

            // Don't have enough daily data, return total using SLC normals
            return this.EvapotranspirationData.GrowingSeasonEvapotranspiration;
        }

        /// <summary>
        /// Returns the total annual precipitation for a particular year. Use daily data if available, otherwise uses climate normals for the total.
        /// </summary>
        public double GetTotalPrecipitationForYear(int year)
        {
            if (_precipitationByYear.ContainsKey(year))
            {
                return _precipitationByYear[year];
            }

            if (_dailyClimateByYear.ContainsKey(year))
            {
                var dailyDataForYear = _dailyClimateByYear[year];
                var count = dailyDataForYear.Count;

                /*
                 * Check for leap years
                 */
                if (count == 365 || count == 366)
                {
                    var totalPrecipitationForYear = dailyDataForYear.Sum(x => x.MeanDailyPrecipitation);
                    _precipitationByYear[year] = totalPrecipitationForYear;

                    return totalPrecipitationForYear;
                }
            }

            // Don't have enough daily data, return total using SLC normals
            return this.PrecipitationData.GetTotalAnnualPrecipitation();
        }

        public double GetTotalEvapotranspirationForYear(int year)
        {
            if (_evapotranspirationByYear.ContainsKey(year))
            {
                return _evapotranspirationByYear[year];
            }

            if (_dailyClimateByYear.ContainsKey(year))
            {
                var dailyDataForYear = _dailyClimateByYear[year];
                var count = dailyDataForYear.Count;

                /*
                 * Check for leap years
                 */
                if (count == 365 || count == 366)
                {
                    var totalEvapotranspiration = dailyDataForYear.Sum(x => x.MeanDailyPET);
                    _evapotranspirationByYear[year] = totalEvapotranspiration;

                    return totalEvapotranspiration;
                }
            }

            // Don't have enough daily data, return total using SLC normals
            return this.EvapotranspirationData.GetTotalAnnualEvapotranspiration();
        }

        /// <summary>
        /// Whether a month's daily data can be used in place of the monthly normal. NASA's data for the current year stops partway
        /// through the current month, so a month of the current year is used only when it has every day; months of other years are
        /// used whenever they have data.
        /// </summary>
        private bool CanUseDailyDataForMonth(List<DailyClimateData> data, int year, int month)
        {
            if (year != DateTime.Now.Year)
            {
                return true;
            }

            return data.Select(x => x.Date.Day).Distinct().Count() >= DateTime.DaysInMonth(year, month);
        }

        /// <summary>
        /// Returns the total precipitation for the given year and month. Uses monthly normals if daily values are not available.
        /// </summary>
        public double GetTotalPrecipitationForMonthAndYear(int year, Months month)
        {
            var targetMonth = (int)month;

            var key = new Tuple<int, int>(year, targetMonth);

            if (_dataByYearAndMonth.TryGetValue(key, out var data) && this.CanUseDailyDataForMonth(data, year, targetMonth))
            {
                if ((data.Any(x => Math.Abs(x.MeanDailyPrecipitation - (-999)) < double.Epsilon)) == false)
                {
                    // NASA will return -999 for any unknown values
                    return data.Sum(x => x.MeanDailyPrecipitation);
                }
            }

            return this.PrecipitationData.GetValueByMonth(month);
        }

        public Dictionary<Months, double> GetMonthlyPrecipitationsForYear(int year)
        {
            var monthlyTotals = new Dictionary<Months, double>();

            foreach (var month in Enum.GetValues(typeof(Months)).Cast<Months>())
            {
                var precipitation = this.GetTotalPrecipitationForMonthAndYear(
                    year: year,
                    month: month);

                monthlyTotals.Add(month, precipitation);
            }

            return monthlyTotals;
        }

        /// <summary>
        /// Returns the average temperature for the given year and month. Uses monthly normals if daily values are not available.
        /// </summary>
        public double GetAverageTemperatureForMonthAndYear(int year, Months month)
        {
            var targetMonth = (int)month;

            var key = new Tuple<int, int>(year, targetMonth);

            if (_dataByYearAndMonth.TryGetValue(key, out var data) && this.CanUseDailyDataForMonth(data, year, targetMonth))
            {
                if ((data.Any(x => Math.Abs(x.MeanDailyAirTemperature - (-999)) < double.Epsilon)) == false)
                {
                    // NASA will return -999 for any unknown values
                    return data.Average(x => x.MeanDailyAirTemperature);
                }
            }

            return this.TemperatureData.GetValueByMonth(month);
        }

        public Dictionary<Months, double> GetMonthlyTemperaturesForYear(int year)
        {
            var monthlyTotals = new Dictionary<Months, double>();

            foreach (var month in Enum.GetValues(typeof(Months)).Cast<Months>())
            {
                var temperature = this.GetAverageTemperatureForMonthAndYear(
                    year: year,
                    month: month);

                monthlyTotals.Add(month, temperature);
            }

            return monthlyTotals;
        }

        public double GetTotalEvapotranspirationForMonthAndYear(int year, Months month)
        {
            var targetMonth = (int)month;

            var key = new Tuple<int, int>(year, targetMonth);

            if (_dataByYearAndMonth.TryGetValue(key, out var data) && this.CanUseDailyDataForMonth(data, year, targetMonth))
            {
                if ((data.Any(x => Math.Abs(x.MeanDailyPET - (-999)) < double.Epsilon)) == false)
                {
                    // NASA will return -999 for any unknown values
                    return data.Sum(x => x.MeanDailyPET);
                }
            }

            return this.EvapotranspirationData.GetValueByMonth(month);
        }

        public Dictionary<Months, double> GetMonthlyEvapotranspirationForYear(int year)
        {
            var monthlyTotals = new Dictionary<Months, double>();
            
            foreach (var month in Enum.GetValues(typeof(Months)).Cast<Months>())
            {
                var temperature = this.GetTotalEvapotranspirationForMonthAndYear(
                    year: year,
                    month: month);

                monthlyTotals.Add(month, temperature);
            }

            return monthlyTotals;
        }

        public double GetMeanTemperatureForDay(DateTime dateTime)
        {
            var key = new Tuple<int, int, int>(dateTime.Year, dateTime.Date.Month, dateTime.Date.Day);
            if (_dataByDate.ContainsKey(key))
            {
                return _dataByDate[key].MeanDailyAirTemperature;
            }
            else
            {
                return this.GetAverageTemperatureForMonthAndYear(dateTime.Year, (Months)dateTime.Month);
            }
        }

        public double GetMeanPrecipitationForDay(DateTime dateTime)
        {
            var key = new Tuple<int, int, int>(dateTime.Year, dateTime.Date.Month, dateTime.Date.Day);
            if (_dataByDate.ContainsKey(key))
            {
                return _dataByDate[key].MeanDailyPrecipitation;
            }
            else
            {
                return 0;
            }
        }

        public List<double> GetTemperatureByDateRange(DateTime start, DateTime end)
        {
            var result = new List<double>();

            var key = new Tuple<DateTime, DateTime>(start.Date, end.Date);
            if (_temperaturesByDateRange.ContainsKey(key))
            {
                return _temperaturesByDateRange[key];
            }

            for (DateTime date = start; date <= end; date = date.AddDays(1))
            {
                var temperatureForDay = this.GetMeanTemperatureForDay(date);

                result.Add(temperatureForDay);
            }

            _temperaturesByDateRange[key] = result;

            return result;
        }

        #endregion
    }
}