using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using H.Core.Models.Animals;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// Writes the inputs of an animal component as the contents of an input file: a line of column names, then one line
    /// for each management period of each animal group.
    /// </summary>
    public abstract class AnimalInputFileWriterBase
    {
        #region Fields

        protected const string DoubleFormat = "F6";

        #endregion

        #region Abstract Methods

        public abstract AnimalKeyBase GetHeaders();
        protected abstract void PopulateRowData(AnimalComponentBase component, AnimalGroup animalGroup, ManagementPeriod managementPeriod, List<InputCell> row);

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the column names, in the order the values of a row are in
        /// </summary>
        public List<string> GetColumnNames()
        {
            return this.GetHeaders().Keys.Select(x => x.Key.Trim()).ToList();
        }

        /// <summary>
        /// Returns the column values of each management period of each animal group, in the order of the column names
        /// </summary>
        public List<List<InputCell>> BuildCellRows(AnimalComponentBase component)
        {
            var result = new List<List<InputCell>>();

            foreach (var animalGroup in component.Groups)
            {
                foreach (var managementPeriod in animalGroup.ManagementPeriods)
                {
                    var row = new List<InputCell>();

                    this.PopulateRowData(component, animalGroup, managementPeriod, row);

                    result.Add(row);
                }
            }

            return result;
        }

        /// <summary>
        /// Returns the column values of each management period of each animal group as an input file shows them, in the
        /// order of the column names
        /// </summary>
        public List<List<string>> BuildRows(AnimalComponentBase component)
        {
            return this.BuildCellRows(component).Select(row => row.Select(cell => cell.Text).ToList()).ToList();
        }

        /// <summary>
        /// Returns the contents of the input file of an animal component
        /// </summary>
        /// <param name="component">The animal component</param>
        /// <param name="columnSeparator">The text placed after each column</param>
        public string BuildFileContents(AnimalComponentBase component, string columnSeparator)
        {
            var rows = this.BuildRows(component);

            var stringBuilder = new StringBuilder();
            foreach (var columnName in this.GetColumnNames())
            {
                stringBuilder.Append(columnName + columnSeparator);
            }

            stringBuilder.Append(Environment.NewLine);

            foreach (var row in rows)
            {
                foreach (var columnValue in row)
                {
                    stringBuilder.Append(columnValue + columnSeparator);
                }

                stringBuilder.AppendLine();
            }

            return stringBuilder.ToString();
        }

        #endregion
    }
}
