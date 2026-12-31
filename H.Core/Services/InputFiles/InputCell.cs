using System;

namespace H.Core.Services.InputFiles
{
    /// <summary>
    /// One value of a farm's inputs, held both as the value itself and as the text an input file shows for it
    /// </summary>
    public class InputCell
    {
        #region Constructors

        public InputCell(object value, string text)
        {
            this.Value = value;
            this.Text = text ?? string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// A number, a true or false value, a date, or text
        /// </summary>
        public object Value { get; }

        /// <summary>
        /// The value as an input file shows it
        /// </summary>
        public string Text { get; }

        #endregion

        #region Public Methods

        /// <summary>
        /// A number, shown in the format given
        /// </summary>
        public static InputCell From(double value, string format)
        {
            return new InputCell(value, value.ToString(format));
        }

        /// <summary>
        /// A number, shown as the culture given writes it
        /// </summary>
        public static InputCell From(double value, IFormatProvider formatProvider)
        {
            return new InputCell(value, value.ToString(formatProvider));
        }

        /// <summary>
        /// A date, shown in the format given
        /// </summary>
        public static InputCell From(DateTime value, string format)
        {
            return new InputCell(value, value.ToString(format));
        }

        /// <summary>
        /// Any value, shown as it writes itself. A value that is not a number, a true or false value or a date is held
        /// as its text.
        /// </summary>
        public static InputCell From(object value)
        {
            if (value == null)
            {
                return new InputCell(string.Empty, string.Empty);
            }

            var text = value.ToString();
            if (value is Enum)
            {
                return new InputCell(text, text);
            }

            if (value is double || value is float || value is decimal ||
                value is int || value is long || value is short || value is byte ||
                value is uint || value is ulong || value is ushort || value is sbyte ||
                value is bool || value is DateTime)
            {
                return new InputCell(value, text);
            }

            return new InputCell(text, text);
        }

        #endregion
    }
}
