/*
 * QUANTCONNECT.COM - Democratizing Finance, Empowering Individuals.
 * Lean Algorithmic Trading Engine v2.0. Copyright 2014 QuantConnect Corporation.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 *
*/

using System;
using System.Collections.Generic;
using NUnit.Framework;
using QuantConnect.Data;
using QuantConnect.Data.Market;
using QuantConnect.Lean.Engine.DataFeeds.Enumerators;
using QuantConnect.Securities;

namespace QuantConnect.Tests.Engine.DataFeeds.Enumerators
{
    [TestFixture]
    public class SubscriptionFilterEnumeratorTests
    {
        [Test]
        public void DoesNotEmitCustomDataWhenEndTimeIsAfterSubscriptionEnd()
        {
            var symbol = Symbol.CreateBase(typeof(CustomDataWithPublicationTime), Symbols.SPY, Market.USA);
            var config = new SubscriptionDataConfig(typeof(CustomDataWithPublicationTime),
                symbol,
                Resolution.Daily,
                TimeZones.NewYork,
                TimeZones.NewYork,
                false,
                false,
                false,
                isCustom: true);
            var security = new Security(
                SecurityExchangeHours.AlwaysOpen(TimeZones.NewYork),
                config,
                new Cash(Currencies.USD, 0, 1m),
                SymbolProperties.GetDefault(Currencies.USD),
                ErrorCurrencyConverter.Instance,
                RegisteredSecurityDataTypesProvider.Null,
                new SecurityCache());

            var end = new DateTime(2024, 3, 5, 23, 59, 59);
            var points = new List<BaseData>
            {
                new CustomDataWithPublicationTime
                {
                    Time = new DateTime(2024, 1, 11, 8, 30, 0),
                    EndTime = new DateTime(2024, 2, 13, 8, 30, 0),
                    DataType = MarketDataType.Auxiliary,
                    Symbol = symbol
                },
                new CustomDataWithPublicationTime
                {
                    Time = new DateTime(2024, 3, 5, 8, 30, 0),
                    EndTime = new DateTime(2024, 3, 12, 8, 30, 0),
                    DataType = MarketDataType.Auxiliary,
                    Symbol = symbol
                }
            };

            using var inner = points.GetEnumerator();
            using var filter = new SubscriptionFilterEnumerator(inner, security, end, false, false, security.Exchange.Hours);

            var emittedEndTimes = new List<DateTime>();
            while (filter.MoveNext())
            {
                emittedEndTimes.Add(filter.Current.EndTime);
            }

            Assert.That(emittedEndTimes, Has.All.LessThanOrEqualTo(end), string.Join(", ", emittedEndTimes));
            Assert.AreEqual(1, emittedEndTimes.Count, string.Join(", ", emittedEndTimes));
            Assert.AreEqual(new DateTime(2024, 2, 13, 8, 30, 0), emittedEndTimes[0]);
        }

        private class CustomDataWithPublicationTime : BaseData
        {
            private DateTime _endTime;

            public override DateTime EndTime
            {
                get => _endTime;
                set => _endTime = value;
            }
        }
    }
}