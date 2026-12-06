// Code written by Gabriel Mailhot, 03/10/2026.
// nerethi (Nexus) asked to invite someone into a conversation. Gabriel's design (03/10/2026): "Request Private" and
// "Invite someone" always available; Invite offers a companion, a prisoner or a lord travelling with the player;
// Request Private asks the main character again to continue alone, and is granted at once when every witness is
// someone accompanying the player. The player's company decides both.
// Windmolen (Nexus, 23/11/2026): "Sometimes I am in a setting (keep, tavern, dungeon) where there are other Heroes,
// Lords and/or Ladies present. Would it be possible to add them to the invite screen?" Gabriel (23/11/2026, "go"):
// Invite also offers the heroes present where the character stands, by the same rule as the witnesses seated on their
// own, without the density draw or the cap (the player chooses); never another's captive, never a notable, never one
// without a profile; they always come. A stranger brought in is not the player's: privacy still asks the character.
// whiskeypatt (Discord, 25/11/2026): "Was in a chat with Rhagaea. Another lord kept joining chat. When i requested private
// for some reason it focused as if i wanted private meeting with that lord. When he asked 'sure why?' and i replied,
// Rhagaea replied instead." The request went to whoever the player last addressed, and the lord's yes cleared the room.
// Per Gabriel's design above, only the main character answers it (PrivateAudiencePolicy.ClearsTheRoom).

#region

using System;
using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic
{
   /// <summary>How someone travels with the player.</summary>
   public enum CompanyRole
   {
      /// <summary>A companion or kin in the player's party.</summary>
      Companion,

      /// <summary>A lord riding with the player (a retainer in the party, or an escort).</summary>
      TravellingLord,

      /// <summary>A hero held in the player's prison roster.</summary>
      Prisoner,

      /// <summary>Not the player's: a hero present where the character stands (Windmolen, 23/11/2026).</summary>
      PresentHere
   }

   /// <summary>One person of the player's company.</summary>
   public sealed class CompanyMember
   {
      public string Id { get; init; } = "";
      public string Name { get; init; } = "";
      public CompanyRole Role { get; init; }
   }

   /// <summary>A witness in the room, as the privacy rule sees them.</summary>
   public sealed class PresentWitness
   {
      /// <summary>The witness's hero id; null for someone without one (a guard, a servant).</summary>
      public string HeroId { get; init; }

      /// <summary>Seated as the player's companion.</summary>
      public bool IsPlayerCompanion { get; init; }

      /// <summary>Brought in as one of the player's prisoners.</summary>
      public bool IsBroughtCaptive { get; init; }
   }

   /// <summary>Who travels with the player, for inviting and for clearing the room. Pure.</summary>
   public static class PlayerCompanyPolicy
   {
      /// <summary>
      ///   The company members who may be invited: not the one being spoken to, not anyone already present, and no
      ///   prisoner where prisoners are not welcome (a tale's scene, unless it allows them: fkasad, 07/10/2026). The
      ///   heroes present where the character stands follow the company (one who is both is offered as the player's),
      ///   and only where strangers are welcome: a tale's scene keeps its own cast.
      /// </summary>
      public static IReadOnlyList<CompanyMember> InviteCandidates(IEnumerable<CompanyMember> company, string mainNpcId, IEnumerable<string> presentIds,
                                                                  bool prisonersWelcome = true, IEnumerable<CompanyMember> presentHere = null,
                                                                  bool strangersWelcome = true)
      {
         var present = new HashSet<string>(presentIds ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
         IEnumerable<CompanyMember> here = strangersWelcome
            ? (presentHere ?? Enumerable.Empty<CompanyMember>()).Where(m => m != null).Select(m => new CompanyMember {Id = m.Id, Name = m.Name, Role = CompanyRole.PresentHere})
            : Enumerable.Empty<CompanyMember>();

         return (company ?? Enumerable.Empty<CompanyMember>()).Concat(here)
                .Where(m => m != null && !string.IsNullOrEmpty(m.Id) && m.Id != mainNpcId && !present.Contains(m.Id))
                .Where(m => prisonersWelcome || m.Role != CompanyRole.Prisoner)
                .GroupBy(m => m.Id).Select(g => g.First())
                .ToList();
      }

      /// <summary>True when every witness in the room is the player's own: seated as such, or one of the company.</summary>
      public static bool AllAreThePlayers(IEnumerable<PresentWitness> witnesses, ISet<string> companyIds)
      {
         List<PresentWitness> all = (witnesses ?? Enumerable.Empty<PresentWitness>()).Where(w => w != null).ToList();

         return all.Count > 0 && all.All(w => w.IsPlayerCompanion || w.IsBroughtCaptive
                                              || (w.HeroId != null && companyIds != null && companyIds.Contains(w.HeroId)));
      }
   }

   /// <summary>What a request for privacy does.</summary>
   public enum PrivateAudienceVerdict
   {
      /// <summary>Nothing to ask: no one else in the room, a request already waiting, or a scene that has no room to clear.</summary>
      Unavailable,

      /// <summary>The player commands the room: everyone else leaves at once.</summary>
      ClearAtOnce,

      /// <summary>The character decides, in the conversation.</summary>
      AskTheNpc
   }

   /// <summary>The state a request for privacy is judged on.</summary>
   public sealed class PrivateAudienceFacts
   {
      /// <summary>The conversation allows a request at all (not a captive scene, not a briefing).</summary>
      public bool Allowed { get; init; }

      /// <summary>Someone besides the main character is in the room.</summary>
      public bool AnyWitness { get; init; }

      /// <summary>The last request is still waiting for the character's answer.</summary>
      public bool RequestPending { get; init; }

      /// <summary>The main character is the player's prisoner.</summary>
      public bool NpcIsPlayersPrisoner { get; init; }

      /// <summary>Every witness is someone accompanying the player.</summary>
      public bool AllWitnessesAreThePlayers { get; init; }

      /// <summary>
      ///   The player has chosen (MCM, Request Private speaks aloud = off) that the button clears the room silently
      ///   rather than asking. whiskeypatt (Discord, 25/11/2026) wanted a button that just removes the onlookers; this
      ///   is that choice, and it clears the room even when the onlookers are not the player's own to command.
      /// </summary>
      public bool PlayerPrefersSilentClear { get; init; }
   }

   /// <summary>A reply that carried a request_privacy answer, judged on who gave it.</summary>
   public sealed class PrivacyAnswerFacts
   {
      /// <summary>The answer came from the main character of the conversation, not a witness or a promoted participant.</summary>
      public bool FromMainCharacter { get; init; }

      /// <summary>The answer said "accepted".</summary>
      public bool Accepted { get; init; }

      /// <summary>The main character is the player's prisoner, who has no say over who stays.</summary>
      public bool MainIsPlayersPrisoner { get; init; }
   }

   /// <summary>Decides a request for privacy. Pure.</summary>
   public static class PrivateAudiencePolicy
   {
      /// <summary>
      ///   The player's own people, or the player's prisoner, leave the decision to the player. So does the silent-clear
      ///   choice (Request Private speaks aloud = off): the player has said the button empties the room with no word,
      ///   even onlookers who are not theirs. Otherwise the character is asked, and may refuse.
      /// </summary>
      public static PrivateAudienceVerdict Decide(PrivateAudienceFacts f)
      {
         if (f == null || !f.Allowed || !f.AnyWitness || f.RequestPending) return PrivateAudienceVerdict.Unavailable;

         return f.NpcIsPlayersPrisoner || f.AllWitnessesAreThePlayers || f.PlayerPrefersSilentClear
            ? PrivateAudienceVerdict.ClearAtOnce
            : PrivateAudienceVerdict.AskTheNpc;
      }

      /// <summary>
      ///   True when a request_privacy answer empties the room: only the main character's answer counts (a witness
      ///   cannot grant a room that is not theirs), and their own prisoner yields it whatever the reply said.
      /// </summary>
      public static bool ClearsTheRoom(PrivacyAnswerFacts f)
         => f != null && f.FromMainCharacter && (f.MainIsPlayersPrisoner || f.Accepted);
   }
}
