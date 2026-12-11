// Code written by Gabriel Mailhot, 06/09/2026.
// Tournament memory pillar (player suggestion 2026-09-06), Inc 2 (feeder). Turns a read TournamentResult into what
// the lords actually carry: a first-hand LIVED memory on each hero the player faced (or the champion who took the
// crown over them), so the existing recent-matter interception has them seek the player out afterward to speak of
// it. The FACT is stored first-person and named (town, round, who bested whom); the TONE (brag vs congratulate) is
// left to the lord's own character when the LLM speaks the approach, exactly as the recent-matter LIVED register
// intends. A champion who beat the player also seeds a world-gossip event so lords who were NOT there can ask about
// it. The appreciation/grudge aftermath and rivalries are a later increment.
// chmidt (Nexus, 23/10/2026): the lady of Hargard forgot the tournament the player won in her town. The lords and ladies
// in town and the notables the player knows now keep a spectator's memory (TournamentAudiencePolicy), and each fighter's
// memory ends with their own part in the lists, read from the combat journal of the tournament.
// Gabriel 10/12/2026 ("il faut alimenter la competition [...] Donc 1 lettre et potentiellement deux"): this feeder is the
// tournament's one letter decider. Won or lost, ONE rival writes in their own spirit (TournamentLetterPolicy); a win
// with no hero to write falls back to a friend's congratulation; on a win an admirer may add a second letter
// (TournamentAdmirerPolicy).

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Battles;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Letters;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Battles;
using CalradiaRemembers.Logic.Tournaments;
using CalradiaRemembers.Mapping;
using CalradiaRemembers.WorldEvents;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

#endregion

namespace CalradiaRemembers.Tournaments
{
   /// <summary>Writes the LIVED tournament memories (and a champion gossip event) that make lords approach the player about the arena.</summary>
   public static class TournamentMemoryFeeder
   {
      private const int ChampionGossipMagnitude = 55; // clears the recent-matter WorldGossip threshold (55)
      /// <summary>
      ///   Records a first-hand tournament memory on every hero the player had a decisive result against, decides the
      ///   tournament's letters (one rival, or a friend on a win with no hero to write, and maybe an admirer on a win), and
      ///   seeds a gossip event for a champion who beat the player.
      /// </summary>
      public static void Apply(TournamentResult result, Settlement town = null)
      {
         NpcMemoryCampaignBehavior behavior = NpcMemoryCampaignBehavior.Instance;
         if (result == null || behavior?.Store == null) return;

         // The tournament's own combat journal: the mission is still running when the final resolves.
         BattleFeatJournal journal = BattleFeatJournal.Current;
         var seen = new HashSet<string>();
         var fought = new List<FoughtHero>();

         foreach (TournamentBout bout in result.Bouts)
            foreach (string heroId in bout.OpponentHeroIds)
               if (!string.IsNullOrEmpty(heroId) && seen.Add(heroId))
                  AddFought(fought, RecordMemoryFor(behavior, result, heroId, journal));

         if (!string.IsNullOrEmpty(result.ChampionHeroId) && seen.Add(result.ChampionHeroId))
            AddFought(fought, RecordMemoryFor(behavior, result, result.ChampionHeroId, journal));

         int? knockdowns = PlayerKnockdowns(journal);
         string rival = QueueTheRivalLetter(behavior, result, fought, seen, knockdowns);
         if (rival == null && result.PlayerWonTournament)
            LetterTriggerEvaluator.NpcCongratulatePlayerForTournamentVictory(behavior, result.Day, FriendContext(result, knockdowns));
         if (result.PlayerWonTournament) QueueAnAdmirerLetter(behavior, result, town, rival, knockdowns);

         RecordChampionGossip(result);
         RecordAudience(behavior, result, town, seen);
      }

      /// <summary>
      ///   The town's onlookers keep a spectator's memory (chmidt, 23/10/2026): the lords and ladies of the holding house
      ///   in town, even never spoken to, and the lords and notables the player knows. Returns how many were written.
      /// </summary>
      internal static int RecordAudience(NpcMemoryCampaignBehavior behavior, TournamentResult result, Settlement town, ISet<string> fought)
      {
         if (town == null || behavior?.Store == null || result == null) return 0;

         var inTown = new List<Hero>();
         if (town.HeroesWithoutParty != null) inTown.AddRange(town.HeroesWithoutParty);
         if (town.Parties != null) inTown.AddRange(town.Parties.Select(p => p?.LeaderHero));
         if (town.Notables != null) inTown.AddRange(town.Notables);
         Clan holder = town.OwnerClan;

         var onlookers = inTown.Where(h => h != null && h != Hero.MainHero && !h.IsChild && HeroPresence.IsInTheWorld(h))
                               .Distinct()
                               .Select(h => new TournamentOnlooker {
                                  Id = h.StringId, IsLord = h.IsLord, OfTheHoldingHouse = holder != null && h.Clan == holder,
                                  KnownToThePlayer = behavior.Store.Get(h.StringId) != null, FoughtInIt = fought != null && fought.Contains(h.StringId)
                               })
                               .ToList();

         string line = TournamentAudiencePolicy.SpectatorMemory(result);
         var written = 0;
         foreach (string id in TournamentAudiencePolicy.Who(onlookers))
         {
            Hero h = inTown.First(x => x != null && x.StringId == id);
            NpcProfile profile = behavior.Store.Get(id) ?? HeroProfileMapper.FromHero(h);
            if (profile == null) continue;

            profile.Events.Add(new NotableEvent(result.Day, NotableEventType.Other, line));
            behavior.Store.Set(profile);
            written++;
         }

         if (written > 0) Foundation.ModLog.Info($"[TOURNEY] {written} onlooker(s) at {result.TownName} remember the tourney.");

         return written;
      }

      private static void AddFought(List<FoughtHero> fought, FoughtHero hero)
      {
         if (hero != null) fought.Add(hero);
      }

      // The player's own knockdowns across the tournament, from the journal; null when there is no journal (never guessed).
      internal static int? PlayerKnockdowns(BattleFeatJournal journal) // internal: cr.test tournament_memory
         => journal == null || !journal.IsTournament ? (int?) null : journal.TroopsFelled + journal.HeroesDowned.Count;

      // What the journal proved of how a won crown was taken, or empty.
      private static string HowTheCrownWasWon(TournamentResult result, int? knockdowns)
         => TournamentLetterPolicy.WonWithoutMuchFighting(result.PlayerWonTournament, knockdowns) ? TournamentLetterPolicy.FewKnockdownsLine(knockdowns.Value) : string.Empty;

      // The friend's congratulation, for a win no hero of the tournament writes about.
      private static string FriendContext(TournamentResult result, int? knockdowns)
      {
         string atTown = string.IsNullOrEmpty(result.TownName) ? "a tournament" : $"a tournament at {result.TownName}";
         string how = HowTheCrownWasWon(result, knockdowns);

         return string.IsNullOrEmpty(how) ? $"Player won {atTown}." : $"Player won {atTown}. {how}";
      }

      /// <summary>
      ///   The tournament's one rival letter (Gabriel 10/12/2026: "il faut alimenter la competition"): of every hero who met
      ///   the player, took the crown or (on a win) only shared the lists, TournamentLetterPolicy picks one, and they write
      ///   in their own spirit. Returns the writer's id, or null when no hero writes.
      /// </summary>
      internal static string QueueTheRivalLetter(NpcMemoryCampaignBehavior behavior, TournamentResult result, List<FoughtHero> fought, ISet<string> seen, int? knockdowns) // internal: cr.test tournament_memory
      {
         var heroes = new Dictionary<string, FoughtHero>();
         foreach (FoughtHero f in fought) heroes[f.Hero.StringId] = f;

         if (result.PlayerWonTournament && result.FieldHeroIds != null)
            foreach (string id in result.FieldHeroIds)
            {
               if (string.IsNullOrEmpty(id) || seen.Contains(id) || heroes.ContainsKey(id)) continue;

               Hero hero = Hero.AllAliveHeroes?.FirstOrDefault(h => h != null && h.StringId == id);
               if (hero == null || hero == Hero.MainHero) continue;

               heroes[id] = new FoughtHero {Hero = hero, Standing = new TournamentStanding(TournamentRelation.None, false, 0)};
            }

         var candidates = heroes.Values.Select(f => CandidateOf(f)).ToList();
         string pick = TournamentLetterPolicy.PickRival(candidates, result.PlayerWonTournament);
         if (pick == null) return null;

         FoughtHero chosen = heroes[pick];
         if (!Mapping.HeroPresence.IsInTheWorld(chosen.Hero) || !Mapping.ActionGate.Allows(chosen.Hero, ActionKind.Letter)) return null;

         NpcProfile profile = behavior.Store.Get(pick) ?? HeroProfileMapper.FromHero(chosen.Hero);
         if (profile == null) return null;

         RivalryTally tally = TournamentRivalryBehavior.Instance?.Tally(pick);
         var meetings = new TournamentMeetings {
            PlayerWins = tally?.PlayerWins ?? 0, YourWins = tally?.HeroWins ?? 0, RivalryFormed = tally?.Formed == true,
            ThisBoutPlayerWon = chosen.Standing.Relation == TournamentRelation.LostToThePlayer ? true
               : chosen.Standing.Relation == TournamentRelation.BeatThePlayer ? false
               : (bool?) null
         };

         TournamentMemoryTone tone = RivalTone(chosen);
         var parts = new List<string> {ComposeLetterContext(result, chosen.Standing, tone)};
         string earlier = TournamentLetterPolicy.EarlierMeetingsLine(meetings);
         if (!string.IsNullOrEmpty(earlier)) parts.Add(earlier);
         string how = HowTheCrownWasWon(result, knockdowns);
         if (!string.IsNullOrEmpty(how)) parts.Add(how);

         profile.LetterCandidates.Add(new LetterCandidateIntent {
            Reason = LetterReason.TournamentResult,
            Context = string.Join(" ", parts),
            EligibleSinceDay = result.Day,
            BaseWeightOverride = 0 // derive from LetterWeights.BaseWeight(TournamentResult)
         });
         behavior.Store.Set(profile);
         ModLog.Info($"[TOURNEY] {profile.Name} will write as the rival ({tone}, {candidates.Count} could have).");

         return pick;
      }

      private static TournamentRivalCandidate CandidateOf(FoughtHero f)
      {
         RivalryTally tally = TournamentRivalryBehavior.Instance?.Tally(f.Hero.StringId);
         bool faced = f.Standing.Relation == TournamentRelation.BeatThePlayer || f.Standing.Relation == TournamentRelation.LostToThePlayer;
         int total = (tally?.PlayerWins ?? 0) + (tally?.HeroWins ?? 0);

         return new TournamentRivalCandidate {
            HeroId = f.Hero.StringId, FacedThePlayer = faced, EliminatedThePlayer = f.Standing.Relation == TournamentRelation.BeatThePlayer,
            IsChampion = f.Standing.IsChampion, Round = f.Standing.Round, RivalryFormed = tally?.Formed == true,
            EarlierMeetings = faced ? System.Math.Max(0, total - 1) : total,
            TravelsWithThePlayer = f.Hero.PartyBelongedTo == MobileParty.MainParty
         };
      }

      // The rival's spirit from their character. A hero who only shared the lists of a won tournament carries it as one the
      // player outdid, so a proud low-honour one needles and an honourable one is gracious.
      private static TournamentMemoryTone RivalTone(FoughtHero f)
      {
         TournamentStanding standing = f.Standing.Relation == TournamentRelation.None
            ? new TournamentStanding(TournamentRelation.LostToThePlayer, false, 0)
            : f.Standing;

         return TournamentMemoryPolicy.Tone(standing, TraitsOf(f.Hero));
      }

      /// <summary>
      ///   The admirer's letter on a won tournament (Gabriel 10/12/2026: "une lettre d'un ou d'une admiratrice [...] seduite
      ///   par le succes et la visibilite du joueur"): drawn by chance from the win's visibility, written by the lord or lady
      ///   in town most drawn to the player. Returns the admirer's id, or null.
      /// </summary>
      internal static string QueueAnAdmirerLetter(NpcMemoryCampaignBehavior behavior, TournamentResult result, Settlement town, string rivalId, int? knockdowns, bool forceTheDraw = false) // internal: cr.test tournament_admirer
      {
         Hero player = Hero.MainHero;
         if (player == null || town == null) return null;

         bool adultOn = ModSettings.AdultContentLevel != AdultContentLevel.Off;
         Hero spouse = player.Spouse != null && Mapping.HeroPresence.IsInTheWorld(player.Spouse) ? player.Spouse : null;
         if (!TournamentAdmirerPolicy.MayAnyoneWrite(new AdmirerOccasionFacts {
                PlayerWonTournament = result.PlayerWonTournament, PlayerIsMarried = spouse != null, TemptationOn = ModSettings.EnableTemptation, AdultContentOn = adultOn
             })) return null;

         int arenaRank = Campaign.Current?.TournamentManager?.GetLeaderBoardRank(player) ?? 0;
         int chance = TournamentAdmirerPolicy.ChancePercent(new AdmirerChanceFacts {ArenaRank = arenaRank, PlayerClanTier = Clan.PlayerClan?.Tier ?? 0});
         if (!forceTheDraw && MBRandom.RandomInt(100) >= chance) return null;

         var inTown = new List<Hero>();
         if (town.HeroesWithoutParty != null) inTown.AddRange(town.HeroesWithoutParty);
         if (town.Parties != null) inTown.AddRange(town.Parties.Select(p => p?.LeaderHero));
         List<Hero> spectators = inTown.Where(h => h != null && h != player && h.IsLord && Mapping.HeroPresence.IsInTheWorld(h)).Distinct().ToList();

         var profiles = new Dictionary<string, NpcProfile>();
         var candidates = new List<AdmirerCandidate>();
         foreach (Hero h in spectators)
         {
            NpcProfile profile = behavior.Store.Get(h.StringId) ?? HeroProfileMapper.FromHero(h);
            if (profile == null) continue;

            profiles[h.StringId] = profile;
            candidates.Add(new AdmirerCandidate {
               HeroId = h.StringId,
               IsAdult = Mapping.ActionGate.Allows(h, ActionKind.Letter),
               CouldBeDrawnToThePlayer = profile.Romantic?.IsCompatibleWith(player.IsFemale) ?? h.IsFemale != player.IsFemale,
               IsMarried = h.Spouse != null,
               IsKin = IsKinOfThePlayer(h, player),
               TravelsWithThePlayer = h.PartyBelongedTo == MobileParty.MainParty,
               IsTheRivalWriter = h.StringId == rivalId,
               TemptationRestrains = spouse != null && (Temptation.TemptationBehavior.Instance?.RestrainsAnAdvance(h, profile) ?? true),
               Status = profile.Romantic?.Status ?? RomanticStatus.None,
               AttractionToPlayer = profile.Romantic?.AttractionToPlayer ?? 0
            });
         }

         string pick = TournamentAdmirerPolicy.PickAdmirer(candidates);
         if (pick == null)
         {
            ModLog.Info($"[TOURNEY] an admirer could have written ({chance}%), but no one in {result.TownName} may.");
            return null;
         }

         NpcProfile admirer = profiles[pick];
         admirer.LetterCandidates.Add(new LetterCandidateIntent {
            Reason = LetterReason.TournamentAdmirer,
            Context = TournamentAdmirerPolicy.Context(new AdmirerLetterFacts {
               TownName = result.TownName, AdultContentOn = adultOn,
               PlayerSpouseName = SpouseName(spouse),
               HowTheCrownWasWon = HowTheCrownWasWon(result, knockdowns)
            }),
            EligibleSinceDay = result.Day,
            BaseWeightOverride = 0 // derive from LetterWeights.BaseWeight(TournamentAdmirer)
         });
         behavior.Store.Set(admirer);
         ModLog.Info($"[TOURNEY] {admirer.Name} was taken by the win and will write as an admirer ({chance}%).");

         return pick;
      }

      /// <summary>The player's spouse as a letter names them, or empty.</summary>
      internal static string SpouseName(Hero spouse)
         => spouse == null ? string.Empty : HeroLabel.Describe(new HeroLabel.HeroNaming {Name = spouse.Name?.ToString(), ClanName = spouse.Clan?.Name?.ToString(), CultureName = spouse.Culture?.Name?.ToString()});

      // Close kin (the court's own test: spouse, child, parent, sibling), or of the player's own house: never an admirer.
      private static bool IsKinOfThePlayer(Hero h, Hero player)
         => h.Clan != null && h.Clan == player.Clan || GameState.CourtActionResolver.IsCloseKin(player, h);

      // A hero with a decisive result in the tournament, kept until its one rival letter is chosen.
      internal sealed class FoughtHero
      {
         internal Hero Hero;
         internal TournamentStanding Standing;
      }

      // Writes the LIVED memory and returns the hero and their standing, or null: the caller picks the one rival writer.
      private static FoughtHero RecordMemoryFor(NpcMemoryCampaignBehavior behavior, TournamentResult result, string heroId, BattleFeatJournal journal = null)
      {
         TournamentStanding standing = TournamentMemoryPolicy.Classify(result, heroId);
         if (standing.Relation == TournamentRelation.None) return null;

         Hero hero = Hero.AllAliveHeroes?.FirstOrDefault(h => h != null && h.StringId == heroId);
         if (hero == null) return null;

         NpcProfile profile = behavior.Store.Get(heroId) ?? HeroProfileMapper.FromHero(hero);
         if (profile == null) return null;

         string ownPart = BattleFeatReporter.OwnPartOf(journal, heroId, arena: true);
         string memory = ComposeMemory(result, standing);
         profile.Events.Add(new NotableEvent(result.Day, NotableEventType.Other, string.IsNullOrEmpty(ownPart) ? memory : $"{memory} {ownPart}"));

         // A face-to-face result (not a champion who never met the player) is a head-to-head that builds a rivalry.
         if (standing.Relation == TournamentRelation.BeatThePlayer || standing.Relation == TournamentRelation.LostToThePlayer)
            TournamentRivalryBehavior.Instance?.RecordEncounter(hero, standing.Relation == TournamentRelation.LostToThePlayer);

         // Battle-memory Inc 3: beating a lord in the lists who was well above the player, or a name the realm
         // knows, is an EXPLOIT, so word of it leaves the arena and lords who never attended may raise it. Nobody
         // is "slain" in a tournament, hence Bested.
         if (standing.Relation == TournamentRelation.LostToThePlayer)
            BattleFeatReporter.TryRecordExploit(hero, CombatFeatOutcome.Bested, TourneyEngagement(result));

         behavior.Store.Set(profile);

         return new FoughtHero {Hero = hero, Standing = standing};
      }

      private static TournamentTraitFacts TraitsOf(Hero hero)
         => new TournamentTraitFacts {Valor = hero.GetTraitLevel(DefaultTraits.Valor), Honor = hero.GetTraitLevel(DefaultTraits.Honor), Mercy = hero.GetTraitLevel(DefaultTraits.Mercy)};

      // A concise, first-person FACT the recent-matter opener will name; the lord's own character supplies the tone.
      internal static string ComposeMemory(TournamentResult result, TournamentStanding standing)
      {
         string atTown = string.IsNullOrEmpty(result.TownName) ? "the tourney" : $"the tourney at {result.TownName}";
         string round = RoundName(standing.Round);

         switch (standing.Relation)
         {
            case TournamentRelation.BeatThePlayer:
               return standing.IsChampion
                  ? $"I bested the player in {round} of {atTown} and went on to take the crown."
                  : $"I bested the player in {round} of {atTown}.";
            case TournamentRelation.LostToThePlayer:
               return $"The player bested me in {round} of {atTown}.";
            default: // CoCompetitor champion (never faced the player directly)
               return $"I won the crown at {atTown}, where the player also competed.";
         }
      }

      // The letter's instruction to the writer: the bracket fact in second person, plus the spirit their tone gives.
      internal static string ComposeLetterContext(TournamentResult result, TournamentStanding standing, TournamentMemoryTone tone)
      {
         string atTown = string.IsNullOrEmpty(result.TownName) ? "the tourney" : $"the tourney at {result.TownName}";
         string round = RoundName(standing.Round);

         string fact;
         switch (standing.Relation)
         {
            case TournamentRelation.BeatThePlayer:
               fact = standing.IsChampion
                  ? $"You bested the player in {round} of {atTown} and went on to take the crown."
                  : $"You bested the player in {round} of {atTown}.";
               break;
            case TournamentRelation.LostToThePlayer:
               fact = $"The player bested you in {round} of {atTown}.";
               break;
            case TournamentRelation.CoCompetitor:
               fact = $"You took the crown at {atTown}, where the player also competed.";
               break;
            default: // shared the lists of a tournament the player won, never met in a bout
               fact = $"The player took the crown at {atTown}, where you also competed, and the two of you never met in a bout.";
               break;
         }

         bool theyWon = standing.Relation == TournamentRelation.LostToThePlayer || standing.Relation == TournamentRelation.None;
         string spirit;
         switch (tone)
         {
            case TournamentMemoryTone.Brag:
               spirit = "You write to crow over it, rubbing the victory in as your nature dictates.";
               break;
            case TournamentMemoryTone.Sore:
               spirit = "You have not swallowed it: you write to needle them, and to make plain you mean to have it back next time.";
               break;
            case TournamentMemoryTone.Gracious:
               spirit = theyWon ? "You write to congratulate them, gracious in defeat, and look forward to meeting them again." : "You write a magnanimous note, praising how they fought.";
               break;
            default:
               spirit = "You write a measured note between competitors: you acknowledge the contest and promise them a harder one next time.";
               break;
         }

         return fact + " " + spirit;
      }

      private static string TourneyEngagement(TournamentResult result)
         => string.IsNullOrEmpty(result.TownName) ? "the tourney" : $"the tourney at {result.TownName}";

      private static string RoundName(int round)
      {
         switch (round)
         {
            case 4: return "the final";
            case 3: return "the semi-final";
            case 2: return "the second round";
            case 1: return "the first round";
            default: return "a bout";
         }
      }

      // A champion who took the crown over a competing player becomes an anonymous-to-the-absent world-gossip event,
      // so lords who were NOT there may ask the player about it. Deterministic id = one standing fact per tournament.
      private static void RecordChampionGossip(TournamentResult result)
      {
         if (string.IsNullOrEmpty(result.ChampionHeroId) || WorldEventStore.Instance == null) return;

         Hero champion = Hero.AllAliveHeroes?.FirstOrDefault(h => h != null && h.StringId == result.ChampionHeroId);
         if (champion == null) return;

         string name = HeroLabel.Describe(new HeroLabel.HeroNaming {Name = champion.Name?.ToString(), ClanName = champion.Clan?.Name?.ToString(), CultureName = champion.Culture?.Name?.ToString()});
         string atTown = string.IsNullOrEmpty(result.TownName) ? "a tournament" : $"the tournament at {result.TownName}";

         WorldEventStore.Instance.Record(new WorldEvent
         {
            Id = $"cr_tourney_{result.TownName}_{result.Day}",
            Type = WorldEventType.Other,
            Day = result.Day,
            Magnitude = ChampionGossipMagnitude,
            InvolvesPlayer = false,
            ActorIds = new List<string> {champion.StringId},
            FactionIds = champion.MapFaction != null ? new List<string> {champion.MapFaction.StringId} : new List<string>(),
            Summary = $"{name} won {atTown}.",
            ChronicleLine = $"{name} took the crown at {atTown}."
         });
      }
   }
}
