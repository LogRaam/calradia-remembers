// Code written by Gabriel Mailhot, 12/12/2026.
// Player report (CamelThumb, Discord 11/12/2026): "when mentioning to Lords who ask me what Im doing in a town that has a
// port, example: Legata [Lageta], the NPC's respond like im crazy and there is no real water or ports anywhere near their
// city". War Sails gave Lageta a port (NavalDLC settlements.xml adds port_posX/port_posY; the base game's has none), but
// the prompt called every town "town" and its encyclopedia text says nothing of the sea, so the model fell back on the
// Calradia it learned, from before War Sails. The engine says which places have a port (Settlement.HasPort, 28 towns and
// 15 castles in 1.5.7); this words it.

namespace CalradiaRemembers.Logic
{
    /// <summary>What kind of place a settlement is, as the engine knows it.</summary>
    public sealed class SettlementKindFacts
    {
        /// <summary>A town. False for a castle, a village or anything else.</summary>
        public bool IsTown { get; init; }

        /// <summary>A castle.</summary>
        public bool IsCastle { get; init; }

        /// <summary>A village.</summary>
        public bool IsVillage { get; init; }

        /// <summary>The place has a port (War Sails). False without the DLC: no place has one then.</summary>
        public bool HasPort { get; init; }
    }

    /// <summary>The words a character uses for the kind of place a settlement is, port included.</summary>
    public static class SettlementKindWording
    {
        /// <summary>
        ///   "port town", "town", "castle with a harbour", "castle", "village", or "holding" for anything else. A village
        ///   never reads as a port: the engine gives villages none.
        /// </summary>
        public static string Of(SettlementKindFacts f)
        {
            if (f == null) return "holding";
            if (f.IsTown) return f.HasPort ? "port town" : "town";
            if (f.IsCastle) return f.HasPort ? "castle with a harbour" : "castle";

            return f.IsVillage ? "village" : "holding";
        }
    }
}
