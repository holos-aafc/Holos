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
            foreach (var columnName in this.GetColumnNames(componentKeys))
            {
                stringBuilder.Append(columnName + columnSeparator);
            }

            stringBuilder.Append(Environment.NewLine);

            foreach (var row in this.BuildCellRows(farm, fieldSystemComponent, detailsScreenViewCropViewItems))
            {
                foreach (var cell in row)
                {
                    stringBuilder.Append(cell.Text + columnSeparator);
                }

                stringBuilder.Append(Environment.NewLine);
            }

            return stringBuilder.ToString();
        }

        /// <summary>
        /// Returns the column names, in the order the values of a row are in
        /// </summary>
        public List<string> GetColumnNames(Dictionary<string, ImperialUnitsOfMeasurement?> componentKeys)
        {
            return componentKeys.Select(x => x.Key.Trim()).ToList();
        }

        /// <summary>
        /// Returns the column values of a field for each of the view items given, in the order of the column names
        /// </summary>
        /// <param name="farm">The farm the field belongs to</param>
        /// <param name="fieldSystemComponent">The field</param>
        /// <param name="detailsScreenViewCropViewItems">The view items of the field, one for each year</param>
        public List<List<InputCell>> BuildCellRows(Farm farm,
                                                   FieldSystemComponent fieldSystemComponent,
                                                   List<CropViewItem> detailsScreenViewCropViewItems)
        {
            var result = new List<List<InputCell>>();

            foreach (var viewItem in detailsScreenViewCropViewItems)
            {
                var row = new List<InputCell>();

                // In some old farms the tillage factor was not calculated (it is 0). The row then holds the calculated
                // factor, and the view item is left as it is.
                var tillageFactor = viewItem.TillageFactor;
                if (Math.Abs(tillageFactor) < double.Epsilon)
                {
                    tillageFactor = _fieldResultsService.CalculateTillageFactor(viewItem, farm);
                }

                var fertilizerApplication = viewItem.FertilizerApplicationViewItems.FirstOrDefault();

                row.Add(InputCell.From(viewItem.PhaseNumber));
                row.Add(InputCell.From(fieldSystemComponent.Name));
                row.Add(InputCell.From(viewItem.Area));
                row.Add(InputCell.From(viewItem.YearOfObservation));
                row.Add(InputCell.From(viewItem.Year));
                row.Add(InputCell.From(viewItem.CropType));
                row.Add(InputCell.From(viewItem.TillageType));
                row.Add(InputCell.From(viewItem.YearInPerennialStand));
                row.Add(InputCell.From(viewItem.PerennialStandGroupId));
                row.Add(InputCell.From(viewItem.PerennialStandLength));
                row.Add(InputCell.From(viewItem.BiomassCoefficientProduct));
                row.Add(InputCell.From(viewItem.BiomassCoefficientStraw));
                row.Add(InputCell.From(viewItem.BiomassCoefficientRoots));
                row.Add(InputCell.From(viewItem.BiomassCoefficientExtraroot));
                row.Add(InputCell.From(viewItem.NitrogenContentInProduct));
                row.Add(InputCell.From(viewItem.NitrogenContentInStraw));
                row.Add(InputCell.From(viewItem.NitrogenContentInRoots));
                row.Add(InputCell.From(viewItem.NitrogenContentInExtraroot));
                row.Add(InputCell.From(viewItem.NitrogenFixation));
                row.Add(InputCell.From(viewItem.NitrogenDepositionAmount));
                row.Add(InputCell.From(viewItem.CarbonConcentration));
                row.Add(InputCell.From(viewItem.Yield));
                row.Add(InputCell.From(viewItem.HarvestMethod));
                row.Add(InputCell.From((fertilizerApplication != null ? fertilizerApplication.AmountOfNitrogenApplied : 0.0)));
                row.Add(InputCell.From(viewItem.PhosphorusFertilizerRate));
                row.Add(InputCell.From(viewItem.IsIrrigated));
                row.Add(InputCell.From(viewItem.IrrigationType));
                row.Add(InputCell.From(viewItem.AmountOfIrrigation));
                row.Add(InputCell.From(viewItem.MoistureContentOfCrop));
                row.Add(InputCell.From(viewItem.MoistureContentOfCropPercentage));
                row.Add(InputCell.From(viewItem.PercentageOfStrawReturnedToSoil));
                row.Add(InputCell.From(viewItem.PercentageOfRootsReturnedToSoil));
                row.Add(InputCell.From(viewItem.PercentageOfProductYieldReturnedToSoil));
                row.Add(InputCell.From(viewItem.PercentageOfExtraRootsReturnedToSoil));
                row.Add(InputCell.From(viewItem.IsPesticideUsed));
                row.Add(InputCell.From(viewItem.NumberOfPesticidePasses));

                this.ProcessManureApplications(row, viewItem, fieldSystemComponent);

                row.Add(InputCell.From(viewItem.UnderSownCropsUsed));

                this.ProcessGrazingViewItems(row, viewItem, fieldSystemComponent);

                row.Add(InputCell.From(viewItem.FieldSystemComponentGuid));
                row.Add(InputCell.From(viewItem.TimePeriodCategoryString));
                row.Add(InputCell.From(viewItem.ClimateParameter));
                row.Add(InputCell.From(tillageFactor));
                row.Add(InputCell.From(viewItem.ManagementFactor));
                row.Add(InputCell.From(viewItem.PlantCarbonInAgriculturalProduct));
                row.Add(InputCell.From(viewItem.CarbonInputFromProduct));
                row.Add(InputCell.From(viewItem.CarbonInputFromStraw));
                row.Add(InputCell.From(viewItem.CarbonInputFromRoots));
                row.Add(InputCell.From(viewItem.CarbonInputFromExtraroots));
                row.Add(InputCell.From(fieldSystemComponent.SizeOfFirstRotationInField()));
                row.Add(InputCell.From(viewItem.AboveGroundCarbonInput));
                row.Add(InputCell.From(viewItem.BelowGroundCarbonInput));
                row.Add(InputCell.From(viewItem.ManureCarbonInputsPerHectare));
                row.Add(InputCell.From(viewItem.DigestateCarbonInputsPerHectare));
                row.Add(InputCell.From(viewItem.TotalCarbonInputs));
                row.Add(InputCell.From(viewItem.Sand));
                row.Add(InputCell.From(viewItem.LigninContent));
                row.Add(InputCell.From(viewItem.WFac));
                row.Add(InputCell.From(viewItem.TFac));
                row.Add(InputCell.From(viewItem.TotalNitrogenInputsForIpccTier2));
                row.Add(InputCell.From(viewItem.NitrogenContent));
                row.Add(InputCell.From(viewItem.AboveGroundResidueDryMatter));
                row.Add(InputCell.From(viewItem.BelowGroundResidueDryMatter));
                row.Add(InputCell.From(viewItem.FuelEnergy));
                row.Add(InputCell.From(viewItem.HerbicideEnergy));

                if (fertilizerApplication != null && fertilizerApplication.FertilizerBlendData != null)
                {
                    row.Add(InputCell.From(fertilizerApplication.FertilizerBlendData.FertilizerBlend));
                }
                else
                {
                    row.Add(InputCell.From(FertilizerBlends.Custom));
                }

                if (fertilizerApplication != null)
                {
                    row.Add(InputCell.From(fertilizerApplication.FertilizerApplicationMethodology));
                }
                else
                {
                    row.Add(InputCell.From(FertilizerApplicationMethodologies.Broadcast));
                }

                result.Add(row);
            }

            return result;
        }



        #endregion

        #region Private Methods

        private void ProcessGrazingViewItems(
            List<InputCell> row,
            CropViewItem viewItem,
            FieldSystemComponent fieldComponent)
        {
            var grazingViewItemsInYear = fieldComponent.GetGrazingViewItemsInYear(viewItem.Year);
            var cropIsGrazed = grazingViewItemsInYear.Any();
            row.Add(new InputCell(cropIsGrazed, cropIsGrazed.ToString().ToUpperInvariant()));
        }

        /// <summary>
        /// Convert the farm's manure applications to the field into a string representation that can be read by the CLI input system
        /// </summary>
        private void ProcessManureApplications(
            List<InputCell> row,
            CropViewItem viewItem,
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

                    row.Add(new InputCell(true, true.ToString().ToUpperInvariant())); // ManureApplied (bool)
                    row.Add(InputCell.From(singleApplication.AmountOfManureAppliedPerHectare));
                    row.Add(InputCell.From(singleApplication.ManureApplicationMethod));
                    row.Add(InputCell.From(sourceType));
                    row.Add(InputCell.From(singleApplication.ManureStateType));
                    row.Add(InputCell.From(singleApplication.ManureLocationSourceType));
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

                    row.Add(new InputCell(true, true.ToString().ToUpperInvariant())); // ManureApplied (bool)
                    row.Add(InputCell.From(firstLargestApplication.AmountOfManureAppliedPerHectare));
                    row.Add(InputCell.From(firstLargestApplication.ManureApplicationMethod));
                    row.Add(InputCell.From(sourceType));
                    row.Add(InputCell.From(firstLargestApplication.ManureStateType));
                    row.Add(InputCell.From(firstLargestApplication.ManureLocationSourceType));
                }
            }
            else
            {
                row.Add(InputCell.From(viewItem.ManureApplied));
                row.Add(InputCell.From(viewItem.AmountOfManureApplied));
                row.Add(InputCell.From(viewItem.ManureApplicationType));
                row.Add(InputCell.From(viewItem.ManureAnimalSourceType));
                row.Add(InputCell.From(viewItem.ManureStateType));
                row.Add(InputCell.From(viewItem.ManureLocationSourceType));
            }
        }

        #endregion
    }
}
