using System.Collections.Generic;
using H.Core.Enumerations;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// The dictionary below takes in a string - the header and a nullable ImperialUnitsOfMeasurement?. We do not include
    /// the MetricUnitsOfMeasurement because the calculations performed later demand that the values be in Metric.
    /// Therefore, in our parser, we need to convert all Imperial units to Metric units and to do that, we only need
    /// to know what the Imperial units are (because if its metric, we don't need to do anything because the data is already
    /// in Metric). The Imperial Units will be used in our ConvertToMetricFromImperial method using a switch statement based
    /// on the ImperialUnitsOfMeasurement here.
    /// </summary>
    public class ShelterBeltKeys : IComponentKeys
    {
        /// <summary>
        /// When you modify the key, remember to add a new property corresponding to the new key that you have added 
        /// below to the ShelterBeltTemporaryInput class in the format: "Example Format",
        /// In this case, please add a new property in the format: ExampleFormat to the concrete ShelterbeltTemporaryInput class.
        /// The order of the keys below is the order in which they will be written when creating the template files for a Shelterbelt
        /// </summary>

        public Dictionary<string, ImperialUnitsOfMeasurement?> Keys { get; set; } = new Dictionary<string, ImperialUnitsOfMeasurement?>
        {
            {Properties.Resources.Key_HardinessZone, null},
            {Properties.Resources.Key_EcodistrictId, null },
            {Properties.Resources.Key_YearOfObservation, null},
            {Properties.Resources.Key_Name, null},
            {Properties.Resources.Key_RowName, null},
            {Properties.Resources.Key_RowId, null},
            {Properties.Resources.Key_RowLength, ImperialUnitsOfMeasurement.Yards},
            {Properties.Resources.Key_PlantYear, null },
            {Properties.Resources.Key_CutYear, null },
            {Properties.Resources.Key_Species, null },
            {Properties.Resources.Key_PlantedTreeCount, null },
            {Properties.Resources.Key_LiveTreeCount, null },
            {Properties.Resources.Key_PlantedTreeSpacing, ImperialUnitsOfMeasurement.Yards },
            {Properties.Resources.Key_AverageCircumference, ImperialUnitsOfMeasurement.InchesToCm },
        };

        public bool IsHeaderOptional(string s)
        {
            return false;
        }
        public Dictionary<string, bool> MissingHeaders { get; set; } = new Dictionary<string, bool>();
    }

}
