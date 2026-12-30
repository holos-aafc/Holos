using System.Collections.Generic;
using System.Globalization;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Writes the inputs of a other livestock component as the contents of an input file
    /// </summary>
    public class OtherLivestockInputFileWriter : AnimalInputFileWriterBase
    {
        #region Public Methods

        public override AnimalKeyBase GetHeaders()
        {
            return new OtherLivestockKeys();
        }

        #endregion

        #region Private Methods

        protected override void PopulateRowData(AnimalComponentBase component, AnimalGroup animalGroup, ManagementPeriod managementPeriod, List<InputCell> row)
        {
            row.Add(InputCell.From(component.Name));
            row.Add(InputCell.From(component.GetType()));
            row.Add(InputCell.From(animalGroup.Name));
            row.Add(InputCell.From(animalGroup.GroupType));

            row.Add(InputCell.From(managementPeriod.Name));
            row.Add(InputCell.From(managementPeriod.Start, "d"));
            row.Add(InputCell.From(managementPeriod.Duration.Days));
            row.Add(InputCell.From(managementPeriod.NumberOfAnimals));
            row.Add(InputCell.From(managementPeriod.ProductionStage));

            row.Add(InputCell.From(managementPeriod.HousingDetails.HousingType));
            if (managementPeriod.HousingDetails.PastureLocation != null)
            {
                row.Add(InputCell.From(managementPeriod.HousingDetails.PastureLocation.Guid));
            }
            else
            {
                row.Add(InputCell.From(InputFileConstants.NotApplicable));
            }
            row.Add(InputCell.From(managementPeriod.ManureDetails.StateType));
            row.Add(InputCell.From(managementPeriod.ManureDetails.YearlyManureMethaneRate, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.NitrogenExretionRate, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.YearlyEntericMethaneRate, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.N2ODirectEmissionFactor, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.VolatilizationFraction, CultureInfo.InvariantCulture));

            row.Add(InputCell.From(managementPeriod.ManureDetails.DailyManureMethaneEmissionRate, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.MethaneProducingCapacityOfManure, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.MethaneConversionFactor, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.VolatileSolids, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.EmissionFactorVolatilization, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.EmissionFactorLeaching, CultureInfo.InvariantCulture));
            row.Add(InputCell.From(managementPeriod.ManureDetails.LeachingFraction, CultureInfo.InvariantCulture));
        }

        #endregion
    }
}
