using H.CLI.Interfaces;
using H.Core.Services.InputFiles;
using H.CLI.TemporaryComponentStorage;
using H.Core.Enumerations;
using H.Core.Providers.Feed;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using H.CLI.UserInput;
using H.Core.Models;
using H.Core.Models.Animals;

using IConverter = H.CLI.Interfaces.IConverter;
using System.Data;
using System.Globalization;
using System.Collections;

namespace H.CLI.Converters
{
    public class PoultryConverter : AnimalConverterBase,  IConverter
    {
        #region Properties

        protected override AnimalInputFileWriterBase Writer { get; } = new PoultryInputFileWriter();

        #endregion

        #region Public Methods

        public List<ComponentBase> ConvertParsedComponent(List<List<IComponentTemporaryInput>> fileList, Farm farm)
        {
            foreach (var inputFile in fileList)
            {
                var component = this.BuildComponent<PoultryTemporaryInput>(inputFile);

                this.Components.Add(component);
            }

            return Components;
        }

        #endregion
    }
}

