using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using H.CLI.UserInput;
using H.Core.Calculators.UnitsOfMeasurement;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Providers;
using H.Core.Providers.Climate;
using H.Core.Services.LandManagement.Soil;
using SharpKml.Dom;

namespace H.CLI.FileAndDirectoryAccessors
{
    public class SettingsHandler
    {
        #region Fields

        private readonly DirectoryHandler _directoryHandler = new DirectoryHandler();
        private readonly UnitsOfMeasurementCalculator _unitsOfMeasurementCalculator = new UnitsOfMeasurementCalculator();
        private readonly IGeographicDataProvider _geographicDataProvider = new GeographicDataProvider();
        private readonly ISoilService _soilService;

        private readonly IIndoorTemperatureProvider _indoorTemperatureProvider = new Table_63_Indoor_Temperature_Provider();
        private readonly IClimateProvider _climateProvider;

        public List<int> PolygonIDList { get; set; } = new List<int>();

        #endregion

        public SettingsHandler(IClimateProvider climateProvider)
        {
            if (climateProvider != null)
            {
                _climateProvider = climateProvider;
            }
            else
            {
                throw new ArgumentNullException(nameof(climateProvider));
            }

            _geographicDataProvider.Initialize();
            
            _soilService = new DefaultSoilService(_geographicDataProvider);
        }

        #region Public Methods

        public void InitializePolygonIDList(GeographicDataProvider geographicDataProvider)
        {
            PolygonIDList = geographicDataProvider.GetPolygonIdList().ToList();
        }

        /// <summary>
        /// Takes in a dictionary that corresponds to the key for the settings file and the value as a string as well as a reference to
        /// the applicationData being passed by referenced from the main program. I.E. any changes to applicationData in this function
        /// will be reflected in the main program. For every farm, we will set the defaults based on the User's settings file.
        /// </summary> 
        public void ApplySettingsFromUserFile(ref ApplicationData applicationData, ref Farm farm, Dictionary<string, string> userSettings)
        {
            var userDefaults = new Defaults();
            userDefaults.CarbonConcentration = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.KilogramPerKilogram, double.Parse(userSettings[H.Core.Properties.Resources.Settings_CarbonConcentration]), false);

            // Climate parameter
            userDefaults.EmergenceDay = int.Parse(userSettings[H.Core.Properties.Resources.Settings_EmergenceDay]);
            userDefaults.RipeningDay = int.Parse(userSettings[H.Core.Properties.Resources.Settings_RipeningDay]);
            userDefaults.Variance = double.Parse(userSettings[H.Core.Properties.Resources.Settings_Variance]);
            userDefaults.Alfa = double.Parse(userSettings[H.Core.Properties.Resources.Settings_Alfa]);
            userDefaults.DecompositionMinimumTemperature = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, double.Parse(userSettings[H.Core.Properties.Resources.Settings_DecompositionMinimumTemperature]), false);
            userDefaults.DecompositionMaximumTemperature = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.DegreesCelsius, double.Parse(userSettings[H.Core.Properties.Resources.Settings_DecompositionMaximumTemperature]), false);
            userDefaults.MoistureResponseFunctionAtSaturation = double.Parse(userSettings[H.Core.Properties.Resources.Settings_MoistureResponseFunctionAtSaturation]);
            userDefaults.MoistureResponseFunctionAtWiltingPoint = double.Parse(userSettings[H.Core.Properties.Resources.Settings_MoistureResponseFunctionAtWiltingPoint]);

            //Annuals
            userDefaults.PercentageOfProductReturnedToSoilForAnnuals = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductReturnedToSoilForAnnuals]);
            userDefaults.PercentageOfStrawReturnedToSoilForAnnuals = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfStrawReturnedToSoilForAnnuals]);
            userDefaults.PercentageOfRootsReturnedToSoilForAnnuals = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForAnnuals]);

            //Silage Crops
            userDefaults.PercentageOfProductYieldReturnedToSoilForSilageCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForSilageCrops]);
            userDefaults.PercentageOfRootsReturnedToSoilForSilageCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForSilageCrops]);

            //Cover Crops
            userDefaults.PercentageOfProductYieldReturnedToSoilForCoverCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForCoverCrops]);
            userDefaults.PercentageOfProductYieldReturnedToSoilForCoverCropsForage = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForCoverCropsForage]);
            userDefaults.PercentageOfProductYieldReturnedToSoilForCoverCropsProduce = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductYieldReturnedToSoilForCoverCropsProduce]);
            userDefaults.PercentageOfStrawReturnedToSoilForCoverCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfStrawReturnedToSoilForCoverCrops]);
            userDefaults.PercetageOfRootsReturnedToSoilForCoverCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForCoverCrops]);

            //Root Crops
            userDefaults.PercentageOfProductReturnedToSoilForRootCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductReturnedToSoilForRootCrops]);
            userDefaults.PercentageOfStrawReturnedToSoilForRootCrops = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfStrawReturnedToSoilForRootCrops]);

            //Perennial Crops
            userDefaults.PercentageOfProductReturnedToSoilForPerennials = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductReturnedToSoilForPerennials]);
            userDefaults.PercentageOfRootsReturnedToSoilForPerennials = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForPerennials]);

            //Rangeland
            //PercentageOfProductReturnedToSoilForRangelandDueToGrazingLoss = double.Parse(userSettings["Percentage Of Product Returned To Soil For Rangeland Due To Grazing Loss"]));

            userDefaults.PercentageOfProductReturnedToSoilForRangelandDueToHarvestLoss = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductReturnedToSoilForRangelandDueToHarvestLoss]);
            userDefaults.PercentageOfRootsReturnedToSoilForRangeland = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForRangeland]);

            //Fodder Corn
            userDefaults.PercentageOfProductReturnedToSoilForFodderCorn = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfProductReturnedToSoilForFodderCorn]);
            userDefaults.PercentageOfRootsReturnedToSoilForFodderCorn = double.Parse(userSettings[H.Core.Properties.Resources.Settings_PercentageOfRootsReturnedToSoilForFodderCorn]);

            userDefaults.CarbonModellingStrategy = (CarbonModellingStrategies)Enum.Parse(typeof(CarbonModellingStrategies), userSettings[H.Core.Properties.Resources.Settings_CarbonModellingStrategy], true);
            userDefaults.DefaultRunInPeriod = int.Parse(userSettings[H.Core.Properties.Resources.Settings_RunInPeriodYears]);

            // ICBM
            userDefaults.HumificationCoefficientAboveGround = double.Parse(userSettings[H.Core.Properties.Resources.Settings_HumificationCoefficientAboveGround]);
            userDefaults.HumificationCoefficientBelowGround = double.Parse(userSettings[H.Core.Properties.Resources.Settings_HumificationCoefficientBelowGround]);
            userDefaults.HumificationCoefficientManure = double.Parse(userSettings[H.Core.Properties.Resources.Settings_HumificationCoefficientManure]);
            userDefaults.DecompositionRateConstantYoungPool = double.Parse(userSettings[H.Core.Properties.Resources.Settings_DecompositionRateConstantYoungPool]);
            userDefaults.DecompositionRateConstantOldPool = double.Parse(userSettings[H.Core.Properties.Resources.Settings_DecompositionRateConstantOldPool]);
            userDefaults.OldPoolCarbonN = double.Parse(userSettings[H.Core.Properties.Resources.Settings_OldPoolCarbonN]);
            userDefaults.NORatio = double.Parse(userSettings[H.Core.Properties.Resources.Settings_NORatio]);
            userDefaults.EmissionFactorForLeachingAndRunoff = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.KilogramsN2ONPerKilogramN, double.Parse(userSettings[H.Core.Properties.Resources.Settings_EmissionFactorForLeachingAndRunOff]), false);
            userDefaults.EmissionFactorForVolatilization = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.KilogramsN2ONPerKilogramN, double.Parse(userSettings[H.Core.Properties.Resources.Settings_EmissionFactorForVolatilization]), false);
            userDefaults.FractionOfNLostByVolatilization = double.Parse(userSettings[H.Core.Properties.Resources.Settings_FractionOfNLostByVolatilization]);
            userDefaults.MicrobeDeath = double.Parse(userSettings[H.Core.Properties.Resources.Settings_MicrobeDeath]);
            userDefaults.Denitrification = double.Parse(userSettings[H.Core.Properties.Resources.Settings_Denitrification]);

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_UseClimateParameterInsteadOfManagementFactor))
            {
                userDefaults.UseClimateParameterInsteadOfManagementFactor = bool.Parse(userSettings[H.Core.Properties.Resources.Settings_UseClimateParameterInsteadOfManagementFactor]);
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_EnableCarbonModelling))
            {
                farm.EnableCarbonModelling = bool.Parse(userSettings[H.Core.Properties.Resources.Settings_EnableCarbonModelling]);
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_YieldAssignmentMethod))
            {
                farm.YieldAssignmentMethod = (YieldAssignmentMethod)Enum.Parse(typeof(YieldAssignmentMethod), userSettings[H.Core.Properties.Resources.Settings_YieldAssignmentMethod], true);
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_PathToCustomYieldFile))
            {
                farm.PathToYieldInputFile = userSettings[H.Core.Properties.Resources.Settings_PathToCustomYieldFile];
            }

            farm.Defaults = userDefaults;

            // This setting might not exist in old settings files
            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_ClimateFilename))
            {
                farm.ClimateDataFileName = userSettings[H.Core.Properties.Resources.Settings_ClimateFilename];
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_PolygonNumber))
            {
                farm.PolygonId = int.Parse(userSettings[H.Core.Properties.Resources.Settings_PolygonNumber]);
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_Latitude) && userSettings.ContainsKey(H.Core.Properties.Resources.Settings_Longitude))
            {
                farm.Longitude = double.Parse(userSettings[H.Core.Properties.Resources.Settings_Longitude]);
                farm.Latitude = double.Parse(userSettings[H.Core.Properties.Resources.Settings_Latitude]);
            }

            this.ApplyGeographicData(userSettings, farm);

            // Apply climate data after province has been set since barn temperature depends on province
            this.ApplyClimateData(userSettings, farm);

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_UseCustomStartingSOCValue))
            {
                farm.UseCustomStartingSoilOrganicCarbon = bool.Parse(userSettings[H.Core.Properties.Resources.Settings_UseCustomStartingSOCValue]);
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_StartingSOCValue))
            {
                farm.StartingSoilOrganicCarbon = double.Parse(userSettings[H.Core.Properties.Resources.Settings_StartingSOCValue]);
            }

            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_ResidueInputCalculationMethod))
            {
                farm.Defaults.ResidueInputCalculationMethod = (ResidueInputCalculationMethod)Enum.Parse(typeof(ResidueInputCalculationMethod), userSettings[H.Core.Properties.Resources.Settings_ResidueInputCalculationMethod]);
            }
        }

        public void GetUserSettingsMenuChoice(string farmDirectoryPath, GeographicDataProvider geographicDataProvider)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            var farmName = Path.GetFileName(farmDirectoryPath);
            Console.WriteLine(Environment.NewLine);
            Console.WriteLine(Properties.Resources.PromptUserForPolygonSelection, farmName);
            Console.WriteLine(Environment.NewLine);

            int userChosenMenuNumber;
            string userMenuChoice;

            do
            {
                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.WriteLine(String.Format(Properties.Resources.SelectPolygonOptions + Environment.NewLine +
                                  Properties.Resources.ExitAndRunHolosToDetermineFarmLocation + Environment.NewLine +
                                  Properties.Resources.CreateASettingsFIleBasedOnPolygon + Environment.NewLine +
                                  Properties.Resources.CreateADefaultLethbridgeSettingsFile + Environment.NewLine +
                                  Properties.Resources.SettingsFileWillBeCreatedHere + Environment.NewLine +
                                  Properties.Resources.EnterYourChoice, farmDirectoryPath));
                userMenuChoice = Console.ReadLine();

                // Null means the input stream has ended. int.TryParse(null) does not throw, it simply fails the
                // loop condition, so without this the menu re-draws forever against a stream that will never
                // answer. None of the choices is safe to assume on someone's behalf, so say why and stop.
                if (userMenuChoice == null)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(Properties.Resources.NoConsoleInputAvailable);
                    Console.ForegroundColor = ConsoleColor.White;
                    Environment.Exit(1);
                }

                int.TryParse(userMenuChoice, out userChosenMenuNumber);
            } while (userChosenMenuNumber < 0 || userChosenMenuNumber > 3 || !int.TryParse(userMenuChoice, out userChosenMenuNumber));

            this.ExecuteUserChoice(userChosenMenuNumber, geographicDataProvider, farmDirectoryPath);
        }

        public void ExecuteUserChoice(int userChosenMenuNumber, GeographicDataProvider geographicDataProvider, string farmDirectoryPath)
        {
            if (userChosenMenuNumber == 1)
            {
                //exit the program
                Environment.Exit(1);
            }

            ///////////Get Polygon ID From User///////////////////////////
            if (userChosenMenuNumber == 2)
            {
                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.WriteLine(Properties.Resources.PromptToEnterPolygonID);
                var polygonIDString = Console.ReadLine();

                // int.Parse(null) throws ArgumentNullException, which would surface as a crash rather than an
                // explanation.
                if (polygonIDString == null)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(Properties.Resources.NoConsoleInputAvailable);
                    Console.ForegroundColor = ConsoleColor.White;
                    Environment.Exit(1);
                }

                var polygonID = int.Parse(polygonIDString);

                if (PolygonIDList.Contains(polygonID))
                {
                    var geographicData = geographicDataProvider.GetGeographicalData(polygonID);
                    var farm = new Farm() { PolygonId = polygonID, GeographicData = geographicData };
                    _directoryHandler.GenerateGlobalSettingsFile(farmDirectoryPath, farm);
                }

                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(String.Format(Properties.Resources.NotAValidPolygonID, polygonIDString));
                    throw new Exception("Not A Valid Polygon ID");
                }

                Console.ResetColor();

            }

            ///////////Create Default Lethbridge Settings File///////////////////////////
            if (userChosenMenuNumber == 3)
            {
                Console.WriteLine(String.Format(Properties.Resources.CreatingDefaultLethbridgeGeographicData, farmDirectoryPath));

                var lethbridgePolygonID = 793006;
                var lethbridgeGeographicData = geographicDataProvider.GetGeographicalData(lethbridgePolygonID);
                var climateData = _climateProvider.GetClimateData(lethbridgePolygonID, TimeFrame.NineteenNinetyToTwoThousandSeventeen);

                _directoryHandler.GenerateGlobalSettingsFile(farmDirectoryPath, new Farm() { PolygonId = lethbridgePolygonID, GeographicData = lethbridgeGeographicData, ClimateData = climateData });
            }
        }

        public void ApplyClimateData(Dictionary<string, string> userSettings, Farm farm)
        {
            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_ClimateDataAcquisition))
            {
                farm.ClimateAcquisition = farm.ClimateAcquisitionStringToEnum(userSettings[H.Core.Properties.Resources.Settings_ClimateDataAcquisition]);
            }

            farm.ClimateData.BarnTemperatureData = _indoorTemperatureProvider.GetIndoorTemperature(farm.Province); 

            switch (farm.ClimateAcquisition)
            {
                case Farm.ChosenClimateAcquisition.Custom:
                    {
                        farm.ClimateData = new ClimateData()
                        {
                            PrecipitationData =
                        {
                            January = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_JanuaryPrecipitation]), false),
                            February = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_FebruaryPrecipitation]), false),
                            March = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_MarchPrecipitation]), false),
                            April = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_AprilPrecipitation]), false),
                            May = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_MayPrecipitation]), false),
                            June = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_JunePrecipitation]), false),
                            July = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_JulyPrecipitation]), false),
                            August = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_AugustPrecipitation]), false),
                            September = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_SeptemberPrecipitation]),
                                false),
                            October = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_OctoberPrecipitation]), false),
                            November = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_NovemberPrecipitation]), false),
                            December = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_DecemberPrecipitation]), false),
                        },

                            EvapotranspirationData =
                        {
                            January = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_JanuaryPotentialEvapotranspiration]),
                                false),
                            February = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_FebruaryPotentialEvapotranspiration]),
                                false),
                            March = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_MarchPotentialEvapotranspiration]),
                                false),
                            April = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_AprilPotentialEvapotranspiration]),
                                false),
                            May = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_MayPotentialEvapotranspiration]), false),
                            June = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_JunePotentialEvapotranspiration]),
                                false),
                            July = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_JulyPotentialEvapotranspiration]),
                                false),
                            August = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_AugustPotentialEvapotranspiration]),
                                false),
                            September = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_SeptemberPotentialEvapotranspiration]),
                                false),
                            October = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_OctoberPotentialEvapotranspiration]),
                                false),
                            November = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_NovemberPotentialEvapotranspiration]),
                                false),
                            December = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.MillimetersPerYear,
                                double.Parse(
                                    userSettings[H.Core.Properties.Resources.Settings_DecemberPotentialEvapotranspiration]),
                                false),
                        },

                            TemperatureData =
                        {
                            January = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_JanuaryMeanTemperature]),
                                false),
                            February = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_FebruaryMeanTemperature]),
                                false),
                            March = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_MarchMeanTemperature]), false),
                            April = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_AprilMeanTemperature]), false),
                            May = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_MayMeanTemperature]), false),
                            June = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_JuneMeanTemperature]), false),
                            July = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_JulyMeanTemperature]), false),
                            August = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_AugustMeanTemperature]), false),
                            September = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_SeptemberMeanTemperature]),
                                false),
                            October = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_OctoberMeanTemperature]),
                                false),
                            November = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_NovemberMeanTemperature]),
                                false),
                            December = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(
                                CLIUnitsOfMeasurementConstants.measurementSystem,
                                MetricUnitsOfMeasurement.DegreesCelsius,
                                double.Parse(userSettings[H.Core.Properties.Resources.Settings_DecemberMeanTemperature]),
                                false),
                        },
                        };
                        break;
                    }

                case Farm.ChosenClimateAcquisition.InputFile:
                    {
                        farm.ClimateData = _climateProvider.Get(farm.ClimateDataFileName, farm.Defaults.TimeFrame, farm);
                        break;
                    }

                default:
                    farm.ClimateData = _climateProvider.Get(farm.Latitude, farm.Longitude, farm.Defaults.TimeFrame, farm);
                    break;
            }
        }

        #endregion

        #region Private Methods

        private void ApplyGeographicData(Dictionary<string, string> userSettings, Farm farm)
        {
            if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_SoilDataAcquisitionMethod))
            {
                farm.Defaults.SoilDataAcquisitionMethod = (SoilDataAcquisitionMethod)Enum.Parse(typeof(SoilDataAcquisitionMethod), userSettings[H.Core.Properties.Resources.Settings_SoilDataAcquisitionMethod], true);
            }

            var userGeographicData = new GeographicData();
            switch (farm.Defaults.SoilDataAcquisitionMethod)
            {
                case SoilDataAcquisitionMethod.Custom:
                    {
                        userGeographicData = new GeographicData()
                        {
                            DefaultSoilData =
                        {
                            Province = (Province)Enum.Parse(typeof(Province), userSettings[H.Core.Properties.Resources.Settings_Province], true),
                            YearOfObservation = int.Parse(userSettings[H.Core.Properties.Resources.Settings_YearOfObservation]),
                            EcodistrictId = int.Parse(userSettings[H.Core.Properties.Resources.Settings_EcodistrictID]),
                            SoilGreatGroup =  (SoilGreatGroupType)Enum.Parse(typeof(SoilGreatGroupType), userSettings[H.Core.Properties.Resources.Settings_SoilGreatGroup], true),
                            BulkDensity = double.Parse(userSettings[H.Core.Properties.Resources.Settings_BulkDensity]),
                            SoilTexture = (SoilTexture)Enum.Parse(typeof(SoilTexture), userSettings[H.Core.Properties.Resources.Settings_SoilTexture], true),
                            SoilPh = double.Parse(userSettings[H.Core.Properties.Resources.Settings_SoilPh]),
                            TopLayerThickness = _unitsOfMeasurementCalculator.GetUnitsOfMeasurementValue(CLIUnitsOfMeasurementConstants.measurementSystem, MetricUnitsOfMeasurement.Millimeters, double.Parse(userSettings[H.Core.Properties.Resources.Settings_TopLayerThickness]), false),
                            ProportionOfSandInSoil = double.Parse(userSettings[H.Core.Properties.Resources.Settings_ProportionOfSandInSoil]),
                            ProportionOfClayInSoil = double.Parse(userSettings[H.Core.Properties.Resources.Settings_ProportionOfClayInSoil]),
                            ProportionOfSoilOrganicCarbon = double.Parse(userSettings[H.Core.Properties.Resources.Settings_ProportionOfSoilOrganicCarbon]),
                        },
                        };

                        if (userSettings.ContainsKey(H.Core.Properties.Resources.Settings_SoilFunctionalCategory))
                        {
                            userGeographicData.DefaultSoilData.SoilFunctionalCategory = (SoilFunctionalCategory)Enum.Parse(typeof(SoilFunctionalCategory), userSettings[H.Core.Properties.Resources.Settings_SoilFunctionalCategory], true);
                        }

                        farm.GeographicData = userGeographicData;

                        break;
                    }

                default:
                    {
                        // Default/SLC
                        _soilService.SetGeographicalData(farm);

                        break;
                    }
            }
        }

        #endregion
    }
}

