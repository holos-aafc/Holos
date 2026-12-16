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
using H.Core.Models.Animals.Sheep;
using H.Core.Models.LandManagement.Fields;
using System.Globalization;

namespace H.CLI.Converters
{
    public class SheepConverter : AnimalConverterBase, IConverter
    {
        #region Properties

        protected override AnimalInputFileWriterBase Writer { get; } = new SheepInputFileWriter();

        #endregion

        #region Public Methods

        public List<ComponentBase> ConvertParsedComponent(List<List<IComponentTemporaryInput>> fileList, Farm farm)
        {
            foreach (var inputFile in fileList)
            {
                var component = this.BuildComponent<SheepTemporaryInput>(inputFile);

                this.Components.Add(component);
            }

            return Components;
        }

        #endregion
    }
}
