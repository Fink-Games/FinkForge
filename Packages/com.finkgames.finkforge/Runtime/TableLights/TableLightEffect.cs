namespace FinkForge
{
    /// <summary>Describes a custom table-light effect requested by a game.</summary>
    /// <remarks>
    /// Optional values remain null when they are not specified. This is a public
    /// model, not the JSON payload; the light service will build the request.
    /// </remarks>
    public sealed class TableLightEffect
    {
        /// <summary>The effect type from the table's supported effects.</summary>
        public TableLightEffectType Effect { get; set; }

        /// <summary>Optional one to three colors in #RRGGBB format.</summary>
        public string[] Colors { get; set; }

        /// <summary>Optional speed from 0.25 to 5; the table defaults to 1.</summary>
        public float? Speed { get; set; }

        /// <summary>Optional duration from 200 to 10000 ms; the table defaults to 2000 ms.</summary>
        public int? DurationMs { get; set; }

        /// <summary>Optional target seat from 0 to 3.</summary>
        public int? Seat { get; set; }

        /// <summary>Optional target seats; do not specify this together with Seat.</summary>
        public int[] Seats { get; set; }

        public TableLightEffect(TableLightEffectType effect)
        {
            Effect = effect;
        }
    }
}
