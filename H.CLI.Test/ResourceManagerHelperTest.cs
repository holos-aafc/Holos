using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H.CLI.Test
{
    [TestClass]
    public class ResourceManagerHelperTest
    {

        [TestMethod]
        public void GetKeyGivenValueInResourceFile_FrenchStringForName_ExpectNameStringToBeReturnedGivenNom()
        {
            var result = H.Core.Properties.Resources.ResourceManager.GetResourceName("nom", CultureInfo.GetCultureInfo("fr-CA"), ResourceManagerHelper.ColumnNamePrefix);
            Assert.AreEqual("Name", result);       
        }

        /// <summary>
        /// The reader of French input files finds the name of a column from the text of its header. Every French column
        /// name has to lead back to its own key, and to no other.
        /// </summary>
        [TestMethod]
        public void GetKeyGivenValueInResourceFile_EveryFrenchColumnName_ExpectItsOwnKey()
        {
            var culture = CultureInfo.GetCultureInfo("fr-CA");
            var columnNames = H.Core.Properties.Resources.ResourceManager.GetResourceSet(culture, true, true)
                .OfType<DictionaryEntry>()
                .Where(x => x.Key.ToString().StartsWith(ResourceManagerHelper.ColumnNamePrefix, StringComparison.Ordinal))
                .Where(x => string.IsNullOrWhiteSpace(x.Value.ToString()) == false)
                .ToList();

            Assert.IsTrue(columnNames.Count > 100, $"Only {columnNames.Count} French column names were found");

            foreach (var columnName in columnNames)
            {
                var result = H.Core.Properties.Resources.ResourceManager.GetResourceName(columnName.Value.ToString(), culture, ResourceManagerHelper.ColumnNamePrefix);

                Assert.AreEqual(columnName.Key.ToString().Substring(ResourceManagerHelper.ColumnNamePrefix.Length), result, $"Column name '{columnName.Value}'");
            }
        }

        /// <summary>
        /// "superficie" is the Area column and is also the text of a label. "poids final" is the End Weight column and is
        /// also the text of a results heading.
        /// </summary>
        [TestMethod]
        public void GetKeyGivenValueInResourceFile_ColumnNameWordedLikeOtherText_ExpectTheColumnKey()
        {
            var culture = CultureInfo.GetCultureInfo("fr-CA");

            Assert.AreEqual("Area", H.Core.Properties.Resources.ResourceManager.GetResourceName("superficie", culture, ResourceManagerHelper.ColumnNamePrefix));
            Assert.AreEqual("EndWeight", H.Core.Properties.Resources.ResourceManager.GetResourceName("poids final", culture, ResourceManagerHelper.ColumnNamePrefix));
        }

        [TestMethod]
        public void GetKeyGivenValueInResourceFiles()
        {
            var result = Properties.Resources.ResourceManager.GetResourceName("Shelterbelts", CultureInfo.GetCultureInfo("en-CA"));
            Assert.AreEqual("DefaultShelterbeltInputFolder", result);
        }

        [TestMethod]
        public void GetKeyGivenValueInResourceFiles_ExpectCaseInsensitivity()
        {
            var result = Properties.Resources.ResourceManager.GetResourceName("SHElteRbelts", CultureInfo.GetCultureInfo("en-CA"));
            Assert.AreEqual("DefaultShelterbeltInputFolder", result);
        }

        [TestMethod]
        public void GetKeyGivenValueInResourceFiles_ExpectExceptionThrown_InvalidResourceValue()
        {
            Assert.ThrowsException<Exception>(() => Properties.Resources.ResourceManager.GetResourceName("NOTAVALIDRESOURCEVALUE", CultureInfo.GetCultureInfo("en-CA")));
            
        }

        [TestMethod]
        public void GetKeyGivenValueInResourceFiles_FrenchStringForShelterbelts_ExpectShelterbeltsStringToBeReturned()
        {
            var result = Properties.Resources.ResourceManager.GetResourceName("Brise-vent", CultureInfo.GetCultureInfo("fr-CA"));
            Assert.AreEqual("Shelterbelt", result);
        }

        [TestMethod]
        public void GetKeyGivenValueInResourceFiles_FrenchStringForOutputDirectoryPath_ExpectAccentsToBeValid()
        {
            var result = Properties.Resources.ResourceManager.GetResourceName(@"Répertoire de soRtie = C:\\Holos\\InterfaceDeLigneDeCommandeHolos\\Sorties", CultureInfo.GetCultureInfo("fr-CA"));
            Assert.AreEqual("OutputDirectory", result);
        }

       

    }
}
