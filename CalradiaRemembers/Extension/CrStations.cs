// Code written by Gabriel Mailhot, 15/12/2026.
// Extension Surface: which station definition speaks for a hero. tashmetu (Bonds), Nexus 15/12/2026: "a way for another mod
// to choose a character's station, like the portrait sources [...] Then a player or a mod could add a station file and point
// characters at it, without patching 'noble' for everyone." A definition (ModuleData/stations/<key>.txt, or a file of the
// same name in ModuleData/Custom/stations) says who the character is and how they meet the player at each of five rungs. A
// source chooses the TEXT only: what a station may do (a duel, a brawl, the news a character cares for) stays the game's.
// Since 3.0.3.

#region

using System;

#endregion

namespace CalradiaRemembers
{
   /// <summary>The door through which another mod chooses the station definition a hero speaks from. Since 3.0.3.</summary>
   public static class CrStations
   {
      /// <summary>
      ///   Registers (or replaces) a station source named <paramref name="sourceMod" />. CR calls <paramref name="source" />
      ///   with a hero's StringId each time it composes that hero's station, and uses the definition whose key it returns
      ///   ("royal", or a key of your own with a file ModuleData/Custom/stations/&lt;key&gt;.txt; lower-case letters, digits and
      ///   underscores). Return null, or a key with no file, to leave the hero to CR. Sources are asked in the order of their
      ///   names. Answer fast and without side effects; a source that throws is passed over and logged once. Only the text
      ///   changes: duels, brawls, news and quests still follow the game's station. Game thread.
      /// </summary>
      public static void RegisterSource(string sourceMod, Func<string, string> source) => Mapping.StationSources.Register(sourceMod, source);

      /// <summary>Removes the source named <paramref name="sourceMod" />. Whether one was there.</summary>
      public static bool UnregisterSource(string sourceMod) => Mapping.StationSources.Unregister(sourceMod);

      /// <summary>The definition key CR uses for <paramref name="heroId" /> now (a source's, "royal", or the station), or null.</summary>
      public static string Resolve(string heroId) => Mapping.SocialStationReader.DefinitionKeyOf(TaleWorlds.CampaignSystem.Hero.FindFirst(h => h.StringId == heroId));
   }
}
