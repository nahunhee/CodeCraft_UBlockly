using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Carries a typed result between RunSession expressions, block handlers and shared variables.
    /// </summary>
    public class BlockValue
    {
        public object Raw { get; }

        public BlockValue(object value)
        {
            Raw = value;
        }

        public static BlockValue Number(double n)
        {
            if (double.IsNaN(n) || double.IsInfinity(n))
                throw new InvalidOperationException("Number must be finite");
            return new BlockValue(n);
        }

        public double Num => Raw is double n ? n : throw new InvalidOperationException("Expected a Number");
        public bool Bool => Raw is bool b ? b : throw new InvalidOperationException("Expected a Boolean");
        public List<BlockValue> List => Raw as List<BlockValue> ?? throw new InvalidOperationException("Expected a List");
        public override string ToString() => Raw is List<BlockValue> l ? "[" + string.Join(", ", l.Select(x => x.ToString())) + "]" : Raw is bool b ? b ? "true" : "false" : Raw is double n ? n.ToString("G", CultureInfo.InvariantCulture) : Raw?.ToString() ?? "none";
        public static BlockValue Literal(string text, string check = "Any")
        {
            if (check == "String")
                return new BlockValue(text);
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n))
                return Number(n);
            if (bool.TryParse(text, out var b))
                return new BlockValue(b);
            if (check == "Number" || check == "Boolean")
                throw new InvalidOperationException("Expected " + check + ": " + text);
            return new BlockValue(text);
        }
    }
}
