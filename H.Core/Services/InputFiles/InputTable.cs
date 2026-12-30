using System.Collections.Generic;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// One table of a farm's inputs: a name, the column names, and the rows. Each value of a row is a number, a true or
    /// false value, a date, or text.
    /// </summary>
    public class InputTable
    {
        #region Constructors

        public InputTable(string name, IEnumerable<string> columnNames)
        {
            this.Name = name;
            this.ColumnNames = new List<string>(columnNames);
            this.Rows = new List<List<object>>();
        }

        #endregion

        #region Properties

        public string Name { get; }

        public List<string> ColumnNames { get; }

        public List<List<object>> Rows { get; }

        #endregion
    }
}
