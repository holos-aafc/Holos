using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using H.Core.Models;
using H.Core.Models.Animals;
using H.Core.Providers.Feed;
using H.Core.Services;
using H.Core.Services.Animals;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace H.Core.Test.Models.Animals
{
    /// <summary>
    /// A management period includes both its start date and its end date: January 1 to January 31 is 31 days. The number
    /// of days shown to the user and the <see cref="ManagementPeriod.Duration"/> the calculations use must both agree
    /// with the dates.
    /// </summary>
    [TestClass]
    public class ManagementPeriodDatesTest : UnitTestBase
    {
        #region ManagementPeriod

        [TestMethod]
        public void APeriodFromJanuaryFirstToJanuaryThirtyFirstHasThirtyOneDays()
        {
            var managementPeriod = new ManagementPeriod
            {
                Start = new DateTime(2024, 1, 1),
                End = new DateTime(2024, 1, 31),
            };

            AssertDaysMatchDates(managementPeriod);
            Assert.AreEqual(31, managementPeriod.NumberOfDays);
        }

        [TestMethod]
        public void APeriodThatStartsAndEndsOnTheSameDayHasOneDay()
        {
            var managementPeriod = new ManagementPeriod
            {
                Start = new DateTime(2024, 3, 15),
                End = new DateTime(2024, 3, 15),
            };

            AssertDaysMatchDates(managementPeriod);
            Assert.AreEqual(1, managementPeriod.NumberOfDays);
        }

        [TestMethod]
        public void ChangingTheEndDateUpdatesTheNumberOfDaysAndTheDuration()
        {
            var managementPeriod = BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));

            managementPeriod.End = new DateTime(2024, 2, 10);

            AssertDaysMatchDates(managementPeriod);
            Assert.AreEqual(41, managementPeriod.NumberOfDays);
        }

        [TestMethod]
        public void ChangingTheStartDateUpdatesTheNumberOfDaysAndTheDuration()
        {
            var managementPeriod = BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));

            managementPeriod.Start = new DateTime(2024, 1, 11);

            AssertDaysMatchDates(managementPeriod);
            Assert.AreEqual(21, managementPeriod.NumberOfDays);
        }

        [TestMethod]
        public void AStartDateAfterTheEndDateIsNotValidAndNotAccepted()
        {
            var managementPeriod = BuildPeriod(new DateTime(2024, 3, 1), new DateTime(2024, 3, 31));

            Assert.IsTrue(managementPeriod.IsValidStart(new DateTime(2024, 3, 31)), "a one-day period is valid");
            Assert.IsFalse(managementPeriod.IsValidStart(new DateTime(2024, 5, 1)));

            managementPeriod.Start = new DateTime(2024, 5, 1);

            Assert.AreEqual(new DateTime(2024, 3, 1), managementPeriod.Start);
        }

        [TestMethod]
        public void AnEndDateBeforeTheStartDateIsNotValidAndNotAccepted()
        {
            var managementPeriod = BuildPeriod(new DateTime(2024, 3, 1), new DateTime(2024, 3, 31));

            Assert.IsTrue(managementPeriod.IsValidEnd(new DateTime(2024, 3, 1)), "a one-day period is valid");
            Assert.IsFalse(managementPeriod.IsValidEnd(new DateTime(2024, 2, 1)));

            managementPeriod.End = new DateTime(2024, 2, 1);

            Assert.AreEqual(new DateTime(2024, 3, 31), managementPeriod.End);
        }

        /// <summary>
        /// A listener for the day count can rely on listeners for the dates having already seen the new date: the GUI
        /// copies the dates to the General tab's period when they change, and works out the end weight from that period
        /// when the day count changes.
        /// </summary>
        [DataTestMethod]
        [DataRow(nameof(ManagementPeriod.Start))]
        [DataRow(nameof(ManagementPeriod.End))]
        public void ADateChangeIsRaisedBeforeTheDayCountAndDurationChanges(string dateName)
        {
            var managementPeriod = BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
            var raised = new List<string>();
            managementPeriod.PropertyChanged += (sender, e) => raised.Add(e.PropertyName);

            if (dateName == nameof(ManagementPeriod.Start))
            {
                managementPeriod.Start = new DateTime(2024, 1, 11);
            }
            else
            {
                managementPeriod.End = new DateTime(2024, 2, 10);
            }

            CollectionAssert.AreEqual(new[] { dateName, nameof(ManagementPeriod.NumberOfDays), nameof(ManagementPeriod.Duration) }, raised);
        }

        [TestMethod]
        public void SettingADateToTheSameValueRaisesNothing()
        {
            var managementPeriod = BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
            var raised = new List<string>();
            managementPeriod.PropertyChanged += (sender, e) => raised.Add(e.PropertyName);

            managementPeriod.Start = new DateTime(2024, 1, 1);
            managementPeriod.End = new DateTime(2024, 1, 31);

            Assert.AreEqual(0, raised.Count, string.Join(", ", raised));
        }

        #endregion

        #region AnimalGroup

        /// <summary>
        /// When a period's day count changes, the next period is moved to start the day after the new end date. The next
        /// period's day count and duration have to follow its new dates.
        /// </summary>
        [TestMethod]
        public void MovingTheNextPeriodsStartDateKeepsItsNumberOfDaysMatchingItsDates()
        {
            var animalGroup = new AnimalGroup();
            var first = BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
            var second = BuildPeriod(new DateTime(2024, 2, 1), new DateTime(2024, 2, 29));
            animalGroup.ManagementPeriods.Add(first);
            animalGroup.ManagementPeriods.Add(second);

            first.End = new DateTime(2024, 2, 10);

            Assert.AreEqual(new DateTime(2024, 2, 11), second.Start, "the next period should start the day after the new end date");
            AssertDaysMatchDates(second);
            Assert.AreEqual(19, second.NumberOfDays);
        }

        /// <summary>
        /// Lengthening a period past the end of the next one would leave the next period starting after it ends. It is
        /// moved along instead, keeping its length, so the two do not overlap - an overlap counts the group's animals
        /// twice on those days. The periods after it follow on.
        /// </summary>
        [TestMethod]
        public void LengtheningAPeriodPastTheNextPeriodsEndMovesTheNextPeriodAlong()
        {
            var animalGroup = new AnimalGroup();
            var first = BuildPeriod(new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));
            var second = BuildPeriod(new DateTime(2024, 2, 1), new DateTime(2024, 2, 10));
            var third = BuildPeriod(new DateTime(2024, 2, 11), new DateTime(2024, 2, 20));
            animalGroup.ManagementPeriods.Add(first);
            animalGroup.ManagementPeriods.Add(second);
            animalGroup.ManagementPeriods.Add(third);

            first.End = new DateTime(2024, 2, 15);

            Assert.AreEqual(new DateTime(2024, 2, 16), second.Start);
            Assert.AreEqual(new DateTime(2024, 2, 25), second.End, "the second period should keep its 10 days");
            Assert.AreEqual(new DateTime(2024, 2, 26), third.Start);
            Assert.AreEqual(new DateTime(2024, 3, 6), third.End, "the third period should keep its 10 days");
        }

        #endregion

        #region ManagementPeriodService

        /// <summary>
        /// Every default management period Holos creates must cover exactly the number of days it reports, counting both
        /// its start and end dates, and its duration must be the same number of days.
        /// </summary>
        [TestMethod]
        public void EveryDefaultManagementPeriodSpansExactlyItsNumberOfDays()
        {
            var service = new ManagementPeriodService(_initializationService, new AnimalComponentHelper());
            // (Farm, AnimalGroup, ManagementPeriod, then one or more event handlers - the swine methods take two)
            var leadingParameters = new[] { typeof(Farm), typeof(AnimalGroup), typeof(ManagementPeriod) };
            var methods = typeof(ManagementPeriodService)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(method =>
                {
                    var parameterTypes = method.GetParameters().Select(parameter => parameter.ParameterType).ToList();

                    return method.ReturnType == typeof(void) &&
                           parameterTypes.Count > leadingParameters.Length &&
                           parameterTypes.Take(leadingParameters.Length).SequenceEqual(leadingParameters) &&
                           parameterTypes.Skip(leadingParameters.Length).All(type => type == typeof(PropertyChangedEventHandler));
                })
                .OrderBy(method => method.Name)
                .ToList();

            Assert.AreEqual(47, methods.Count, "the sweep did not find every default management period method");

            var problems = new List<string>();
            foreach (var method in methods)
            {
                var farm = new Farm();
                foreach (var diet in new DietProvider().GetDiets())
                {
                    farm.Diets.Add(diet);
                }

                var animalGroup = new AnimalGroup();

                try
                {
                    var arguments = new List<object> { farm, animalGroup, new ManagementPeriod() };
                    arguments.AddRange(Enumerable.Repeat<object>(null, method.GetParameters().Length - leadingParameters.Length));

                    method.Invoke(service, arguments.ToArray());
                }
                catch (TargetInvocationException e)
                {
                    problems.Add($"{method.Name}: threw {e.InnerException?.GetType().Name}: {e.InnerException?.Message}");
                    continue;
                }

                foreach (var managementPeriod in animalGroup.ManagementPeriods)
                {
                    var expectedEnd = managementPeriod.Start.AddDays(managementPeriod.NumberOfDays - 1);
                    if (managementPeriod.End != expectedEnd || Math.Abs(managementPeriod.Duration.TotalDays - managementPeriod.NumberOfDays) > 0)
                    {
                        problems.Add($"{method.Name} '{managementPeriod.Name}': {managementPeriod.Start:yyyy-MM-dd} to " +
                                     $"{managementPeriod.End:yyyy-MM-dd} reports {managementPeriod.NumberOfDays} days and a duration " +
                                     $"of {managementPeriod.Duration.TotalDays} days; the dates span " +
                                     $"{(managementPeriod.End - managementPeriod.Start).TotalDays + 1} days");
                    }
                }
            }

            Assert.AreEqual(0, problems.Count, Environment.NewLine + string.Join(Environment.NewLine, problems));
        }

        /// <summary>
        /// The cow-calf component is set up to cover a full year (algorithm document): the bull and cow defaults run from
        /// January 1 to December 31 in calendar blocks, each starting the day after the last ends.
        /// </summary>
        [TestMethod]
        public void TheCowCalfBullAndCowDefaultsCoverTheWholeYearWithoutGapsOrOverlaps()
        {
            var service = new ManagementPeriodService(_initializationService, new AnimalComponentHelper());
            var year = DateTime.Now.Year - 1;

            foreach (var configure in new Action<Farm, AnimalGroup>[]
                     {
                         (farm, animalGroup) => service.CowCalfBullGroupManagementPeriod(farm, animalGroup, new ManagementPeriod(), null),
                         (farm, animalGroup) => service.CowCalfCowGroupManagementPeriod(farm, animalGroup, new ManagementPeriod(), null),
                     })
            {
                var farm = new Farm();
                foreach (var diet in new DietProvider().GetDiets())
                {
                    farm.Diets.Add(diet);
                }

                var group = new AnimalGroup();
                configure(farm, group);

                var periods = group.ManagementPeriods.OrderBy(x => x.Start).ToList();
                Assert.AreEqual(new DateTime(year, 1, 1), periods.First().Start);
                Assert.AreEqual(new DateTime(year, 12, 31), periods.Last().End);
                for (var i = 1; i < periods.Count; i++)
                {
                    Assert.AreEqual(periods[i - 1].End.AddDays(1), periods[i].Start, $"{periods[i].Name} should start the day after {periods[i - 1].Name} ends");
                }

                Assert.AreEqual(DateTime.IsLeapYear(year) ? 366 : 365, periods.Sum(x => x.NumberOfDays));
            }
        }

        /// <summary>
        /// The default finishing period follows on from the default backgrounding period, for steers and heifers alike.
        /// </summary>
        [TestMethod]
        public void TheDefaultFinishingPeriodStartsTheDayAfterTheDefaultBackgroundingPeriodEnds()
        {
            var service = new ManagementPeriodService(_initializationService, new AnimalComponentHelper());
            var pairs = new[]
            {
                new Tuple<Action<Farm, AnimalGroup>, Action<Farm, AnimalGroup>>(
                    (farm, animalGroup) => service.BackgrounderSteerGroupManagementPeriod(farm, animalGroup, new ManagementPeriod(), null),
                    (farm, animalGroup) => service.FinishingSteerGroupManagementPeriod(farm, animalGroup, new ManagementPeriod(), null)),
                new Tuple<Action<Farm, AnimalGroup>, Action<Farm, AnimalGroup>>(
                    (farm, animalGroup) => service.BackgrounderHeifersGroupManagementPeriod(farm, animalGroup, new ManagementPeriod(), null),
                    (farm, animalGroup) => service.FinishingHeiferGroupManagementPeriod(farm, animalGroup, new ManagementPeriod(), null)),
            };

            foreach (var pair in pairs)
            {
                var farm = new Farm();
                foreach (var diet in new DietProvider().GetDiets())
                {
                    farm.Diets.Add(diet);
                }

                var backgrounders = new AnimalGroup();
                var finishers = new AnimalGroup();
                pair.Item1(farm, backgrounders);
                pair.Item2(farm, finishers);

                Assert.AreEqual(backgrounders.ManagementPeriods.Single().End.AddDays(1), finishers.ManagementPeriods.Single().Start);
                Assert.AreEqual(109, backgrounders.ManagementPeriods.Single().NumberOfDays);
                Assert.AreEqual(169, finishers.ManagementPeriods.Single().NumberOfDays);
            }
        }

        /// <summary>
        /// Four defaults whose calculated length disagreed with the dates and day count the user saw. Each is pinned to
        /// the length it is meant to have; the sweep above only checks that a default agrees with itself.
        /// </summary>
        [DataTestMethod]
        [DataRow(nameof(ManagementPeriodService.DairyCalvesGroupManagementPeriod), 0, -1, 1, 1, 90, DisplayName = "Dairy milk-fed calves: 3 months")]
        [DataRow(nameof(ManagementPeriodService.FarrowToFinishBoarsManagementPeriod), 0, 0, 1, 1, 365, DisplayName = "Farrow-to-finish boars: a year")]
        [DataRow(nameof(ManagementPeriodService.FarrowToFinishPigletsManagementPeriod), 0, 0, 1, 1, 21, DisplayName = "Farrow-to-finish suckling piglets: 21 days")]
        [DataRow(nameof(ManagementPeriodService.FarrowToFinishHogsManagementPeriod), 1, 0, 1, 27, 17, DisplayName = "Farrow-to-finish hogs stage #2: 17 days")]
        public void TheDefaultPeriodHasTheIntendedLength(string methodName, int periodIndex, int yearsFromNow, int startMonth, int startDay, int numberOfDays)
        {
            var managementPeriods = BuildDefaultManagementPeriods(methodName);
            var managementPeriod = managementPeriods.ElementAt(periodIndex);

            Assert.AreEqual(new DateTime(DateTime.Now.Year + yearsFromNow, startMonth, startDay), managementPeriod.Start, "start date");
            Assert.AreEqual(numberOfDays, managementPeriod.NumberOfDays, "number of days");
            Assert.AreEqual(TimeSpan.FromDays(numberOfDays), managementPeriod.Duration, "duration");
            Assert.AreEqual(managementPeriod.Start.AddDays(numberOfDays - 1), managementPeriod.End, "end date");

            var next = managementPeriods.ElementAtOrDefault(periodIndex + 1);
            if (next != null)
            {
                Assert.AreEqual(managementPeriod.End.AddDays(1), next.Start, "the next period should start the day after this one ends");
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// The periods one of <see cref="ManagementPeriodService"/>'s default methods gives a new group.
        /// </summary>
        private IList<ManagementPeriod> BuildDefaultManagementPeriods(string methodName)
        {
            var service = new ManagementPeriodService(_initializationService, new AnimalComponentHelper());
            var method = typeof(ManagementPeriodService).GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(method, methodName);

            var farm = new Farm();
            foreach (var diet in new DietProvider().GetDiets())
            {
                farm.Diets.Add(diet);
            }

            var animalGroup = new AnimalGroup();
            var arguments = new List<object> { farm, animalGroup, new ManagementPeriod() };
            arguments.AddRange(Enumerable.Repeat<object>(null, method.GetParameters().Length - arguments.Count));
            method.Invoke(service, arguments.ToArray());

            return animalGroup.ManagementPeriods.ToList();
        }

        private static ManagementPeriod BuildPeriod(DateTime start, DateTime end)
        {
            return new ManagementPeriod
            {
                Start = start,
                End = end,
            };
        }

        private static void AssertDaysMatchDates(ManagementPeriod managementPeriod)
        {
            var daysSpanned = (managementPeriod.End - managementPeriod.Start).TotalDays + 1;

            Assert.AreEqual(daysSpanned, managementPeriod.NumberOfDays, "the number of days does not match the dates");
            Assert.AreEqual(daysSpanned, managementPeriod.Duration.TotalDays, "the duration does not match the dates");
        }

        #endregion
    }
}
