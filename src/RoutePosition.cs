using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MacroKit
{
    internal sealed class RoutePosition
    {
        static readonly Regex Link = new Regex(
            @"\[pos:(?<name>[^;\]\r\n]+);\s*(?<map>\d+)\s+(?<x>[-+]?\d+(?:\.\d+)?)\s+(?<y>[-+]?\d+(?:\.\d+)?)\s+(?<z>[-+]?\d+(?:\.\d+)?)\s+(?<flag>\d+)\s*\]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public string Code;
        public string Map;
        public string Name;
        public double X;
        public double Y;

        public static List<RoutePosition> Parse(string text)
        {
            var result = new List<RoutePosition>();
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in Link.Matches(text ?? ""))
            {
                double x, y;
                if (!double.TryParse(match.Groups["x"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                    !double.TryParse(match.Groups["y"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                    double.IsInfinity(x) || double.IsInfinity(y) || Math.Abs(x) > 10000000 || Math.Abs(y) > 10000000 ||
                    !unique.Add(match.Value)) continue;
                result.Add(new RoutePosition
                {
                    Code = match.Value, Map = match.Groups["map"].Value, Name = match.Groups["name"].Value.Trim(),
                    X = x, Y = y
                });
            }
            return result;
        }

        public override string ToString()
        {
            return Name + "  ·  " + X.ToString("0.##", CultureInfo.InvariantCulture) +
                ", " + Y.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
