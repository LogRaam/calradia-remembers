// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: the observations (`+I look around, is there a weapon I could use?+`, Gabriel 06/12/2026) need a scene that holds
// still. Gabriel: "la scene, elle pourrait en fait etre composee d'avance comme on le fait avec un Tale. Comme ca les
// objets seraient determines a l'ouverture de la conversation, base sur le contexte du jeu", and fixed for the whole
// conversation so it sits in the cached part of the prompt ("tout envoye ne coute pas cher si on pense au CACHE"). The
// mod declares what is possible before the model speaks: the GAME draws what the place holds, from a closed catalogue
// by the kind of place, the ground and the season, and the model only describes it. "Nothing useful" must come out
// often, or every search turns up a weapon. An object found does not count in a kill or escape attempt (Gabriel
// 06/12/2026): the sheet is story and continuity, never a modifier.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.AuthoredQuests;

#endregion

namespace CalradiaRemembers.Logic.Perception
{
   /// <summary>The kind of place a conversation happens in, as far as what it can hold.</summary>
   public enum ScenePlace
   {
      /// <summary>Not known: only what any place holds.</summary>
      Unknown,

      /// <summary>Out on the road or in the wild, on the campaign map.</summary>
      OpenCountry,

      /// <summary>A village, its lanes and yards.</summary>
      Village,

      /// <summary>A town's streets and square.</summary>
      TownStreet,

      /// <summary>A tavern's common room.</summary>
      Tavern,

      /// <summary>A lord's hall, in a castle or a town keep.</summary>
      LordsHall,

      /// <summary>A dungeon or a cell.</summary>
      Dungeon,

      /// <summary>A bandit camp or hideout.</summary>
      BanditCamp,

      /// <summary>A party's or an army's camp in the field.</summary>
      ArmyCamp
   }

   /// <summary>What an object of the sheet is good for.</summary>
   public enum SceneObjectKind
   {
      /// <summary>Something that could hurt in a pinch (a rock, a poker).</summary>
      ImprovisedWeapon,

      /// <summary>A real weapon.</summary>
      Weapon,

      /// <summary>Something that could be used (a rope's end, a key on a nail).</summary>
      Tool,

      /// <summary>A way out, open or not.</summary>
      WayOut,

      /// <summary>Somewhere to hide or to put between oneself and others.</summary>
      Cover,

      /// <summary>A danger in the place (a fire pit, a drop).</summary>
      Hazard,

      /// <summary>What simply furnishes the place.</summary>
      Fixture
   }

   /// <summary>How far an object of the sheet is from the player.</summary>
   public enum SceneDistance
   {
      /// <summary>Within reach.</summary>
      AtHand,

      /// <summary>A few paces away.</summary>
      AFewPaces,

      /// <summary>Across the place.</summary>
      AcrossThePlace
   }

   /// <summary>One entry of the closed catalogue a sheet is drawn from.</summary>
   public sealed class SceneObjectSpec
   {
      /// <summary>A stable key, for logs and tests.</summary>
      public string Key { get; init; }

      /// <summary>The words the model dresses ("a dagger stuck in a tree trunk").</summary>
      public string Words { get; init; }

      /// <summary>What it is good for.</summary>
      public SceneObjectKind Kind { get; init; }

      /// <summary>True when it takes a keen eye to notice (half under straw, behind a barrel).</summary>
      public bool Hidden { get; init; }

      /// <summary>The places it can be found in; empty means any place.</summary>
      public ScenePlace[] Places { get; init; } = new ScenePlace[0];

      /// <summary>True when it only exists out of doors (a loose rock, a fallen branch).</summary>
      public bool OutdoorsOnly { get; init; }

      /// <summary>The season it needs ("winter"), or null for any season.</summary>
      public string Season { get; init; }
   }

   /// <summary>One object the game drew for this scene.</summary>
   public sealed class SceneSheetEntry
   {
      /// <summary>The catalogue entry.</summary>
      public SceneObjectSpec Spec { get; init; }

      /// <summary>How far it is from the player.</summary>
      public SceneDistance Distance { get; init; }
   }

   /// <summary>What the game knows when it draws a scene's sheet.</summary>
   public sealed class SceneSheetFacts
   {
      /// <summary>The kind of place.</summary>
      public ScenePlace Place { get; init; }

      /// <summary>The ground, the season and the hour, when known (the same facts a tale's narrator gets).</summary>
      public SceneSurroundingsFacts Surroundings { get; init; }
   }

   /// <summary>The objects a scene holds, fixed for the whole conversation.</summary>
   public sealed class SceneSheet
   {
      /// <summary>The kind of place it was drawn for.</summary>
      public ScenePlace Place { get; init; }

      /// <summary>The objects, in the order drawn.</summary>
      public IReadOnlyList<SceneSheetEntry> Entries { get; init; } = new List<SceneSheetEntry>();
   }

   /// <summary>Draws a scene's sheet from the closed catalogue, with the game's dice. Pure.</summary>
   public static class SceneSheetPolicy
   {
      /// <summary>TUNE: the chance, in percent, that the place holds a REAL weapon where one can be at all.</summary>
      public const int WeaponChancePercent = 20;

      /// <summary>TUNE: the chance, in percent, that the place holds something that could serve as a weapon.</summary>
      public const int ImprovisedWeaponChancePercent = 45;

      /// <summary>TUNE: how many more objects (tools, cover, dangers, furnishings) the place holds beyond the above.</summary>
      public const int OtherObjects = 3;

      private static readonly ScenePlace[] Indoors = {ScenePlace.Tavern, ScenePlace.LordsHall, ScenePlace.Dungeon};

      private static readonly ScenePlace[] Settled = {ScenePlace.Village, ScenePlace.TownStreet};

      private static readonly ScenePlace[] Camps = {ScenePlace.BanditCamp, ScenePlace.ArmyCamp};

      /// <summary>The closed catalogue: nothing outside it can be drawn.</summary>
      public static readonly IReadOnlyList<SceneObjectSpec> Catalogue = new List<SceneObjectSpec> {
         // Improvised weapons.
         new() {Key = "loose_rock", Words = "a loose rock the size of an apple", Kind = SceneObjectKind.ImprovisedWeapon, OutdoorsOnly = true},
         new() {Key = "fallen_branch", Words = "a fallen branch, thick as a wrist", Kind = SceneObjectKind.ImprovisedWeapon, OutdoorsOnly = true,
                Places = new[] {ScenePlace.OpenCountry, ScenePlace.BanditCamp, ScenePlace.ArmyCamp, ScenePlace.Village}},
         new() {Key = "fire_poker", Words = "an iron poker leaning by the hearth", Kind = SceneObjectKind.ImprovisedWeapon,
                Places = new[] {ScenePlace.Tavern, ScenePlace.LordsHall}},
         new() {Key = "clay_jug", Words = "a heavy clay jug", Kind = SceneObjectKind.ImprovisedWeapon,
                Places = new[] {ScenePlace.Tavern, ScenePlace.LordsHall, ScenePlace.BanditCamp, ScenePlace.ArmyCamp}},
         new() {Key = "broken_bottle", Words = "a broken bottle neck in the straw", Kind = SceneObjectKind.ImprovisedWeapon, Hidden = true,
                Places = new[] {ScenePlace.Tavern, ScenePlace.BanditCamp, ScenePlace.Dungeon}},
         new() {Key = "loose_brick", Words = "a brick worked loose from the wall", Kind = SceneObjectKind.ImprovisedWeapon, Hidden = true,
                Places = new[] {ScenePlace.Dungeon, ScenePlace.TownStreet}},
         new() {Key = "tent_stake", Words = "a wooden tent stake, half pulled out", Kind = SceneObjectKind.ImprovisedWeapon, Places = Camps},
         new() {Key = "pitchfork", Words = "a pitchfork against a cart", Kind = SceneObjectKind.ImprovisedWeapon, Places = new[] {ScenePlace.Village}},
         new() {Key = "icicle", Words = "a long icicle hanging from the eaves", Kind = SceneObjectKind.ImprovisedWeapon, Season = "winter",
                Places = Settled},

         // Real weapons: only where arms are kept or carried.
         new() {Key = "dagger_in_tree", Words = "a dagger stuck in a tree trunk", Kind = SceneObjectKind.Weapon, OutdoorsOnly = true,
                Places = new[] {ScenePlace.BanditCamp, ScenePlace.OpenCountry}},
         new() {Key = "weapon_rack", Words = "a rack of spears and shields", Kind = SceneObjectKind.Weapon, Places = new[] {ScenePlace.ArmyCamp, ScenePlace.LordsHall}},
         new() {Key = "sword_on_wall", Words = "an old sword hung on the wall above the hearth", Kind = SceneObjectKind.Weapon,
                Places = new[] {ScenePlace.LordsHall, ScenePlace.Tavern}},
         new() {Key = "unattended_axe", Words = "a woodcutter's axe left in a stump", Kind = SceneObjectKind.Weapon, OutdoorsOnly = true,
                Places = new[] {ScenePlace.Village, ScenePlace.BanditCamp, ScenePlace.ArmyCamp}},
         new() {Key = "guard_knife", Words = "a knife at a guard's belt, his back turned", Kind = SceneObjectKind.Weapon, Hidden = true,
                Places = new[] {ScenePlace.Dungeon, ScenePlace.BanditCamp}},

         // Tools.
         new() {Key = "rope_coil", Words = "a coil of rope", Kind = SceneObjectKind.Tool, Places = new[] {ScenePlace.BanditCamp, ScenePlace.ArmyCamp, ScenePlace.Village}},
         new() {Key = "key_on_nail", Words = "a ring of keys on a nail by the door", Kind = SceneObjectKind.Tool, Hidden = true,
                Places = new[] {ScenePlace.Dungeon, ScenePlace.Tavern}},
         new() {Key = "lantern", Words = "a lit lantern", Kind = SceneObjectKind.Tool},
         new() {Key = "water_skin", Words = "a water skin hanging from a peg", Kind = SceneObjectKind.Tool, Places = Camps},
         new() {Key = "horses_tethered", Words = "horses tethered at a rail", Kind = SceneObjectKind.Tool,
                Places = new[] {ScenePlace.TownStreet, ScenePlace.Village, ScenePlace.ArmyCamp, ScenePlace.BanditCamp, ScenePlace.OpenCountry}},

         // Ways out.
         new() {Key = "open_door", Words = "a door left ajar", Kind = SceneObjectKind.WayOut, Places = Indoors},
         new() {Key = "barred_window", Words = "a small barred window high in the wall", Kind = SceneObjectKind.WayOut,
                Places = new[] {ScenePlace.Dungeon, ScenePlace.LordsHall}},
         new() {Key = "back_door", Words = "a back door to the kitchens", Kind = SceneObjectKind.WayOut, Hidden = true,
                Places = new[] {ScenePlace.Tavern, ScenePlace.LordsHall}},
         new() {Key = "treeline", Words = "the treeline, thirty paces off", Kind = SceneObjectKind.WayOut, OutdoorsOnly = true,
                Places = new[] {ScenePlace.OpenCountry, ScenePlace.BanditCamp, ScenePlace.ArmyCamp}},
         new() {Key = "side_alley", Words = "a narrow alley between two houses", Kind = SceneObjectKind.WayOut, Places = Settled},
         new() {Key = "unwatched_gap", Words = "a gap in the palisade where no one stands watch", Kind = SceneObjectKind.WayOut, Hidden = true,
                Places = Camps},

         // Cover.
         new() {Key = "stacked_barrels", Words = "barrels stacked against a wall", Kind = SceneObjectKind.Cover},
         new() {Key = "heavy_table", Words = "a long, heavy table", Kind = SceneObjectKind.Cover, Places = new[] {ScenePlace.Tavern, ScenePlace.LordsHall}},
         new() {Key = "supply_cart", Words = "a covered supply cart", Kind = SceneObjectKind.Cover,
                Places = new[] {ScenePlace.ArmyCamp, ScenePlace.Village, ScenePlace.TownStreet, ScenePlace.OpenCountry}},
         new() {Key = "thicket", Words = "a dense thicket", Kind = SceneObjectKind.Cover, OutdoorsOnly = true,
                Places = new[] {ScenePlace.OpenCountry, ScenePlace.BanditCamp}},

         // Dangers.
         new() {Key = "fire_pit", Words = "a fire pit, still burning", Kind = SceneObjectKind.Hazard, Places = Camps},
         new() {Key = "hearth_fire", Words = "a roaring hearth", Kind = SceneObjectKind.Hazard, Places = new[] {ScenePlace.Tavern, ScenePlace.LordsHall}},
         new() {Key = "steep_drop", Words = "a steep drop behind a low wall", Kind = SceneObjectKind.Hazard, OutdoorsOnly = true,
                Places = new[] {ScenePlace.OpenCountry, ScenePlace.BanditCamp}},
         new() {Key = "chained_dog", Words = "a chained dog that watches every move", Kind = SceneObjectKind.Hazard,
                Places = new[] {ScenePlace.BanditCamp, ScenePlace.Village, ScenePlace.Dungeon}},
         new() {Key = "ice_underfoot", Words = "ice slick underfoot", Kind = SceneObjectKind.Hazard, Season = "winter", OutdoorsOnly = true},

         // Furnishings.
         new() {Key = "straw_pile", Words = "a pile of old straw", Kind = SceneObjectKind.Fixture, Places = new[] {ScenePlace.Dungeon, ScenePlace.Village, ScenePlace.BanditCamp}},
         new() {Key = "tapestry", Words = "a faded tapestry of a hunt", Kind = SceneObjectKind.Fixture, Places = new[] {ScenePlace.LordsHall}},
         new() {Key = "notice_board", Words = "a notice board thick with nailed bills", Kind = SceneObjectKind.Fixture, Places = new[] {ScenePlace.TownStreet, ScenePlace.Tavern}},
         new() {Key = "well", Words = "a stone well", Kind = SceneObjectKind.Fixture, Places = Settled},
         new() {Key = "standard", Words = "a war banner planted in the ground", Kind = SceneObjectKind.Fixture, Places = new[] {ScenePlace.ArmyCamp}},
         new() {Key = "bench", Words = "a rough wooden bench", Kind = SceneObjectKind.Fixture}
      };

      /// <summary>True when the place is out of doors (an unknown place counts as neither, so it draws neither kind).</summary>
      public static bool IsOutdoors(ScenePlace place)
         => place is ScenePlace.OpenCountry or ScenePlace.Village or ScenePlace.TownStreet or ScenePlace.BanditCamp or ScenePlace.ArmyCamp;

      /// <summary>The catalogue entries this place, ground and season can hold.</summary>
      public static IReadOnlyList<SceneObjectSpec> Candidates(SceneSheetFacts facts)
      {
         ScenePlace place = facts?.Place ?? ScenePlace.Unknown;
         string season = facts?.Surroundings?.Season?.Trim().ToLowerInvariant();

         return Catalogue.Where(s =>
                               (s.Places.Length == 0 || s.Places.Contains(place))
                               && (!s.OutdoorsOnly || IsOutdoors(place))
                               && (s.Season == null || s.Season == season))
                         .ToList();
      }

      /// <summary>
      ///   Draws the sheet: a way out and something to stand behind when the place has them; a real weapon only on a
      ///   <see cref="WeaponChancePercent" /> roll, something that could serve as one only on an
      ///   <see cref="ImprovisedWeaponChancePercent" /> roll; then <see cref="OtherObjects" /> more, never twice the same.
      ///   Each object gets a distance. So "nothing useful" is the common answer to a search for a weapon.
      /// </summary>
      public static SceneSheet Draw(SceneSheetFacts facts, IRandomSource rng)
      {
         IReadOnlyList<SceneObjectSpec> candidates = Candidates(facts);
         var taken = new List<SceneObjectSpec>();

         void TakeOne(System.Func<SceneObjectSpec, bool> which)
         {
            List<SceneObjectSpec> pool = candidates.Where(s => which(s) && !taken.Contains(s)).ToList();
            if (pool.Count > 0) taken.Add(pool[Pick(rng, pool.Count)]);
         }

         TakeOne(s => s.Kind == SceneObjectKind.WayOut);
         TakeOne(s => s.Kind == SceneObjectKind.Cover);
         if (Roll(rng) < WeaponChancePercent) TakeOne(s => s.Kind == SceneObjectKind.Weapon);
         if (Roll(rng) < ImprovisedWeaponChancePercent) TakeOne(s => s.Kind == SceneObjectKind.ImprovisedWeapon);
         for (int i = 0; i < OtherObjects; i++)
            TakeOne(s => s.Kind is SceneObjectKind.Tool or SceneObjectKind.Hazard or SceneObjectKind.Fixture);

         return new SceneSheet {
            Place = facts?.Place ?? ScenePlace.Unknown,
            Entries = taken.Select(s => new SceneSheetEntry {Spec = s, Distance = (SceneDistance)Pick(rng, 3)}).ToList()
         };
      }

      #region private

      private static int Roll(IRandomSource rng) => Pick(rng, 100);

      // A stub may answer out of range; the draw must never index out of its pool.
      private static int Pick(IRandomSource rng, int count)
      {
         int v = rng.Next(count);

         return v < 0 ? 0 : v >= count ? count - 1 : v;
      }

      #endregion
   }
   /// <summary>The scene's objects as a prompt block: fixed for the conversation, so it belongs in the cached prefix. Pure.</summary>
   public static class SceneSheetText
   {
      /// <summary>The words for a distance.</summary>
      public static string DistanceWords(SceneDistance distance)
         => distance switch {
            SceneDistance.AtHand => "within reach",
            SceneDistance.AFewPaces => "a few paces away",
            _ => "across the place"
         };

      /// <summary>
      ///   The block, or null for an empty sheet. It says the list is closed (nothing else useful is there) and the same
      ///   for everyone, so an NPC never denies the dagger the player saw, nor produces another.
      /// </summary>
      public static string Compose(SceneSheet sheet)
      {
         if (sheet?.Entries == null || sheet.Entries.Count == 0) return null;

         var lines = new List<string> {
            "WHAT THIS PLACE HOLDS (decided by the game when the scene opened, the same for everyone in it, and it does not change"
            + " unless someone moves or takes a thing): these objects, and nothing else of use."
         };
         foreach (SceneSheetEntry e in sheet.Entries)
            lines.Add("- " + e.Spec.Words + ", " + DistanceWords(e.Distance) + (e.Spec.Hidden ? " (easy to miss)" : ""));
         lines.Add("Bring one up only when someone looks for it, reaches for it or uses it; never list them.");
         // Wendy (Discord, 08/12/2026): she left the tavern with an NPC, and the scene kept being described as the tavern.
         // The sheet is the OPENING place; if the talk has since moved, what was said wins over this list.
         lines.Add("This is where the talk BEGAN. If the conversation has since moved on -- outside, to another room, onto the "
                   + "road -- follow where it has gone; these things stayed behind, and you do not pull the scene back here.");

         return string.Join("\n", lines);
      }
   }
}
