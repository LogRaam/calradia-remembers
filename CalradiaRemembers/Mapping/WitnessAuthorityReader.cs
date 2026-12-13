// Code written by Gabriel Mailhot, 13/12/2026.
// Reads, from the game, whose word sends a witness out (WitnessAuthorityPolicy). Coffee (Discord, 13/12/2026) asked to send
// one person out of a talk without emptying the room; Gabriel (13/12/2026) ruled that the power between those present decides
// it, and that the player's own companion leaves only if the player decides.

#region

using System;
using System.Collections.Generic;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Conversation;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>Whose word sends each witness out, as the game stands now.</summary>
   internal static class WitnessAuthorityReader
   {
      /// <summary>Whose word sends <paramref name="witness" /> out, for <paramref name="speaker" /> (the character speaking).</summary>
      internal static WitnessAnswersTo AnswersTo(WitnessEntry witness, Hero speaker)
      {
         if (witness == null) return WitnessAnswersTo.NoOneHere;

         Hero hero = string.IsNullOrEmpty(witness.HeroStringId) ? null : Hero.FindFirst(h => h.StringId == witness.HeroStringId);
         Hero player = Hero.MainHero;
         bool speakerKnown = speaker != null && hero != speaker;

         return WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {
            IsThePlayersOwn = witness.IsPlayerCompanion || witness.IsBroughtCaptive || hero?.Clan != null && hero.Clan == Clan.PlayerClan,
            SpeakerLeadsTheirClan = speakerKnown && hero?.Clan != null && hero.Clan.Leader == speaker,
            SpeakerRulesTheirRealm = speakerKnown && hero?.MapFaction != null && hero.MapFaction.Leader == speaker,
            PlayerRulesTheirRealm = player != null && hero?.MapFaction != null && hero.MapFaction.Leader == player,
            SpeakerOwnsTheVenue = speakerKnown && speaker.Clan != null && speaker.CurrentSettlement?.OwnerClan == speaker.Clan
         });
      }

      /// <summary>
      ///   Whose word sends each witness with a hero out, by hero id, as the SDK's prompt states it for <paramref name="speaker" />.
      ///   Never throws: a room that cannot be read prints no clause, as before.
      /// </summary>
      internal static IReadOnlyDictionary<string, WitnessAuthority> ForPrompt(IReadOnlyList<WitnessEntry> witnesses, Hero speaker)
      {
         var authorities = new Dictionary<string, WitnessAuthority>();
         if (witnesses == null || speaker == null) return authorities;

         try
         {
            foreach (WitnessEntry w in witnesses)
            {
               if (string.IsNullOrEmpty(w?.HeroStringId) || authorities.ContainsKey(w.HeroStringId)) continue;

               authorities[w.HeroStringId] = AnswersTo(w, speaker) switch {
                  WitnessAnswersTo.TheSpeaker => WitnessAuthority.AnswersToYou,
                  WitnessAnswersTo.ThePlayer => WitnessAuthority.AnswersToThePlayer,
                  _ => WitnessAuthority.AnswersToNoOneHere
               };
            }
         }
         catch (Exception ex)
         {
            ModLog.Error($"[WITNESSES] could not read whose word sends each witness out: {ex.GetType().Name}: {ex.Message}");
            authorities.Clear();
         }

         return authorities;
      }
   }
}
