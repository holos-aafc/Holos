using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using H.Core.Enumerations;
using H.Core.Models;
using H.Core.Models.LandManagement.Fields;
using H.Core.Services.LandManagement;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Writes the inputs of a field component as the contents of an input file: a line of column names, then one line
    /// for each year of the field.
    /// </summary>
    public class FieldInputFileWriter
    {
        #region Fields

        private readonly IFieldResultsService _fieldResultsService;

        #endregion

        #region Constructors

        public FieldInputFileWriter(IFieldResultsService fieldResultsService)
        {
            if (fieldResultsService != null)
            {
                _fieldResultsService = fieldResultsService;
            }
            else
            {
                throw new ArgumentNullException(nameof(fieldResultsService));
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the contents of the input file of a field from a farm in single year mode
        /// </summary>
        public string BuildFileContents(Farm farm,
                                        Dictionary<string, ImperialUnitsOfMeasurement?> componentKeys,
                                        FieldSystemComponent fieldSystemComponent,
                                        string columnSeparator)
        {
            var detailsScreenViewCropViewItems = new List<CropViewItem>();

            // A field of a farm in single year mode has one view item
            var viewItem = fieldSystemComponent.GetSingleYearViewItem();

            var detailViewItem = _fieldResultsService.MapDetailsScreenViewItemFromComponentScreenViewItem(viewItem, viewItem.Year);

            detailsScreenViewCropViewItems.Add(detailViewItem);

            return this.BuildFileContents(farm: farm,
                componentKeys: componentKeys,
                fieldSystemComponent: fieldSystemComponent,
                detailsScreenViewCropViewItems: detailsScreenViewCropViewItems,
                columnSeparator: columnSeparator);
        }

        /// <summary>
        /// Returns the contents of the input file of a field, with one line for each of the view items given
        /// </summary>
        /// <param name="farm">The farm the field belongs to</param>
        /// <param name="componentKeys">The column names</param>
        /// <param name="fieldSystemComponent">The field</param>
        /// <param name="detailsScreenViewCropViewItems">The view items of the field, one for each year</param>
        /// <param name="columnSeparator">The text placed after each column</param>
        public string BuildFileContents(Farm farm,
                                        Dictionary<string, ImperialUnitsOfMeasurement?> componentKeys,
                                        FieldSystemComponent fieldSystemComponent,
                                        List<CropViewItem> detailsScreenViewCropViewItems,
                                        string columnSeparator)
        {
            var stringBuilder = new StringBuilder();
            foreach (var keyValuePair in componentKeys)
            {
                var convertedKey = keyValuePair.Key.Trim();
                stringBuilder.Append(convertedKey + columnSeparator);
            }

            stringBuilder.Append(Environment.NewLine);

            foreach (var viewItem in detailsScreenViewCropViewItems)
            {
                // In some old farms, the tillage factor was not calculated, do that now when reading the file (if the tillage factor was 0).

                if (Math.Abs(viewItem.TillageFactor) < double.Epsilon)
                {
                    viewItem.TillageFactor = _fieldResultsService.CalculateTillageFactor(viewItem, farm);
                }

                var fertilizerApplication = viewItem.FertilizerApplicationViewItems.FirstOrDefault();

                stringBuilder.Append(viewItem.PhaseNumber + columnSeparator);
                stringBuilder.Append(fieldSystemComponent.Name + columnSeparator);
                stringBuilder.Append(viewItem.Area + columnSeparator);
                stringBuilder.Append(viewItem.YearOfObservation + columnSeparator);
                stringBuilder.Append(viewItem.Year + columnSeparator);
                stringBuilder.Append(viewItem.CropType + columnSeparator);
                stringBuilder.Append(viewItem.TillageType + columnSeparator);
                stringBuilder.Append(viewItem.YearInPerennialStand + columnSeparator);
                stringBuilder.Append(viewItem.PerennialStandGroupId + columnSeparator);
                stringBuilder.Append(viewItem.PerennialStandLength + columnSeparator);
                stringBuilder.Append(viewItem.BiomassCoefficientProduct + columnSeparator);
                stringBuilder.Append(viewItem.BiomassCoefficientStraw + columnSeparator);
                stringBuilder.Append(viewItem.BiomassCoefficientRoots + columnSeparator);
                stringBuilder.Append(viewItem.BiomassCoefficientExtraroot + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenContentInProduct + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenContentInStraw + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenContentInRoots + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenContentInExtraroot + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenFixation + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenDepositionAmount + columnSeparator);
                stringBuilder.Append(viewItem.CarbonConcentration + columnSeparator);
                stringBuilder.Append(viewItem.Yield + columnSeparator);
                stringBuilder.Append(viewItem.HarvestMethod + columnSeparator);
                stringBuilder.Append((fertilizerApplication != null ? fertilizerApplication.AmountOfNitrogenApplied : 0.0) + columnSeparator);
                stringBuilder.Append(viewItem.PhosphorusFertilizerRate + columnSeparator);
                stringBuilder.Append(viewItem.IsIrrigated + columnSeparator);
                stringBuilder.Append(viewItem.IrrigationType + columnSeparator);
                stringBuilder.Append(viewItem.AmountOfIrrigation + columnSeparator);
                stringBuilder.Append(viewItem.MoistureContentOfCrop + columnSeparator);
                stringBuilder.Append(viewItem.MoistureContentOfCropPercentage + columnSeparator);
                stringBuilder.Append(viewItem.PercentageOfStrawReturnedToSoil + columnSeparator);
                stringBuilder.Append(viewItem.PercentageOfRootsReturnedToSoil + columnSeparator);
                stringBuilder.Append(viewItem.PercentageOfProductYieldReturnedToSoil + columnSeparator);
                stringBuilder.Append(viewItem.PercentageOfExtraRootsReturnedToSoil + columnSeparator);
                stringBuilder.Append(viewItem.IsPesticideUsed + columnSeparator);
                stringBuilder.Append(viewItem.NumberOfPesticidePasses + columnSeparator);

                this.ProcessManureApplications(stringBuilder, viewItem, columnSeparator, fieldSystemComponent);

                stringBuilder.Append(viewItem.UnderSownCropsUsed + columnSeparator);

                this.ProcessGrazingViewItems(stringBuilder, viewItem, columnSeparator, fieldSystemComponent);

                stringBuilder.Append(viewItem.FieldSystemComponentGuid + columnSeparator);
                stringBuilder.Append(viewItem.TimePeriodCategoryString + columnSeparator);
                stringBuilder.Append(viewItem.ClimateParameter + columnSeparator);
                stringBuilder.Append(viewItem.TillageFactor + columnSeparator);
                stringBuilder.Append(viewItem.ManagementFactor + columnSeparator);
                stringBuilder.Append(viewItem.PlantCarbonInAgriculturalProduct + columnSeparator);
                stringBuilder.Append(viewItem.CarbonInputFromProduct + columnSeparator);
                stringBuilder.Append(viewItem.CarbonInputFromStraw + columnSeparator);
                stringBuilder.Append(viewItem.CarbonInputFromRoots + columnSeparator);
                stringBuilder.Append(viewItem.CarbonInputFromExtraroots + columnSeparator);
                stringBuilder.Append(fieldSystemComponent.SizeOfFirstRotationInField() + columnSeparator);
                stringBuilder.Append(viewItem.AboveGroundCarbonInput + columnSeparator);
                stringBuilder.Append(viewItem.BelowGroundCarbonInput + columnSeparator);
                stringBuilder.Append(viewItem.ManureCarbonInputsPerHectare + columnSeparator);
                stringBuilder.Append(viewItem.DigestateCarbonInputsPerHectare + columnSeparator);
                stringBuilder.Append(viewItem.TotalCarbonInputs + columnSeparator);
                stringBuilder.Append(viewItem.Sand + columnSeparator);
                stringBuilder.Append(viewItem.LigninContent + columnSeparator);
                stringBuilder.Append(viewItem.WFac + columnSeparator);
                stringBuilder.Append(viewItem.TFac + columnSeparator);
                stringBuilder.Append(viewItem.TotalNitrogenInputsForIpccTier2 + columnSeparator);
                stringBuilder.Append(viewItem.NitrogenContent + columnSeparator);
                stringBuilder.Append(viewItem.AboveGroundResidueDryMatter + columnSeparator);
                stringBuilder.Append(viewItem.BelowGroundResidueDryMatter + columnSeparator);
                stringBuilder.Append(viewItem.FuelEnergy + columnSeparator);
                stringBuilder.Append(viewItem.HerbicideEnergy + columnSeparator);

                if (fertilizerApplication != null && fertilizerApplication.FertilizerBlendData != null)
                {
                    stringBuilder.Append(fertilizerApplication.FertilizerBlendData.FertilizerBlend + columnSeparator);
                }
                else
                {
                    stringBuilder.Append(FertilizerBlends.Custom + columnSeparator);
                }

                if (fertilizerApplication != null)
                {
                    stringBuilder.Append(fertilizerApplication.FertilizerApplicationMethodology + columnSeparator);
                }
                else
                {
                    stringBuilder.Append(FertilizerApplicationMethodologies.Broadcast + columnSeparator);
                }

                stringBuilder.Append(Environment.NewLine);
            }

            return stringBuilder.ToString();
        }

        #endregion

        #region Private Methods



        private void ProcessGrazingViewItems(
            StringBuilder stringBuilder,
            CropViewItem viewItem,
            string columnSeparator,
            FieldSystemComponent fieldComponent)
        {
            var grazingViewItemsInYear = fieldComponent.GetGrazingViewItemsInYear(viewItem.Year);
            var cropIsGrazed = grazingViewItemsInYear.Any();
            stringBuilder.Append(cropIsGrazed.ToString().ToUpperInvariant() + columnSeparator);
        }

        /// <summary>
        /// Convert the farm's manure applications to the field into a string representation that can be read by the CLI input system
        /// </summary>
        private void ProcessManureApplications(
            StringBuilder stringBuilder, 
            CropViewItem viewItem,
            string columnSeparator, 
            FieldSystemComponent fieldComponent)
        {
            // Get both livestock and import source manure applications
            var fieldManureApplicationsInYear = fieldComponent.GetAllManureApplicationsInYear(viewItem.Year);

            if (fieldManureApplicationsInYear.Any())
            {
                /*
                 * We have at least one manure application
                 */

                if (fieldManureApplicationsInYear.Count == 1)
                {
                    /*
                     * There is only one manure application made to this field
                     */

                    var singleApplication = fieldManureApplicationsInYear[0];

                    var sourceType = singleApplication.AnimalType.GetManureAnimalSource();

                    stringBuilder.Append(true.ToString().ToUpperInvariant() + columnSeparator); // ManureApplied (bool)
                    stringBuilder.Append(singleApplication.AmountOfManureAppliedPerHectare + columnSeparator);
                    stringBuilder.Append(singleApplication.ManureApplicationMethod + columnSeparator);
                    stringBuilder.Append(sourceType + columnSeparator);
                    stringBuilder.Append(singleApplication.ManureStateType + columnSeparator);
                    stringBuilder.Append(singleApplication.ManureLocationSourceType + columnSeparator);
                }
                else
                {
                    /*
                     * TODO: in the future, append multiple manure application to input file, instead of current approach to take the largest application
                     */

                    /*
                     * There are multiple manure applications. The CLI can only support adding one manure application to the field in any given year. Strategy right now is to
                     * take the largest application (by volume applied per hectare) and use that.
                     */

                    var sortedByAmount = fieldManureApplicationsInYear.OrderByDescending(x => x.AmountOfManureAppliedPerHectare);
                    var firstLargestApplication = sortedByAmount.First();

                    var sourceType = firstLargestApplication.AnimalType.GetManureAnimalSource();

                    stringBuilder.Append(true.ToString().ToUpperInvariant() + columnSeparator); // ManureApplied (bool)
                    stringBuilder.Append(firstLargestApplication.AmountOfManureAppliedPerHectare + columnSeparator);
                    stringBuilder.Append(firstLargestApplication.ManureApplicationMethod + columnSeparator);
                    stringBuilder.Append(sourceType + columnSeparator);
                    stringBuilder.Append(firstLargestApplication.ManureStateType + columnSeparator);
                    stringBuilder.Append(firstLargestApplication.ManureLocationSourceType + columnSeparator);
                }
            }
            else
            {
                stringBuilder.Append(viewItem.ManureApplied + columnSeparator);
                stringBuilder.Append(viewItem.AmountOfManureApplied + columnSeparator);
                stringBuilder.Append(viewItem.ManureApplicationType + columnSeparator);
                stringBuilder.Append(viewItem.ManureAnimalSourceType + columnSeparator);
                stringBuilder.Append(viewItem.ManureStateType + columnSeparator);
                stringBuilder.Append(viewItem.ManureLocationSourceType + columnSeparator);
            }
        }

        #endregion
    }
}
