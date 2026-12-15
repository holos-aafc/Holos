using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using H.Core.Calculators.Climate;
using H.Core.Enumerations;
using H.Core.Providers;
using H.Core.Providers.Climate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace H.Core.Test.Calculators.Climate
{
    [TestClass]
    public class ClimateNormalCalculatorTest
    {
        #region Fields

        private ClimateNormalCalculator _calculator;
        private NasaClimateProvider _nasaClimateProvider;
        private List<DailyClimateData> _dailyClimateData;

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
            _calculator = new ClimateNormalCalculator();
            _nasaClimateProvider = new NasaClimateProvider();
            _dailyClimateData = _nasaClimateProvider.GetCustomClimateData(53.9125034103343, -114.08203125);
        }

        [TestCleanup]
        public void TestCleanup()
        {
        }

        #endregion

        #region Tests

        [TestMethod]
        public void GetNormalsForAllTwelveMonthsReturnsCorrectValue()
        {
            // _dailyClimateData will be an empty list if an exception was thrown (i.e. 502 Gateway Error) or etc. during the NASA Api Call
            // return early in these situations to prevent unhandled exceptions or errors that lead to a failed test
            if (!_dailyClimateData.Any())
            {
                return; 
            }

            var result = _calculator.GetNormalsForAllTwelveMonths(_dailyClimateData, TimeFrame.TwoThousandToCurrent);

            var temperatureNormals = result[MonthlyNormalTypes.temperature];
            var januaryTemperatureNormal = temperatureNormals[Months.January];

            var precipNorms = result[MonthlyNormalTypes.precipitation];
            var januaryPrecipNormal = precipNorms[Months.January];

            var petNorms = result[MonthlyNormalTypes.evapotranspiration];
            var januaryPETNormal = petNorms[Months.January];

            Assert.AreEqual(-12.3433, Math.Round(januaryTemperatureNormal, 4));
            Assert.AreEqual(24.8168, Math.Round(januaryPrecipNormal, 4));
            Assert.AreEqual(0.1474, Math.Round(januaryPETNormal, 4));
        }

        [TestMethod]
        public void GetTemperatureDataByDailyValueNotReturnNull()
        {
            // _dailyClimateData will be an empty list if an exception was thrown (i.e. 502 Gateway Error) or etc. during the NASA Api Call
            // return early in these situations to prevent unhandled exceptions or errors that lead to a failed test
            if (!_dailyClimateData.Any())
            {
                return;
            }

            var result = _calculator.GetTemperatureDataByDailyValues(_dailyClimateData, Enumerations.TimeFrame.TwoThousandToCurrent);

            Assert.IsNotNull(result);
        }

        [TestMethod]
        public void GetPrecipitationDataByDailyValueNotReturnNull()
        {
            // _dailyClimateData will be an empty list if an exception was thrown (i.e. 502 Gateway Error) or etc. during the NASA Api Call
            // return early in these situations to prevent unhandled exceptions or errors that lead to a failed test
            if (!_dailyClimateData.Any())
            {
                return;
            }

            var result = _calculator.GetPrecipitationDataByDailyValues(_dailyClimateData, Enumerations.TimeFrame.TwoThousandToCurrent);

            Assert.IsNotNull(result);
        }

        /// <summary>
        /// Ontario typically has > 500 mm in the growing season
        /// </summary>
        [TestMethod]
        public void GetGrowingSeasonPrecipitationNormalsForOntario()
        {
            const double latitude = 43.325;
            const double longitude = -80.564;

            var customClimateData = _nasaClimateProvider.GetCustomClimateData(latitude, longitude);

            // customClimateData will be an empty list if an exception was thrown (i.e. 502 Gateway Error) or etc. during the NASA Api Call
            // return early in these situations to prevent unhandled exceptions or errors that lead to a failed test
            if (!customClimateData.Any())
            {
                return;
            }

            var normalsFor1990To2000 = _calculator.GetPrecipitationDataByDailyValues(customClimateData, TimeFrame.TwoThousandToCurrent);

            var growingSeasonPrecipitation1990To2000 = normalsFor1990To2000.CalculateGrowingSeasonPrecipitation();
            var growingSeasonUsingDailyValues = customClimateData.Where(x => x.Year == 2019 && x.JulianDay >= 122 && x.JulianDay <= 305).Select(x => x.MeanDailyPrecipitation).Sum();

            var normalsFor1980To1990 = _calculator.GetPrecipitationDataByDailyValues(customClimateData, TimeFrame.TwoThousandToCurrent);

            var growingSeasonPrecipitation1980To1990 = normalsFor1990To2000.CalculateGrowingSeasonPrecipitation();

            Assert.IsTrue(growingSeasonPrecipitation1980To1990 > 0);
        }

        [TestMethod]
        public void NormalsUseOnlyTheYearsThatHaveData()
        {
            // A climate file that starts in 2013 has 8 of the 31 years in the 1990-2020 window
            var dailyData = BuildDays(2013, 2026, temperature: 10, precipitation: 2, evapotranspiration: 3);

            var result = _calculator.GetNormalsForAllTwelveMonths(dailyData, TimeFrame.TwoThousandToCurrent);

            Assert.AreEqual(10, result[MonthlyNormalTypes.temperature][Months.January], 1e-9);
            Assert.AreEqual(31 * 2, result[MonthlyNormalTypes.precipitation][Months.January], 1e-9);
            Assert.AreEqual(31 * 3, result[MonthlyNormalTypes.evapotranspiration][Months.January], 1e-9);
            Assert.AreEqual(28 * 2, result[MonthlyNormalTypes.precipitation][Months.February], 1e-9);
        }

        [TestMethod]
        public void TemperatureNormalIsTheAverageDailyTemperature()
        {
            var dailyData = BuildDays(1990, 2020, temperature: 10, precipitation: 2, evapotranspiration: 3);
            foreach (var day in dailyData.Where(x => x.JulianDay % 2 == 0))
            {
                day.MeanDailyAirTemperature = 20;
            }

            var result = _calculator.GetNormalsForAllTwelveMonths(dailyData, TimeFrame.TwoThousandToCurrent);

            var januaryDays = dailyData.Where(x => x.JulianDay <= 31).ToList();
            Assert.AreEqual(januaryDays.Average(x => x.MeanDailyAirTemperature), result[MonthlyNormalTypes.temperature][Months.January], 1e-9);
            Assert.AreEqual(31 * 2, result[MonthlyNormalTypes.precipitation][Months.January], 1e-9);
        }

        [TestMethod]
        public void NormalsSkipDaysNasaReportsAsUnknown()
        {
            var dailyData = BuildDays(1990, 2020, temperature: 10, precipitation: 2, evapotranspiration: 3);
            foreach (var day in dailyData.Where(x => x.Year == 2000 && x.JulianDay <= 10))
            {
                day.MeanDailyAirTemperature = -999;
                day.MeanDailyPrecipitation = -999;
                day.MeanDailyPET = -999;
            }

            var result = _calculator.GetNormalsForAllTwelveMonths(dailyData, TimeFrame.TwoThousandToCurrent);

            Assert.AreEqual(10, result[MonthlyNormalTypes.temperature][Months.January], 1e-9);
            Assert.AreEqual(31 * 2, result[MonthlyNormalTypes.precipitation][Months.January], 1e-9);
            Assert.AreEqual(31 * 3, result[MonthlyNormalTypes.evapotranspiration][Months.January], 1e-9);
        }

        [TestMethod]
        public void NormalsAreZeroWhenNoDayInTheWindowHasData()
        {
            var dailyData = BuildDays(2021, 2022, temperature: 10, precipitation: 2, evapotranspiration: 3);

            var result = _calculator.GetNormalsForAllTwelveMonths(dailyData, TimeFrame.TwoThousandToCurrent);

            Assert.AreEqual(0, result[MonthlyNormalTypes.temperature][Months.January]);
            Assert.AreEqual(0, result[MonthlyNormalTypes.precipitation][Months.January]);
        }

        private static List<DailyClimateData> BuildDays(int firstYear, int lastYear, double temperature, double precipitation, double evapotranspiration)
        {
            var days = new List<DailyClimateData>();
            for (var year = firstYear; year <= lastYear; year++)
            {
                var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;
                for (var julianDay = 1; julianDay <= daysInYear; julianDay++)
                {
                    days.Add(new DailyClimateData()
                    {
                        Year = year,
                        JulianDay = julianDay,
                        Date = new DateTime(year, 1, 1).AddDays(julianDay - 1),
                        MeanDailyAirTemperature = temperature,
                        MeanDailyPrecipitation = precipitation,
                        MeanDailyPET = evapotranspiration,
                    });
                }
            }

            return days;
        }

        #endregion
    }
}
