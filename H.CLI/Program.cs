using H.CLI.Properties;
using System;
using System.Deployment;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using H.CLI.FileAndDirectoryAccessors;
using H.CLI.UserInput;
using H.CLI.Processors;
using H.Core.Providers;
using H.Core.Providers.Soil;
using H.CLI.Results;
using System.Globalization;
using H.CLI.Handlers;
using H.CLI.Interfaces;
using H.Core;
using H.Core.Models;
using H.Core.Services;
using System.Collections.Generic;
using H.CLI.TemporaryComponentStorage;
using H.Core.Calculators.Carbon;
using H.Core.Calculators.Nitrogen;
using H.Core.Providers.Climate;
using H.Core.Services.Initialization;
using H.Core.Services.LandManagement;

namespace H.CLI
{
    class Program
    {
        #region Fields

        private static Storage _storage;
        private static ClimateProvider _climateProvider;
        private static SlcClimateDataProvider _slcClimateDataProvider;
        private static N2OEmissionFactorCalculator _n2OEmissionFactorCalculator;
        private static ICBMSoilCarbonCalculator _iCbmSoilCarbonCalculator;
        private static IPCCTier2SoilCarbonCalculator _ipccSoilCarbonCalculator;
        private static InitializationService _initializationService;
        private static FieldResultsService _fieldResultsService;
        private static ExportedFarmsHandler _exportedFarmsHandler;
        private static SettingsHandler _globalSettingsHandler;
        private static ProcessorHandler _processorHandler;
        private static DataInputHandler _dataInputHandler;
        private static InputHelper _inputHelper;
        private static GeographicDataProvider _geographicDataProvider;

        #endregion

        #region Constructors

        static Program()
        {
            ResetConsoleColor();
            ShowBanner();

            _storage = new Storage();
            _slcClimateDataProvider = new SlcClimateDataProvider();
            _climateProvider = new ClimateProvider(_slcClimateDataProvider);
            _n2OEmissionFactorCalculator = new N2OEmissionFactorCalculator(_climateProvider);
            _iCbmSoilCarbonCalculator = new ICBMSoilCarbonCalculator(_climateProvider, _n2OEmissionFactorCalculator);
            _ipccSoilCarbonCalculator = new IPCCTier2SoilCarbonCalculator(_climateProvider, _n2OEmissionFactorCalculator);
            _initializationService = new InitializationService();
            _fieldResultsService = new FieldResultsService(_iCbmSoilCarbonCalculator, _ipccSoilCarbonCalculator, _n2OEmissionFactorCalculator, _initializationService);
            _exportedFarmsHandler = new ExportedFarmsHandler(_fieldResultsService, _climateProvider, _storage);
            _globalSettingsHandler = new SettingsHandler(_climateProvider);
            _processorHandler = new ProcessorHandler(_fieldResultsService);
            _dataInputHandler = new DataInputHandler();
            _inputHelper = new InputHelper();

            _geographicDataProvider = new GeographicDataProvider();
            _geographicDataProvider.Initialize();
        }

        #endregion

        #region Methods

        private static void Reset()
        {
            _storage = new Storage();
        }

        /// <summary>
        /// Returns true when farms were actually processed. The two branches that fall through having done no work -
        /// no farms in the application data, and an empty farms folder - return false so Main can exit non-zero.
        /// Before the exit code was fixed every run exited 1, so those cases were non-zero by accident; without a
        /// result here they would have started reporting success.
        /// </summary>
        private static bool Run(string[] args)
        {
            // CLI arguments access 
            CLIArguments argValues = new CLIArguments();
            argValues.ParseArgs(args);

            // CLI Language 
            var userCulture = CultureInfo.CurrentCulture;
            CLILanguageConstants.SetCulture(userCulture);

            // Farm directory access
            var directoryHandler = new DirectoryHandler();
            directoryHandler.GetUsersFarmsPath(args);
            var farmsFolderPath = Directory.GetCurrentDirectory();

            // Farms exported from GUI access
            List<string> generatedFarmFolders = new List<string>();

            // Separate initialize functions with and without CLI arguments
            if (argValues.FileName != string.Empty || argValues.FolderName != string.Empty)
            {
                generatedFarmFolders = _exportedFarmsHandler.InitializeWithCLArguements(farmsFolderPath, argValues);
            }
            else
            {
                _ = _exportedFarmsHandler.Initialize(farmsFolderPath);
            }

            // Ensure output directory is not a network drive 
            DriveInfoWrapper givenPathDriveInfoWrapper = null;
            if (!string.IsNullOrEmpty(argValues.OutputPath))
            {
                DriveInfo givenPathDriveInfo = new DriveInfo(argValues.OutputPath);
                givenPathDriveInfoWrapper = new DriveInfoWrapper(givenPathDriveInfo);
            }

            InfrastructureConstants.CheckOutputDirectoryPath(argValues.OutputPath, givenPathDriveInfoWrapper, farmsFolderPath);

            // Units of measurement access
            CLIUnitsOfMeasurementConstants.PromptUserForUnitsOfMeasurement(argValues.Units);

            var applicationData = new ApplicationData();

            var templateFarmHandler = new TemplateFarmHandler();

            // Get The Directories in the "Farms" folder
            var listOfFarmPaths = directoryHandler.GetListOfFarms(farmsFolderPath, argValues, _exportedFarmsHandler.pathToExportedFarm, generatedFarmFolders);

            // Set up the geographic data provider only once to speed up processing.


            // If the directory exists and there are directories in the Farms folder - meaning there should be at least one farm folder.
            if (Directory.Exists(farmsFolderPath) && listOfFarmPaths.Any())
            {
                //if there is no template farm folder, create one
                //templateFarmHandler.CreateTemplateFarmIfNotExists(farmsFolderPath, geographicDataProvider);

                _globalSettingsHandler.InitializePolygonIDList(_geographicDataProvider);

                foreach (var farmDirectoryPath in listOfFarmPaths)
                {
                    //Are there any settings files?
                    var settingsFilePathsInFarmDirectory = Directory.GetFiles(farmDirectoryPath, "*.settings").ToList();

                    if (!settingsFilePathsInFarmDirectory.Any())
                    {
                        _globalSettingsHandler.GetUserSettingsMenuChoice(farmDirectoryPath, _geographicDataProvider);

                        // This will be the default name for the farm settings file. The user can change the name of the settings file in the Farm folder if they want to.
                        var defaultFarmSettingsFilePath = farmDirectoryPath + @"\" + Properties.Resources.NameOfSettingsFile + ".settings";

                        // We add it to our list of settings files so we can continue processing with the new settings file
                        settingsFilePathsInFarmDirectory.Add(defaultFarmSettingsFilePath);
                    }

                    //For every farm, we go through each settings file - in case the user wants to test different temperatures or other factors for that specific farm. We will output results
                    //using each settings file in each Farm
                    foreach (var settingsFilePath in settingsFilePathsInFarmDirectory)
                    {
                        if (File.Exists(settingsFilePath))
                        {
                            // Initialize And Validate Directories - Make sure all directories are valid (spelled correctly, created if not there, template files made)
                            directoryHandler.InitializeDirectoriesAndFilesForComponents(farmDirectoryPath);

                            var farmName = Path.GetFileName(farmDirectoryPath);
                            var farmSettingsFileName = Path.GetFileNameWithoutExtension(settingsFilePath);
                            var reader = new ReadSettingsFile();
                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine(String.Format(Environment.NewLine + Properties.Resources.StartingConversion, Path.GetFileName(farmDirectoryPath)));

                            // Parse And Convert Raw Input Files Into Components and add them to a Farm
                            var farm = _dataInputHandler.ProcessDataInputFiles(farmDirectoryPath);
                            farm.IsCommandLineMode = true;
                            farm.CliInputPath = farmDirectoryPath;
                            farm.SettingsFileName = farmSettingsFileName;
                            farm.Name = farmName;
                            farm.MeasurementSystemType = CLIUnitsOfMeasurementConstants.measurementSystem;
                            applicationData.DisplayUnitStrings.SetStrings(farm.MeasurementSystemType);
                            farm.MeasurementSystemSelected = true;

                            // Read Global Settings (ONLY SET ONCE) and other settings (Temperature, Precipitation, Evapotranspiration, Soil) which are specific
                            // for each Farm and therefore, are set for each farm
                            Console.WriteLine(Properties.Resources.ReadingSettingsFile);
                            reader.ReadGlobalSettings(settingsFilePath);
                            _globalSettingsHandler.ApplySettingsFromUserFile(ref applicationData, ref farm, reader.GlobalSettingsDictionary);

                            if (farm.ClimateData == null)
                            {
                                // The NASA download failed, or its precipitation scale could not be checked. The farm is not
                                // run on climate other than what its settings file asks for, and the user is told how to
                                // supply it another way.
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine(Properties.Resources.NasaClimateDataUnavailable,
                                    farm.Name + "_" + farm.SettingsFileName,
                                    farm.Latitude,
                                    farm.Longitude,
                                    H.Core.Properties.Resources.Settings_ClimateDataAcquisition,
                                    H.Core.Properties.Resources.Settings_ClimateFilename);

                                continue;
                            }

                            // Create a KeyValuePair which takes in the farmDirectoryPath and the Farm itself
                            if (farm.Components.Any())
                            {
                                applicationData.Farms.Add(farm);

                                // Set up Output Directories For The Land Management Components In The Farm
                                directoryHandler.ValidateAndCreateLandManagementDirectories(InfrastructureConstants.BaseOutputDirectoryPath, farmName);
                            }
                            else
                            {
                                Console.ForegroundColor = ConsoleColor.Yellow;
                                Console.WriteLine(Properties.Resources.FarmDoesNotContainAnyData, farm.Name + "_" + farm.SettingsFileName);
                            }
                        }
                        else
                        {
                            throw new Exception(Properties.Resources.InvalidSettingsFilePath);
                        }
                    }
                }

                if (applicationData.Farms.Any())
                {
                    _storage.ApplicationData = applicationData;
                    // Start Processing Farms
                    Console.WriteLine();
                    Console.WriteLine(Properties.Resources.StartingProcessing);

                    // Overall Results For All the Farms
                    var fieldResultsServiceFactory = new FieldResultsServiceFactory(_climateProvider, _initializationService);
                    var componentResults = new ComponentResultsProcessor(_storage, new TimePeriodHelper(), _fieldResultsService, fieldResultsServiceFactory);

                    // Get base directory of user entered path to create Total Results For All Farms folder
                    Directory.CreateDirectory(InfrastructureConstants.BaseOutputDirectoryPath + @"\" + Properties.Resources.TotalResultsForAllFarms);

                    // Output Individual Results For Each Farm's Land Management Components (list of components is filtered inside method)
                    // Slowest section because we initialize view models for every component
                    _processorHandler.InitializeComponentProcessing(_storage.ApplicationData);

                    // Calculate emissions for all farms
                    componentResults.ProcessFarms(_storage);

                    // Output all results files
                    componentResults.WriteEmissionsToFiles(applicationData);

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine(Properties.Resources.LabelProcessingComplete);
                    
                    ResetConsoleColor();

                    return true;
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(Properties.Resources.NoFarmsToProcess);
                    
                    ResetConsoleColor();

                    return false;
                }
            }
            else
            {
                /*
                 * There is nothing in the Farms Folder, create a Template Farm and instruct user to populate their folders with data files
                 */

                templateFarmHandler.CreateTemplateFarmIfNotExists(farmsFolderPath, _geographicDataProvider);
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(String.Format(Properties.Resources.InitialMessageAfterInstallation, farmsFolderPath));

                // ReadKey needs a real console: with input redirected it throws InvalidOperationException, so a
                // first run from a script died here on what is only a "press any key to continue". There is
                // nobody to press a key, so carry on.
                if (Console.IsInputRedirected == false)
                {
                    _ = Console.ReadKey();
                }

                // A template farm was created and the user was told to populate it. Nothing was processed.
                return false;
            }
        }

        public static string GetVersionString()
        {
            if (System.Deployment.Application.ApplicationDeployment.IsNetworkDeployed)
            {
                return System.Deployment.Application.ApplicationDeployment.CurrentDeployment.CurrentVersion.ToString();
            }
            else
            {
                return "1.0";
            }
        }

        static void Main(string[] args)
        {
            var continueWithAnotherRun = string.Empty;
            var lastRunProcessedFarms = false;
            do
            {
                lastRunProcessedFarms = Run(args);

                Console.WriteLine();
                Console.WriteLine();
                Console.WriteLine("Would you like to run another scenario? (Y/N)");
                continueWithAnotherRun = Console.ReadLine();

                // Null means the input stream has ended. The run itself has already finished and written its
                // results, so stop here and exit normally - this used to throw out of Main and report a failure
                // for a run that had succeeded, which any script checking the exit code would believe.
                if (continueWithAnotherRun == null)
                {
                    break;
                }

                if (_inputHelper.IsYesResponse(continueWithAnotherRun))
                {
                    Console.Clear();
                    Reset();
                }

            } while (_inputHelper.IsYesResponse(continueWithAnotherRun));

            // This was Exit(1) unconditionally, so the CLI reported a failure on every run it had just completed
            // successfully - invisible interactively, but anything driving the CLI from a script or a pipeline reads
            // the exit code and concludes the run failed. It now reflects what actually happened: zero when the last
            // run processed farms, non-zero when it had nothing to process. Other failure paths set their own
            // non-zero codes before reaching here.
            Environment.Exit(lastRunProcessedFarms ? 0 : 1);
        }

        static void ShowBanner()
        {
            Console.WriteLine();
            Console.WriteLine("HOLOS CLI " + "(" + GetVersionString() + ")");
            Console.WriteLine("Loading data please wait...");
            Console.WriteLine();
            Console.WriteLine();
        }

        static void ResetConsoleColor()
        {
            Console.BackgroundColor = ConsoleColor.Black;
            Console.ForegroundColor = ConsoleColor.White;
        }

        #endregion
    }
}