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
*/

using QuantConnect.Data;
using QuantConnect.Indicators;

namespace QuantConnect.Algorithm.CSharp
{
    /// <summary>
    /// Learning example: a fast/slow simple moving average cross on daily SPY bars.
    /// Goes long (100% of equity) when the fast SMA is above the slow SMA and
    /// liquidates when it crosses back below. One position at a time.
    /// </summary>
    /// <meta name="tag" content="indicators" />
    /// <meta name="tag" content="moving average cross" />
    /// <meta name="tag" content="strategy example" />
    public class SmaCrossLearningAlgorithm : QCAlgorithm
    {
        private readonly Symbol _symbol = QuantConnect.Symbol.Create("SPY", SecurityType.Equity, Market.USA);
        private SimpleMovingAverage _fast;
        private SimpleMovingAverage _slow;

        /// <summary>
        /// Set the date range, cash, the SPY daily subscription and the two indicators.
        /// </summary>
        public override void Initialize()
        {
            // Bundled SPY daily data covers 1998-01-02 to 2021-03-31
            SetStartDate(2016, 01, 01);
            SetEndDate(2020, 12, 31);
            SetCash(100000);

            // Daily bars: one OnData call per trading day per bar
            AddEquity(_symbol.Value, Resolution.Daily);

            // The engine updates these indicators for us; we never call Update() ourselves
            _fast = SMA(_symbol, 20, Resolution.Daily);
            _slow = SMA(_symbol, 60, Resolution.Daily);
        }

        /// <summary>
        /// OnData is called once per time slice with the new data.
        /// </summary>
        public override void OnData(Slice slice)
        {
            // Warm-up: the slow SMA only produces a value after 60 daily bars.
            // Until then both indicators are not ready and we take no action.
            if (!_slow.IsReady || !_fast.IsReady)
            {
                return;
            }

            // Guard: this slice may not contain a bar for our symbol
            if (!slice.ContainsKey(_symbol))
            {
                return;
            }

            var invested = Portfolio[_symbol].Invested;

            // Enter only when flat, so repeated bars while the fast SMA stays above
            // the slow SMA do not submit duplicate orders
            if (!invested && _fast > _slow)
            {
                SetHoldings(_symbol, 1m);
            }
            // Exit only when holding, for the same reason
            else if (invested && _fast < _slow)
            {
                Liquidate(_symbol);
            }
        }
    }
}
