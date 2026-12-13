// Code written by Gabriel Mailhot, 12/12/2026.
// The player rewrites, forgets or adds a character's memories from the Memories panel. Coffee (Discord, 12/12/2026) asked for
// a relationship read in the character's own voice that the player could edit; Gabriel ruled the read itself is never
// edited and the memories are the player's only road ("c'est avec la modification de la memoire du NPC qu'on arrive a
// modifier indirectement le contenu", then "conserver uniquement l'edition des souvenirs"). The console had the three
// verbs (cr.memory_set, cr.forget, cr.memory_add); the panel now offers them beside the memory picture, under the paint
// button: Rewrite and Forget on the selected memory as MemoryEditPolicy allows, Add a memory always. What the player
// writes is theirs (NotableEvent.IsPlayerWritten), so compression never folds it away.

#region

using System;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Chat;
using CalradiaRemembers.Memory;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Chat
{
   public sealed partial class ChatViewModel
   {
      /// <summary>"Rewrite this memory" shows: the panel is open, a memory is selected, and it may be rewritten.</summary>
      [DataSourceProperty]
      public bool IsMemoryRewriteVisible => _isMemoryPanelOpen && !_memoryPictureLarge && MemoryEditPolicy.MayRewrite(EditFacts());

      /// <summary>"Have them forget it" shows: the panel is open, a memory is selected, and it may be forgotten.</summary>
      [DataSourceProperty]
      public bool IsMemoryForgetVisible => _isMemoryPanelOpen && !_memoryPictureLarge && MemoryEditPolicy.MayForget(EditFacts());

      /// <summary>"Add a memory" shows whenever the panel is open on a real character, a memory selected or not.</summary>
      [DataSourceProperty]
      public bool IsMemoryAddVisible => _isMemoryPanelOpen && !_memoryPictureLarge && _npcHero != null;

      /// <summary>The words of the rewrite button.</summary>
      [DataSourceProperty]
      public string MemoryRewriteLabel => CrText.T("{=CR_CHAT_MemoryRewrite}Rewrite this memory");

      /// <summary>The words of the forget button.</summary>
      [DataSourceProperty]
      public string MemoryForgetLabel => CrText.T("{=CR_CHAT_MemoryForget}Have them forget it");

      /// <summary>The words of the add button.</summary>
      [DataSourceProperty]
      public string MemoryAddLabel => CrText.T("{=CR_CHAT_MemoryAdd}Add a memory");

      /// <summary>"Rewrite this memory": the memory's words in a window, to be changed and kept as the player's own.</summary>
      public void ExecuteRewriteMemory()
      {
         try
         {
            if (_selectedMemory?.IsOlderDays == true)
            {
               AskToRewriteOlderDays();

               return;
            }

            NotableEvent memory = _selectedMemory?.Memory;
            if (memory == null || !MemoryEditPolicy.MayRewrite(EditFacts())) return;

            InformationManager.ShowTextInquiry(new TextInquiryData(
               CrText.T("{=CR_CHAT_MemoryRewriteTitle}Rewrite the memory"),
               CrText.T("{=CR_CHAT_MemoryRewritePrompt}From now on {NAME} remembers it in these words. A memory you write is yours: it is never folded away when old memories are condensed.", ("NAME", _npcName)),
               true, true,
               CrText.T("{=CR_COMMON_Confirm}Confirm"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
               words => RewriteSelectedMemory(memory, words), null,
               false, AcceptsWords, "", memory.summary ?? ""));
         }
         catch (Exception ex) { ModLog.Error($"[MEMORY EDIT] rewrite window failed: {ex.GetType().Name}: {ex.Message}"); }
      }

      /// <summary>"Have them forget it": asked once, then the memory is gone.</summary>
      public void ExecuteForgetMemory()
      {
         try
         {
            if (_selectedMemory?.IsOlderDays == true)
            {
               InformationManager.ShowInquiry(new InquiryData(
                  CrText.T("{=CR_CHAT_OlderDaysForgetTitle}Forget the older days?"),
                  CrText.T("{=CR_CHAT_OlderDaysForgetPrompt}{NAME} will no longer remember what these older days held. This cannot be undone.", ("NAME", _npcName)),
                  true, true,
                  CrText.T("{=CR_CHAT_MemoryForgetConfirm}Forget it"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
                  () => ForgetOlderDays(), null), false);

               return;
            }

            NotableEvent memory = _selectedMemory?.Memory;
            if (memory == null || !MemoryEditPolicy.MayForget(EditFacts())) return;

            InformationManager.ShowInquiry(new InquiryData(
               CrText.T("{=CR_CHAT_MemoryForgetTitle}Forget this memory?"),
               CrText.T("{=CR_CHAT_MemoryForgetPrompt}{NAME} will no longer remember it. This cannot be undone.", ("NAME", _npcName)),
               true, true,
               CrText.T("{=CR_CHAT_MemoryForgetConfirm}Forget it"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
               () => ForgetSelectedMemory(memory), null), false);
         }
         catch (Exception ex) { ModLog.Error($"[MEMORY EDIT] forget window failed: {ex.GetType().Name}: {ex.Message}"); }
      }

      /// <summary>"Add a memory": its words, then how many days ago it happened.</summary>
      public void ExecuteAddMemory()
      {
         try
         {
            if (_npcHero == null) return;

            InformationManager.ShowTextInquiry(new TextInquiryData(
               CrText.T("{=CR_CHAT_MemoryAddTitle}Add a memory"),
               CrText.T("{=CR_CHAT_MemoryAddPrompt}What does {NAME} remember of you? Write it as it happened between the two of you. A memory you write is yours: it is never folded away when old memories are condensed.", ("NAME", _npcName)),
               true, true,
               CrText.T("{=CR_COMMON_Next}Next"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
               AskWhenItHappened, null,
               false, AcceptsWords));
         }
         catch (Exception ex) { ModLog.Error($"[MEMORY EDIT] add window failed: {ex.GetType().Name}: {ex.Message}"); }
      }

      /// <summary>Rewrites <paramref name="memory" /> with the player's words; the row stays selected on the rewritten memory.</summary>
      internal NotableEvent RewriteSelectedMemory(NotableEvent memory, string words)
      {
         NpcProfile profile = MainSpeaker().Profile;
         NotableEvent rewritten = PlayerMemoryEdits.Rewrite(NpcMemoryCampaignBehavior.Instance?.Store, profile, memory, words);
         if (rewritten == null) return null;

         var today = (int) CampaignTime.Now.ToDays;
         foreach (MemoryEntryViewModel row in _memories)
         {
            if (!ReferenceEquals(row.Memory, memory) && (row.Memory?.Id == null || row.Memory.Id != rewritten.Id)) continue;

            row.Memory = rewritten;
            row.Summary = Mapping.ShownText.Of(rewritten.summary);
            row.Meta = MemoryMeta(rewritten, today);
         }

         NotifyMemoryPicture();

         return rewritten;
      }

      /// <summary>The older days in a window, to be changed and kept as a memory of the player's own.</summary>
      private void AskToRewriteOlderDays()
      {
         string olderDays = MainSpeaker().Profile?.BackgroundContext;
         if (string.IsNullOrWhiteSpace(olderDays)) return;

         InformationManager.ShowTextInquiry(new TextInquiryData(
            CrText.T("{=CR_CHAT_OlderDaysRewriteTitle}Rewrite the older days"),
            CrText.T("{=CR_CHAT_OlderDaysRewritePrompt}From now on {NAME} remembers these older days in your words. They become a memory of your own, dated to the oldest day they remember, and are never condensed again.", ("NAME", _npcName)),
            true, true,
            CrText.T("{=CR_COMMON_Confirm}Confirm"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
            words => RewriteOlderDays(words), null,
            false, AcceptsWords, "", olderDays));
      }

      /// <summary>The older days become a memory of the player's own in their words; the panel is read again.</summary>
      internal NotableEvent RewriteOlderDays(string words)
      {
         NotableEvent kept = PlayerMemoryEdits.RewriteOlderDays(NpcMemoryCampaignBehavior.Instance?.Store, MainSpeaker().Profile, (int) CampaignTime.Now.ToDays, words);
         if (kept != null) RefreshMemories();

         return kept;
      }

      /// <summary>The character forgets the older days; the panel is read again.</summary>
      internal bool ForgetOlderDays()
      {
         bool gone = PlayerMemoryEdits.ForgetOlderDays(NpcMemoryCampaignBehavior.Instance?.Store, MainSpeaker().Profile);
         if (gone) RefreshMemories();

         return gone;
      }

      /// <summary>The character forgets <paramref name="memory" />; the panel is read again.</summary>
      internal bool ForgetSelectedMemory(NotableEvent memory)
      {
         bool gone = PlayerMemoryEdits.Forget(NpcMemoryCampaignBehavior.Instance?.Store, MainSpeaker().Profile, memory);
         if (gone) RefreshMemories();

         return gone;
      }

      /// <summary>Adds a memory of the player's, <paramref name="daysAgo" /> days back; the panel is read again.</summary>
      internal NotableEvent AddMemoryOfThePlayer(int daysAgo, string words)
      {
         if (_npcHero == null) return null;

         var store = NpcMemoryCampaignBehavior.Instance?.Store;
         NpcProfile profile = MainSpeaker().Profile ?? store?.Get(_npcHero.StringId) ?? Mapping.HeroProfileMapper.FromHero(_npcHero);
         NotableEvent added = PlayerMemoryEdits.Add(store, profile, (int) CampaignTime.Now.ToDays, daysAgo, words);
         if (added != null) RefreshMemories();

         return added;
      }

      /// <summary>The muted line above a memory: its day, then whether it is a secret, then whether the player wrote it.</summary>
      private string MemoryMeta(NotableEvent e, int today, MemoryPanelShow show = MemoryPanelShow.Plain)
      {
         string meta = MemoryDayFormatter.Describe(e.gameDay, today);
         if (show == MemoryPanelShow.MarkedSecret) meta = Join(meta, "secret");
         if (e.IsPlayerWritten) meta = Join(meta, CrText.T("{=CR_CHAT_MemoryYours}written by you"));

         return meta;

         static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : a + " · " + b;
      }

      private void AskWhenItHappened(string words)
      {
         string clean = MemoryEditPolicy.CleanWords(words);
         if (clean == null) return;

         // The second window opens after the first has closed (the engine's text window does not stack two at once).
         MainThreadDispatcher.EnqueueForCampaign(() => InformationManager.ShowTextInquiry(new TextInquiryData(
            CrText.T("{=CR_CHAT_MemoryAddWhenTitle}When was it?"),
            CrText.T("{=CR_CHAT_MemoryAddWhenPrompt}How many days ago did it happen? 0 is today; a year is 84 days."),
            true, true,
            CrText.T("{=CR_CHAT_MemoryAddConfirm}Add it"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
            typed =>
            {
               int? daysAgo = MemoryEditPolicy.ReadDaysAgo(typed);
               if (daysAgo.HasValue) AddMemoryOfThePlayer(daysAgo.Value, clean);
            }, null,
            false, AcceptsDaysAgo, "", "0")));
      }

      private MemoryEditFacts EditFacts()
      {
         NotableEvent memory = _selectedMemory?.Memory;

         return new MemoryEditFacts {
            IsAMemory = memory != null || _selectedMemory?.IsOlderDays == true, Kind = memory?.type ?? NotableEventType.Other,
            FromAnotherMod = MemoryPanelPolicy.IsAnotherMod(memory?.SourceMod)
         };
      }

      private void NotifyMemoryEdits()
      {
         OnPropertyChanged(nameof(IsMemoryRewriteVisible));
         OnPropertyChanged(nameof(IsMemoryForgetVisible));
         OnPropertyChanged(nameof(IsMemoryAddVisible));
      }

      private static Tuple<bool, string> AcceptsWords(string typed)
         => MemoryEditPolicy.CleanWords(typed) != null
            ? Tuple.Create(true, "")
            : Tuple.Create(false, CrText.T("{=CR_CHAT_MemoryNoWords}Write what they remember."));

      private static Tuple<bool, string> AcceptsDaysAgo(string typed)
         => MemoryEditPolicy.ReadDaysAgo(typed).HasValue
            ? Tuple.Create(true, "")
            : Tuple.Create(false, CrText.T("{=CR_CHAT_MemoryDaysAgoBad}A whole number of days, from 0 to {MAX}.", ("MAX", MemoryEditPolicy.MaxDaysAgo.ToString())));
   }
}
