using H.CLI.UserInput;
using System;
using System.Collections.Generic;
using H.Core.Models;
using H.Core.Services.InputFiles;

namespace H.CLI.FileAndDirectoryAccessors
{
    /// <summary>
    /// The settings file of a farm, in the language and the units of measurement the CLI is running with
    /// </summary>
    public class BuildSettingsFileString
    {
        #region Fields

        public List<string> keys = new List<string>();

        #endregion

        #region Constructors

        /// <param name="farm">The farm to build the settings file for. This can come from and imported (exported from GUI) farm so it must be passed as an argument.</param>
        public BuildSettingsFileString(Farm farm)
        {
            var builder = new FarmSettingsFileBuilder(farm, CLILanguageConstants.culture, CLIUnitsOfMeasurementConstants.measurementSystem);

            keys = builder.Keys;
            this.FileContents = builder.BuildFileContents();

            foreach (var error in builder.Errors)
            {
                var prevColor = Console.ForegroundColor;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("ERROR: " + error);
                Console.ForegroundColor = prevColor;
            }
        }

        #endregion

        #region Properties

        /// <summary>
        /// The contents of the settings file
        /// </summary>
        public string FileContents { get; }

        #endregion
    }
}
