using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Navigation;
using H.Core.Mappers;
using H.Core.Calculators.Economics;
using H.Core.Calculators.Infrastructure;
using H.Core.Calculators.Nitrogen;
using H.Core.Calculators.UnitsOfMeasurement;
using H.Core.Emissions.Results;
using H.Core.Enumerations;
using H.Core.Events;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Models.Infrastructure;
using H.Core.Models.LandManagement.Fields;
using H.Core.Models.LandManagement.Rotation;
using H.Core.Models.Results;
using H.Core.Providers;
using H.Core.Providers.Animals;
using H.Core.Providers.Climate;
using H.Core.Providers.Evapotranspiration;
using H.Core.Providers.Feed;
using H.Core.Providers.Precipitation;
using H.Core.Providers.Soil;
using H.Core.Providers.Temperature;
using H.Core.Services.Animals;
using H.Core.Services.Initialization;
using H.Core.Services.LandManagement;
using H.Infrastructure;
using Newtonsoft.Json;
using Prism.Events;

namespace H.Core.Services
{
    public class FarmResultsService : IFarmResultsService
    {
        #region Fields

        private readonly IManureService _manureService;

        private readonly IFieldComponentHelper _fieldComponentHelper = new FieldComponentHelper();
        private readonly IAnimalComponentHelper _animalComponentHelper = new AnimalComponentHelper();
        private readonly IAnaerobicDigestionComponentHelper _anaerobicDigestionComponentHelper = new AnaerobicDigestionComponentHelper();

        // Rebuilt fresh per farm run from the factory (they carry per-run state - soil-carbon N pools, N2O caches - that
        // must not leak between farms). See RebuildFieldCalculationGraph.
        private readonly IFieldResultsServiceFactory _fieldResultsServiceFactory;
        private IFieldResultsService _fieldResultsService;
        private readonly IAnimalService _animalResultsService;
        private readonly IADCalculator _adCalculator;

        private readonly ModelMapper<Farm> _farmMapper;
        private readonly ModelMapper<Defaults> _defaultsMapper;
        private readonly ModelMapper<DailyClimateData> _dailyClimateDataMapper;
        private readonly ModelMapper<SoilData> _soilDataMapper;
        private readonly ModelMapper<CustomUserYieldData> _customYieldDataMapper;
        private readonly ModelMapper<ClimateData> _climateDataMapper;
        private readonly ModelMapper<GeographicData> _geographicDataMapper;

        private readonly IEventAggregator _eventAggregator;

        private EconomicsCalculator _economicsCalculator;
        private IN2OEmissionFactorCalculator _n2OEmissionFactorCalculator;

        #endregion

        #region Constructors
        public FarmResultsService(IEventAggregator eventAggregator, IFieldResultsServiceFactory fieldResultsServiceFactory, IADCalculator adCalculator, IManureService manureService, IAnimalService animalService)
        {
            if (animalService != null)
            {
                _animalResultsService = animalService;
            }
            else
            {
                throw new ArgumentNullException(nameof(animalService));
            }

            if (manureService != null)
            {
                _manureService = manureService;
            }
            else
            {
                throw new ArgumentNullException(nameof(manureService));
            }

            if (adCalculator != null)
            {
                _adCalculator = adCalculator;
            }
            else
            {
                throw new ArgumentNullException(nameof(adCalculator));
            }

            if (fieldResultsServiceFactory != null)
            {
                _fieldResultsServiceFactory = fieldResultsServiceFactory;

                // Populate the field-graph fields so the service is usable before the first run; every run rebuilds them
                // with that run's manure-tank store injected.
                this.RebuildFieldCalculationGraph(sharedManureTankStore: null);
            }
            else
            {
                throw new ArgumentNullException(nameof(fieldResultsServiceFactory));
            }

            if (eventAggregator != null)
            {
                _eventAggregator = eventAggregator;
            }
            else
            {
                throw new ArgumentNullException(nameof(eventAggregator));
            }

            #region Mappers

            // Farm's Diets / DefaultManureCompositionData / DefaultsCompositionOfBeddingMaterials were deep-copied by the
            // old bundled config (it registered Diet/DefaultManureCompositionData/Table_30 alongside Farm). ReplicateFarm
            // now reproduces those deep copies with explicit clone loops, so this mapper only needs the Farm map itself.
            _farmMapper = new ModelMapper<Farm>(
                nameof(Farm.Name), nameof(Farm.Guid), nameof(Farm.Defaults), nameof(Farm.StageStates),
                nameof(Farm.ClimateData), nameof(Farm.GeographicData), nameof(Farm.Components));

            _defaultsMapper = new ModelMapper<Defaults>();

            // ClimateData's Precipitation/Temperature/Evapotranspiration/BarnTemperature were deep-copied by the old
            // bundled config; ReplicateFarm reproduces those with explicit clones after this map runs.
            _climateDataMapper = new ModelMapper<ClimateData>(
                nameof(ClimateData.DailyClimateData), nameof(ClimateData.Guid));

            _dailyClimateDataMapper = new ModelMapper<DailyClimateData>();

            _geographicDataMapper = new ModelMapper<GeographicData>(
                nameof(GeographicData.SoilDataForAllComponentsWithinPolygon),
                nameof(GeographicData.DefaultSoilData),
                nameof(GeographicData.CustomYieldData),
                nameof(GeographicData.Guid));

            _soilDataMapper = new ModelMapper<SoilData>();

            _customYieldDataMapper = new ModelMapper<CustomUserYieldData>();

            #endregion
        }

        #endregion

        #region Properties

        public bool CropEconomicDataApplied { get; set; }

        #endregion

        #region Private Methods

        /// <summary>
        /// Builds a fresh field-results calculation graph (field service + its shared N2O calculator + a matching
        /// economics calculator) from the factory. Called once per run so no per-run state carries between farms.
        /// </summary>
        private void RebuildFieldCalculationGraph(ManureTankStore sharedManureTankStore)
        {
            var graph = _fieldResultsServiceFactory.Create(sharedManureTankStore);

            _fieldResultsService = graph.FieldResultsService;
            _n2OEmissionFactorCalculator = graph.N2OEmissionFactorCalculator;
            _economicsCalculator = new EconomicsCalculator(_fieldResultsService);
        }

        /// <summary>
        /// A copy of the precipitation normals with a guid of its own. Changing a month recalculates the growing
        /// season total, so the values are copied before the copy starts listening for changes, which leaves it
        /// holding the total of the normals it was copied from.
        /// </summary>
        private static PrecipitationData ReplicatePrecipitationData(PrecipitationData precipitationData)
        {
            if (precipitationData == null)
            {
                return null;
            }

            var result = new PrecipitationData(false);
            PropertyMapper.CopyTo(precipitationData, result, nameof(ModelBase.Guid));
            result.AttachEventHandlers();

            return result;
        }

        /// <summary>
        /// A copy of the evapotranspiration normals with a guid of its own, made the same way as
        /// <see cref="ReplicatePrecipitationData"/>.
        /// </summary>
        private static EvapotranspirationData ReplicateEvapotranspirationData(EvapotranspirationData evapotranspirationData)
        {
            if (evapotranspirationData == null)
            {
                return null;
            }

            var result = new EvapotranspirationData(false);
            PropertyMapper.CopyTo(evapotranspirationData, result, nameof(ModelBase.Guid));
            result.AttachEventHandlers();

            return result;
        }

        /// <summary>
        /// A copy of the temperature normals with a guid of its own
        /// </summary>
        private static TemperatureData ReplicateTemperatureData(TemperatureData temperatureData)
        {
            return PropertyMapper.Clone(temperatureData, nameof(ModelBase.Guid));
        }

        /// <summary>
        /// A field with its historical and projected periods, in the order they are held
        /// </summary>
        private static List<FieldSystemComponent> GetFieldAndItsPeriods(FieldSystemComponent fieldSystemComponent)
        {
            var result = new List<FieldSystemComponent>();

            result.AddRange(fieldSystemComponent.HistoricalComponents.OfType<FieldSystemComponent>());
            result.Add(fieldSystemComponent);
            result.AddRange(fieldSystemComponent.ProjectedComponents.OfType<FieldSystemComponent>());

            return result;
        }

        /// <summary>
        /// Records, for every crop and cover crop of a field and its periods, the guid of its copy. A field is
        /// replicated crop by crop in the order the crops are held, so each crop is paired with the one at the same
        /// position on the copy.
        /// </summary>
        private static void CollectReplicatedCropGuids(
            FieldSystemComponent fieldSystemComponent,
            FieldSystemComponent replicatedFieldSystemComponent,
            IDictionary<Guid, Guid> replicatedCropGuids)
        {
            var periods = GetFieldAndItsPeriods(fieldSystemComponent);
            var replicatedPeriods = GetFieldAndItsPeriods(replicatedFieldSystemComponent);

            for (var i = 0; i < periods.Count && i < replicatedPeriods.Count; i++)
            {
                var crops = periods[i].CropViewItems.Concat(periods[i].CoverCrops).ToList();
                var replicatedCrops = replicatedPeriods[i].CropViewItems.Concat(replicatedPeriods[i].CoverCrops).ToList();

                for (var j = 0; j < crops.Count && j < replicatedCrops.Count; j++)
                {
                    replicatedCropGuids[crops[j].Guid] = replicatedCrops[j].Guid;
                }
            }
        }

        /// <summary>
        /// Records the guid of the copy of an animal component and of each of its groups and management periods. A
        /// component is replicated group by group and period by period in the order they are held, so each is paired
        /// with the one at the same position on the copy.
        /// </summary>
        private static void CollectReplicatedAnimalGuids(
            AnimalComponentBase animalComponent,
            AnimalComponentBase replicatedAnimalComponent,
            IDictionary<Guid, Guid> replicatedAnimalGuids)
        {
            replicatedAnimalGuids[animalComponent.Guid] = replicatedAnimalComponent.Guid;

            for (var i = 0; i < animalComponent.Groups.Count && i < replicatedAnimalComponent.Groups.Count; i++)
            {
                var group = animalComponent.Groups[i];
                var replicatedGroup = replicatedAnimalComponent.Groups[i];

                replicatedAnimalGuids[group.Guid] = replicatedGroup.Guid;

                for (var j = 0; j < group.ManagementPeriods.Count && j < replicatedGroup.ManagementPeriods.Count; j++)
                {
                    replicatedAnimalGuids[group.ManagementPeriods[j].Guid] = replicatedGroup.ManagementPeriods[j].Guid;
                }
            }
        }

        /// <summary>
        /// Every crop a replicated farm holds entries on: the crops and cover crops of its fields and their periods,
        /// those held by its rotations, and its details screen rows.
        /// </summary>
        private static List<CropViewItem> GetReplicatedCrops(Farm replicatedFarm)
        {
            var fields = replicatedFarm.FieldSystemComponents.SelectMany(GetFieldAndItsPeriods).ToList();

            foreach (var rotationComponent in replicatedFarm.Components.OfType<RotationComponent>())
            {
                if (rotationComponent.FieldSystemComponent != null)
                {
                    fields.Add(rotationComponent.FieldSystemComponent);
                }

                fields.AddRange(rotationComponent.FieldSystemComponentsMappedByViewItems
                    .Where(x => x.FieldSystemComponent != null)
                    .Select(x => x.FieldSystemComponent));
            }

            var result = fields.SelectMany(x => x.CropViewItems.Concat(x.CoverCrops)).ToList();

            result.AddRange(replicatedFarm.StageStates.OfType<FieldSystemDetailsStageState>().SelectMany(x => x.DetailsScreenViewCropViewItems));

            return result;
        }

        /// <summary>
        /// Copies a component by writing it out and reading it back the way the farm file does. The copy holds
        /// everything that is saved with the component and shares nothing with it. The guids inside the copy are
        /// those of the component it was copied from, so a part that names another part of the same component by guid
        /// still finds it.
        /// </summary>
        private static ComponentBase ReplicateAsSaved(ComponentBase component)
        {
            var serializer = new JsonSerializer
            {
                // Writes the type of the component so that it is read back as that type, as Storage does
                TypeNameHandling = TypeNameHandling.Auto,
            };

            using (var writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                serializer.Serialize(writer, component, typeof(ComponentBase));

                using (var reader = new JsonTextReader(new StringReader(writer.ToString())))
                {
                    return serializer.Deserialize<ComponentBase>(reader);
                }
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Calculates final results for a farm.
        /// </summary>
        public FarmEmissionResults CalculateFarmEmissionResults(Farm farm)
        {
            var farmResults = new FarmEmissionResults();
            farmResults.Farm = farm;

            if (farm.PolygonId == 0)
            {
                // Error
                return farmResults;
            }

            Trace.TraceInformation($"{nameof(FarmResultsService)}.{nameof(CalculateFarmEmissionResults)}: calculating results for farm: '{farm.Name}'");

            if (farm.Components.Any() == false)
            {
                Trace.TraceInformation($"{nameof(FarmResultsService)}.{nameof(CalculateFarmEmissionResults)}: no components for farm: '{farm.Name}' found.");
            }

            // Field results will use animal results to calculate indirect emissions from land applied manure. We will need to reset the animal component calculation state here.
            farm.ResetAnimalResults();

            // One manure-tank store per farm run: the animal results populate each tank's daily storage, then
            // ManureService adds the whole-year totals to the same tanks - a single source of truth (issue #451).
            var manureTankStore = new ManureTankStore();

            // Build a FRESH field-results calculation graph for this run (Option 2 / scoped composition) with THIS run's
            // manure-tank store injected into its calculators, so the field / indirect-N2O / soil-carbon path reads the same
            // tanks. The graph is built fresh per run and discarded after, so no per-run state (soil-carbon N pools, N2O
            // caches, the store) can carry between farms - there is nothing to set-and-clear. Byte-identical single run.
            this.RebuildFieldCalculationGraph(manureTankStore);

            var animalResults = _animalResultsService.GetAnimalResults(farm, manureTankStore);

            farmResults.AnimalComponentEmissionsResults.AddRange(animalResults);
            _fieldResultsService.AnimalResults = animalResults;

            farmResults.AnaerobicDigestorResults.AddRange(this.CalculateAdResults(farm, animalResults.ToList(), manureTankStore));

            // Build the shared tanks' whole-year totals now - BEFORE field results - so the field / indirect-N2O path reads
            // the same tanks rather than rebuilding its own. Byte-identical: Initialize's output is a pure function of the
            // animal results and the farm's static manure applications, neither of which the field results mutate.
            _manureService.Initialize(farm, animalResults, manureTankStore);

            farmResults.FinalFieldResultViewItems.AddRange(this.CalculateFieldResults(farm));

            farmResults.ManureExportResultsViewItems.AddRange(this.CalculateManureExportEmissions(farm));

            // Economics
            farmResults.EconomicResultsViewItems.AddRange(_economicsCalculator.CalculateCropResults(farmResults));
            farmResults.EconomicsProfit = _economicsCalculator.GetTotalProfit(farmResults.EconomicResultsViewItems);

            _eventAggregator.GetEvent<FarmResultsCalculatedEvent>().Publish(new FarmResultsCalculatedEventArgs() { FarmEmissionResults = farmResults });

            Trace.TraceInformation($"{nameof(FarmResultsService)}.{nameof(CalculateFarmEmissionResults)}: results for farm: '{farm.Name}' calculated. {farmResults.ToString()}");

            return farmResults;
        }

        public List<ManureExportResultViewItem> CalculateManureExportEmissions(Farm farm)
        {
            var result = new List<ManureExportResultViewItem>();

            foreach (var manureExportViewItem in farm.ManureExportViewItems)
            {
                var manureExportResultItem = new ManureExportResultViewItem
                {
                    DateOfExport = manureExportViewItem.DateOfExport,
                };

                manureExportResultItem.DirectN2ON = _n2OEmissionFactorCalculator.CalculateTotalDirectN2ONFromExportedManure(farm, manureExportViewItem);
                manureExportResultItem.IndirectN2ON = _n2OEmissionFactorCalculator.CalculateTotalIndirectN2ONFromExportedManure(farm, manureExportViewItem);
                manureExportResultItem.NitrateLeachedEmissions = _n2OEmissionFactorCalculator.CalculateTotalNitrateLeachedFromExportedManure(farm, manureExportViewItem);
                manureExportResultItem.VolatilizationEmissions = _n2OEmissionFactorCalculator.CalculateVolatilizationEmissionsFromExportedManure(farm, manureExportViewItem);
                manureExportResultItem.AdjustedVolatilizationEmissions = _n2OEmissionFactorCalculator.CalculateAdjustedNH3NLossFromManureExports(farm, manureExportViewItem);

                result.Add(manureExportResultItem);
            }

            return result;
        }

        public List<CropResidueExportResultViewItem> CalculateCropResidueExportViewItems(Farm farm)
        {
            var result = new List<CropResidueExportResultViewItem>();

            return result;
        }

        public List<CropViewItem> CalculateFieldResults(Farm farm)
        {
            // Field results
            var finalFieldResults = _fieldResultsService.CalculateFinalResults(farm);

            return finalFieldResults;
        }

        public List<DigestorDailyOutput> CalculateAdResults(Farm farm, List<AnimalComponentEmissionsResults> animalComponentEmissionsResults, ManureTankStore manureTankStore)
        {
            return _adCalculator.CalculateResults(farm, animalComponentEmissionsResults, manureTankStore);
        }

        /// <summary>
        /// Calculates final results for a collection of farms.
        /// </summary>
        public List<FarmEmissionResults> CalculateFarmEmissionResults(IEnumerable<Farm> farms)
        {
            var result = new List<FarmEmissionResults>();

            foreach (var farm in farms)
            {
                result.Add(this.CalculateFarmEmissionResults(farm));
            }

            return result;
        }

        public List<Farm> ReplicateFarms(IEnumerable<Farm> farms)
        {
            var result = new List<Farm>();

            foreach (var farm in farms)
            {
                result.Add(this.ReplicateFarm(farm));
            }

            return result;
        }

        public Farm ReplicateFarm(Farm farm)
        {
            var replicatedFarm = new Farm
            {
                GeographicData = new GeographicData()
            };

            _farmMapper.Map(farm, replicatedFarm);
            _defaultsMapper.Map(farm.Defaults, replicatedFarm.Defaults);
            _climateDataMapper.Map(farm.ClimateData, replicatedFarm.ClimateData);
            _geographicDataMapper.Map(farm.GeographicData, replicatedFarm.GeographicData);

            replicatedFarm.Name = farm.Name;

            // Reproduce the deep copies the previous bundled AutoMapper configurations performed. The Farm and
            // ClimateData maps above are shallow, so without these explicit clones the replicated farm would share these
            // references (and their list elements) with the original farm.
            //
            // The climate normals are given guids of their own. These properties compare guids to decide whether they
            // are being given a different object, so a copy carrying the same guid would leave the original in place.
            replicatedFarm.ClimateData.PrecipitationData = ReplicatePrecipitationData(farm.ClimateData.PrecipitationData);
            replicatedFarm.ClimateData.TemperatureData = ReplicateTemperatureData(farm.ClimateData.TemperatureData);
            replicatedFarm.ClimateData.EvapotranspirationData = ReplicateEvapotranspirationData(farm.ClimateData.EvapotranspirationData);
            replicatedFarm.ClimateData.BarnTemperatureData = ReplicateTemperatureData(farm.ClimateData.BarnTemperatureData);

            replicatedFarm.Diets.Clear();
            foreach (var diet in farm.Diets)
            {
                replicatedFarm.Diets.Add(PropertyMapper.Clone(diet));
            }

            replicatedFarm.DefaultManureCompositionData.Clear();
            foreach (var defaultManureCompositionData in farm.DefaultManureCompositionData)
            {
                replicatedFarm.DefaultManureCompositionData.Add(PropertyMapper.Clone(defaultManureCompositionData));
            }

            replicatedFarm.DefaultsCompositionOfBeddingMaterials.Clear();
            foreach (var beddingMaterialComposition in farm.DefaultsCompositionOfBeddingMaterials)
            {
                replicatedFarm.DefaultsCompositionOfBeddingMaterials.Add(PropertyMapper.Clone(beddingMaterialComposition));
            }

            #region Animal Components

            // Replicated animal components, groups and management periods are given new guids, and a grazing period
            // on a crop names all three.
            var replicatedAnimalGuids = new Dictionary<Guid, Guid>();

            foreach (var animalComponent in farm.AnimalComponents.Cast<AnimalComponentBase>())
            {
                var replicatedAnimalComponent = _animalComponentHelper.ReplicateAnimalComponent(animalComponent);

                CollectReplicatedAnimalGuids(animalComponent, replicatedAnimalComponent, replicatedAnimalGuids);

                replicatedFarm.Components.Add(replicatedAnimalComponent);
            }

            #endregion

            #region FieldSystemComponents

            // Replicated fields are given new guids, so anything referring to a field by guid has to be re-pointed at
            // the copy. Collected here and used by the stage states below.
            var replicatedFieldGuids = new Dictionary<Guid, Guid>();

            // The crops and cover crops of a replicated field are given new guids as well, and a details screen row
            // names the crop it was created from.
            var replicatedCropGuids = new Dictionary<Guid, Guid>();

            // The animal components are all replicated above and the loop below only adds fields, so the set of
            // management periods does not change while it runs. Collect them once rather than per field.
            var replicatedManagementPeriods = replicatedFarm.GetAllManagementPeriods();

            foreach (var fieldSystemComponent in farm.FieldSystemComponents)
            {
                var replicatedFieldSystemComponent = _fieldComponentHelper.Replicate(fieldSystemComponent);

                replicatedFieldGuids[fieldSystemComponent.Guid] = replicatedFieldSystemComponent.Guid;
                CollectReplicatedCropGuids(fieldSystemComponent, replicatedFieldSystemComponent, replicatedCropGuids);

                // Animal components are replicated above, so the copies still point their pasture at the original
                // farm's field. Re-point them at the copy of that field.
                //
                // This must walk the REPLICATED farm - walking the original left the copy referencing another farm's
                // field, and assigning to PastureLocation.Guid rewrote the identity of the original field, breaking
                // every FieldSystemComponentGuid that referred to it.
                var originalFieldGuid = fieldSystemComponent.Guid;
                foreach (var managementPeriod in replicatedManagementPeriods)
                {
                    var housingDetails = managementPeriod.HousingDetails;
                    if (housingDetails == null || housingDetails.PastureLocation == null)
                    {
                        continue;
                    }

                    if (housingDetails.PastureLocation.Guid.Equals(originalFieldGuid))
                    {
                        housingDetails.RestorePastureLocation(replicatedFieldSystemComponent);
                    }
                }

                replicatedFarm.Components.Add(replicatedFieldSystemComponent);
            }

            #endregion

            #region AnaerobicDigestionComponents

            foreach (var anaerobicDigestionComponent in farm.AnaerobicDigestionComponents)
            {
                var replicatedAnaerobicDigestionComponent = _anaerobicDigestionComponentHelper.Replicate(anaerobicDigestionComponent, replicatedFarm.AnimalComponents);

                replicatedFarm.Components.Add(replicatedAnaerobicDigestionComponent);
            }

            #endregion

            #region Rotation and shelterbelt components

            var remainingComponents = farm.Components
                .Except(farm.AnimalComponents)
                .Except(farm.FieldSystemComponents)
                .Except(farm.AnaerobicDigestionComponents)
                .ToList();

            foreach (var component in remainingComponents)
            {
                var replicatedComponent = ReplicateAsSaved(component);
                if (replicatedComponent == null)
                {
                    continue;
                }

                if (replicatedComponent is RotationComponent replicatedRotationComponent)
                {
                    // A rotation holds a stand-in for each field it created on the farm, which names that field by guid.
                    foreach (var mapping in replicatedRotationComponent.FieldSystemComponentsMappedByViewItems)
                    {
                        if (mapping.FieldSystemComponent != null &&
                            replicatedFieldGuids.TryGetValue(mapping.FieldSystemComponent.Guid, out var replicatedGuid))
                        {
                            mapping.FieldSystemComponent.Guid = replicatedGuid;
                        }
                    }
                }

                replicatedFarm.Components.Add(replicatedComponent);
            }

            #endregion

            #region StageStates

            foreach (var fieldSystemDetailsStageState in farm.StageStates.OfType<FieldSystemDetailsStageState>().ToList())
            {
                var stageState = new FieldSystemDetailsStageState();

                // The details screen discards its rows and builds them again from the fields when this is false
                stageState.IsInitialized = fieldSystemDetailsStageState.IsInitialized;

                replicatedFarm.StageStates.Add(stageState);

                foreach (var detailsScreenViewCropViewItem in fieldSystemDetailsStageState.DetailsScreenViewCropViewItems)
                {
                    // A row holds its own copy of every entry made on it, and keeps its guid
                    var viewItem = _fieldComponentHelper.ReplicateCropViewItem(detailsScreenViewCropViewItem);
                    viewItem.Guid = detailsScreenViewCropViewItem.Guid;

                    // The map copies FieldSystemComponentGuid, which still identifies the field on the farm being
                    // copied. Without this the copy's items belong to no field on the copy, and
                    // FieldSystemDetailsStageState.GetMainCropsByField returns nothing for every one of its fields.
                    Guid replicatedFieldGuid;
                    if (replicatedFieldGuids.TryGetValue(viewItem.FieldSystemComponentGuid, out replicatedFieldGuid))
                    {
                        viewItem.FieldSystemComponentGuid = replicatedFieldGuid;
                    }

                    // The same for the crop or cover crop the row was created from
                    if (replicatedCropGuids.TryGetValue(viewItem.DetailViewItemToComponentSelectionViewItemMap, out var replicatedCropGuid))
                    {
                        viewItem.DetailViewItemToComponentSelectionViewItemMap = replicatedCropGuid;
                    }

                    stageState.DetailsScreenViewCropViewItems.Add(viewItem);
                }
            }

            #endregion

            #region Hay imports and grazing periods

            foreach (var cropViewItem in GetReplicatedCrops(replicatedFarm))
            {
                // A hay import names the field its bales were taken from by guid
                foreach (var hayImportViewItem in cropViewItem.HayImportViewItems)
                {
                    if (replicatedFieldGuids.TryGetValue(hayImportViewItem.FieldSourceGuid, out var replicatedSourceFieldGuid))
                    {
                        hayImportViewItem.FieldSourceGuid = replicatedSourceFieldGuid;
                    }
                }

                // A grazing period names the animal component, group and management period that graze the crop
                foreach (var grazingViewItem in cropViewItem.GrazingViewItems)
                {
                    if (replicatedAnimalGuids.TryGetValue(grazingViewItem.AnimalComponentGuid, out var replicatedAnimalComponentGuid))
                    {
                        grazingViewItem.AnimalComponentGuid = replicatedAnimalComponentGuid;
                    }

                    if (replicatedAnimalGuids.TryGetValue(grazingViewItem.AnimalGroupGuid, out var replicatedAnimalGroupGuid))
                    {
                        grazingViewItem.AnimalGroupGuid = replicatedAnimalGroupGuid;
                    }

                    if (replicatedAnimalGuids.TryGetValue(grazingViewItem.ManagementPeriodGuid, out var replicatedManagementPeriodGuid))
                    {
                        grazingViewItem.ManagementPeriodGuid = replicatedManagementPeriodGuid;
                    }
                }
            }

            #endregion

            #region GeographicData

            foreach (var soilData in farm.GeographicData.SoilDataForAllComponentsWithinPolygon)
            {
                var replicatedSoilData = new SoilData();
                _soilDataMapper.Map(soilData, replicatedSoilData);
                replicatedFarm.GeographicData.SoilDataForAllComponentsWithinPolygon.Add(replicatedSoilData);
            }

            _soilDataMapper.Map(farm.GeographicData.DefaultSoilData, replicatedFarm.GeographicData.DefaultSoilData);

            foreach (var customYieldData in farm.GeographicData.CustomYieldData)
            {
                var replicatedCustomYieldData = new CustomUserYieldData();
                _customYieldDataMapper.Map(customYieldData, replicatedCustomYieldData);
                replicatedFarm.GeographicData.CustomYieldData.Add(replicatedCustomYieldData);
            }

            #endregion

            #region ClimateData

            foreach (var dailyClimateData in farm.ClimateData.DailyClimateData)
            {
                var replicatedDailyClimateData = new DailyClimateData();
                _dailyClimateDataMapper.Map(dailyClimateData, replicatedDailyClimateData);
                replicatedFarm.ClimateData.DailyClimateData.Add(dailyClimateData);
            }

            #endregion

            return replicatedFarm;
        }

        #endregion
    }
}