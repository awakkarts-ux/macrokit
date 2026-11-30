using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MacroKit
{
    internal sealed class GatherStatistics
    {
        internal const string DefaultSuccess = "Сбор прошел успешно";
        const string UnknownResource = "Ресурс не определён";
        static readonly Regex Start = new Regex(@"^Вы собираете:\s*(.+?)\.?$", RegexOptions.CultureInvariant);
        static readonly Regex Experience = new Regex(@"^Вы получили\s+([0-9][0-9 \u00a0]*)\s+ед\. опыта\.$", RegexOptions.CultureInvariant);

        readonly string _success;
        readonly Dictionary<string, int> _resources = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        string _resource;
        string _second;
        long _unmatchedExperience;
        bool _matchedSuccess;
        int _count;
        long _xp;

        public GatherStatistics(string success)
        {
            _success = success;
        }

        public void Add(string line)
        {
            if (line.Length < 22 || line.Substring(19, 3) != " : ") return;
            string second = line.Substring(0, 19);
            string message = line.Substring(22).Trim();
            if (second != _second)
            {
                _second = second;
                _unmatchedExperience = 0;
                _matchedSuccess = false;
            }

            var start = Start.Match(message);
            if (start.Success)
            {
                _resource = start.Groups[1].Value;
                return;
            }

            var experience = Experience.Match(message);
            if (experience.Success)
            {
                long amount;
                if (long.TryParse(experience.Groups[1].Value.Replace(" ", "").Replace("\u00a0", ""),
                    NumberStyles.None, CultureInfo.InvariantCulture, out amount))
                {
                    if (_matchedSuccess) _xp += amount;
                    else _unmatchedExperience += amount;
                }
                return;
            }

            if (message.IndexOf(_success, StringComparison.OrdinalIgnoreCase) < 0) return;
            string resource = _resource ?? UnknownResource;
            int count;
            _resources.TryGetValue(resource, out count);
            _resources[resource] = count + 1;
            _count++;
            _xp += _unmatchedExperience;
            _unmatchedExperience = 0;
            _matchedSuccess = true;
            _resource = null;
        }

        public KeyValuePair<string, int>[] Snapshot(out int count, out long xp)
        {
            count = _count;
            xp = _xp;
            var snapshot = new KeyValuePair<string, int>[_resources.Count];
            ((ICollection<KeyValuePair<string, int>>)_resources).CopyTo(snapshot, 0);
            return snapshot;
        }
    }
}
