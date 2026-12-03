// Code written by Gabriel Mailhot, 30/10/2026.
// The letter box window's view model (Gabriel, 30/10/2026): one row per waiting letter, by order of arrival, with the
// urgent mark, the ribbon, an Open and a Throw away; one row per silenced subject, with Accept again. Throwing an urgent
// letter asks twice and says why: what it announces is unchanged.

#region

using System;
using System.Collections.Generic;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Letters;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Letters
{
   /// <summary>View model for the letter box window.</summary>
   public sealed class LetterBoxViewModel : ViewModel
   {
      public Action OnCloseRequested;

      private MBBindingList<LetterBoxRowViewModel> _letters = new();
      private MBBindingList<SilencedSubjectRowViewModel> _silenced = new();
      private bool _isEmpty;
      private bool _hasSilenced;
      private string _title = "";

      public LetterBoxViewModel() => Refresh();

      [DataSourceProperty] public string CloseButtonText => CrText.T("{=CR_COMMON_Close}Close");

      /// <summary>Gabriel's painted panel (31/10/2026): the parchment, its frame, banner, seal and border.</summary>
      [DataSourceProperty] public string PanelImagePath => Image("cr_mailbox_panel.jpg");

      /// <summary>One of the letter box's pictures, in the module's GUI/Images.</summary>
      internal static string Image(string file) => System.IO.Path.Combine(CalradiaRemembers.Paths.ModulePaths.Root, "GUI", "Images", file);

      [DataSourceProperty] public string EmptyText => CrText.T("{=CR_LETTER_BoxEmpty}No letter waits. When a courier brings one, you will hear it, and it will wait here.");

      [DataSourceProperty] public string SilencedTitle => CrText.T("{=CR_LETTER_BoxSilencedTitle}Subjects you asked not to hear of again");

      /// <summary>The heading brush, swapped to its Cyrillic-safe sibling as in the letter window.</summary>
      [DataSourceProperty] public string HeadingBrush => LetterFontResolver.Resolve("CR.Letter.Heading", "CR.Letter.Heading.Plain");

      /// <summary>The body brush, the same rule.</summary>
      [DataSourceProperty] public string BodyBrush => LetterFontResolver.Resolve("CR.Letter.Body", "CR.Letter.Body.Plain");

      [DataSourceProperty]
      public MBBindingList<LetterBoxRowViewModel> Letters
      {
         get => _letters;
         set { if (_letters == value) return; _letters = value; OnPropertyChangedWithValue(value); }
      }

      [DataSourceProperty]
      public MBBindingList<SilencedSubjectRowViewModel> Silenced
      {
         get => _silenced;
         set { if (_silenced == value) return; _silenced = value; OnPropertyChangedWithValue(value); }
      }

      [DataSourceProperty]
      public bool IsEmpty
      {
         get => _isEmpty;
         set { if (_isEmpty == value) return; _isEmpty = value; OnPropertyChangedWithValue(value); }
      }

      [DataSourceProperty]
      public bool HasSilenced
      {
         get => _hasSilenced;
         set { if (_hasSilenced == value) return; _hasSilenced = value; OnPropertyChangedWithValue(value); }
      }

      [DataSourceProperty]
      public string Title
      {
         get => _title;
         set { if (_title == value) return; _title = value; OnPropertyChangedWithValue(value); }
      }

      /// <summary>Re-reads what waits and what is silenced (after an arrival, an open, a throw, an undo).</summary>
      public void Refresh()
      {
         int today = (int)CampaignTime.Now.ToDays;
         var letters = new MBBindingList<LetterBoxRowViewModel>();
         foreach (BoxedLetter b in LetterBox.Waiting()) letters.Add(new LetterBoxRowViewModel(b, today, this));

         var silenced = new MBBindingList<SilencedSubjectRowViewModel>();
         var store = NpcMemoryCampaignBehavior.Instance?.Store;
         if (store != null)
            foreach (string id in store.ListIds())
            {
               NpcProfile p = store.Get(id);
               if (p?.SilencedLetterSubjects == null) continue;
               foreach (string subject in new List<string>(p.SilencedLetterSubjects)) silenced.Add(new SilencedSubjectRowViewModel(p, subject, this));
            }

         Letters = letters;
         Silenced = silenced;
         IsEmpty = letters.Count == 0;
         HasSilenced = silenced.Count > 0;
         Title = letters.Count == 0
            ? CrText.T("{=CR_LETTER_BoxTitle}Letter box")
            : letters.Count == 1
               ? CrText.T("{=CR_LETTER_BoxTitleOne}Letter box: one letter waits")
               : CrText.T("{=CR_LETTER_BoxTitleMany}Letter box: {COUNT} letters wait", ("COUNT", letters.Count));
      }

      public void ExecuteClose() => OnCloseRequested?.Invoke();
   }

   /// <summary>One waiting letter in the box.</summary>
   public sealed class LetterBoxRowViewModel : ViewModel
   {
      private readonly BoxedLetter _boxed;
      private readonly LetterBoxViewModel _owner;
      private bool _confirmingThrow;

      public LetterBoxRowViewModel(BoxedLetter boxed, int today, LetterBoxViewModel owner)
      {
         _boxed = boxed;
         _owner = owner;
         int days = Math.Max(0, today - boxed.Letter.EffectiveDeliveredDay);
         string subject = LetterSubjectText.Label(LetterBoxPolicy.SubjectOf(boxed.Letter.Reason) ?? "a reply");
         Line = days == 0
            ? CrText.T("{=CR_LETTER_BoxArrivedToday}{SUBJECT}, arrived today", ("SUBJECT", subject))
            : days == 1
               ? CrText.T("{=CR_LETTER_BoxArrivedYesterday}{SUBJECT}, arrived yesterday", ("SUBJECT", subject))
               : CrText.T("{=CR_LETTER_BoxArrivedDaysAgo}{SUBJECT}, arrived {DAYS} days ago", ("SUBJECT", subject), ("DAYS", days));
      }

      /// <summary>The heading and body brushes, as on the box itself (an item template binds its own row).</summary>
      [DataSourceProperty] public string HeadingBrush => LetterFontResolver.Resolve("CR.Letter.Heading", "CR.Letter.Heading.Plain");

      [DataSourceProperty] public string BodyBrush => LetterFontResolver.Resolve("CR.Letter.Body", "CR.Letter.Body.Plain");

      [DataSourceProperty] public string SenderName => _boxed.Sender?.Name ?? _boxed.Letter.SenderName ?? "";

      [DataSourceProperty] public string Line { get; }

      [DataSourceProperty] public bool IsUrgent => _boxed.Urgent;

      [DataSourceProperty] public bool IsAwaited => _boxed.Awaited;

      [DataSourceProperty] public string UrgentText => CrText.T("{=CR_LETTER_BoxUrgent}URGENT");

      [DataSourceProperty] public string RibbonImagePath => LetterBoxViewModel.Image("cr_ribbon.png");

      [DataSourceProperty] public string EnvelopeImagePath => LetterBoxViewModel.Image("cr_mailbox_envelope.png");

      [DataSourceProperty] public string OpenImagePath => LetterBoxViewModel.Image("cr_mailbox_open.png");

      [DataSourceProperty] public string ThrowImagePath => LetterBoxViewModel.Image("cr_mailbox_throw.png");

      [DataSourceProperty] public string OpenText => CrText.T("{=CR_LETTER_BoxOpen}Open");

      [DataSourceProperty] public string ThrowText => _confirmingThrow ? CrText.T("{=CR_LETTER_BoxThrowAnyway}Throw anyway") : CrText.T("{=CR_LETTER_BoxThrowAway}Throw away");

      /// <summary>Shown on the first click on an urgent letter's Throw away (Gabriel: urgent letters may be thrown, with a warning).</summary>
      [DataSourceProperty] public bool ShowThrowWarning => _confirmingThrow;

      [DataSourceProperty] public string ThrowWarning => CrText.T("{=CR_LETTER_BoxThrowWarning}Throwing this letter away changes nothing of what it announces.");

      public void ExecuteOpen() => LetterBoxWindow.Read(_boxed);

      public void ExecuteThrow()
      {
         if (_boxed.Urgent && !_confirmingThrow)
         {
            _confirmingThrow = true;
            OnPropertyChanged(nameof(ThrowText));
            OnPropertyChanged(nameof(ShowThrowWarning));

            return;
         }

         LetterBox.Throw(_boxed); // the box refreshes on LetterBox.Changed
      }
   }

   /// <summary>One subject the player silenced from one correspondent.</summary>
   public sealed class SilencedSubjectRowViewModel : ViewModel
   {
      private readonly NpcProfile _sender;
      private readonly string _subject;
      private readonly LetterBoxViewModel _owner;

      public SilencedSubjectRowViewModel(NpcProfile sender, string subject, LetterBoxViewModel owner)
      {
         _sender = sender;
         _subject = subject;
         _owner = owner;
      }

      /// <summary>The heading and body brushes, as on the box itself (an item template binds its own row).</summary>
      [DataSourceProperty] public string HeadingBrush => LetterFontResolver.Resolve("CR.Letter.Heading", "CR.Letter.Heading.Plain");

      [DataSourceProperty] public string BodyBrush => LetterFontResolver.Resolve("CR.Letter.Body", "CR.Letter.Body.Plain");

      [DataSourceProperty] public string Line => CrText.T("{=CR_LETTER_BoxSilencedLine}{NAME}: {SUBJECT}", ("NAME", _sender?.Name), ("SUBJECT", LetterSubjectText.Label(_subject)));

      [DataSourceProperty] public string UndoText => CrText.T("{=CR_LETTER_BoxAcceptAgain}Accept again");

      [DataSourceProperty] public string SilencedImagePath => LetterBoxViewModel.Image("cr_mailbox_silenced.png");

      [DataSourceProperty] public string UndoImagePath => LetterBoxViewModel.Image("cr_mailbox_accept_again.png");

      public void ExecuteUndo()
      {
         LetterBox.Unsilence(_sender, _subject);
         _owner?.Refresh();
      }
   }

   /// <summary>
   ///   The subject of a letter as the player reads it in the box. The subject KEYS ("war_duty") are what a silenced list
   ///   stores, so they stay as they are; only the label shown is translated. A key not listed here falls back to
   ///   LetterBoxPolicy.SubjectLabel (a new subject shows its English until it gets an id).
   /// </summary>
   internal static class LetterSubjectText
   {
      internal static string Label(string subject)
      {
         switch (subject)
         {
            case "a reply": return CrText.T("{=CR_LETTER_SubjectReply}a reply");
            case "congratulations": return CrText.T("{=CR_LETTER_SubjectCongratulations}congratulations");
            case "romance": return CrText.T("{=CR_LETTER_SubjectRomance}romance");
            case "spouse": return CrText.T("{=CR_LETTER_SubjectSpouse}spouse");
            case "divorce": return CrText.T("{=CR_LETTER_SubjectDivorce}divorce");
            case "marriage": return CrText.T("{=CR_LETTER_SubjectMarriage}marriage");
            case "news": return CrText.T("{=CR_LETTER_SubjectNews}news");
            case "friendship": return CrText.T("{=CR_LETTER_SubjectFriendship}friendship");
            case "hostility": return CrText.T("{=CR_LETTER_SubjectHostility}hostility");
            case "farewell": return CrText.T("{=CR_LETTER_SubjectFarewell}farewell");
            case "patrol": return CrText.T("{=CR_LETTER_SubjectPatrol}patrol");
            case "jealousy": return CrText.T("{=CR_LETTER_SubjectJealousy}jealousy");
            case "war_duty": return CrText.T("{=CR_LETTER_SubjectWarDuty}war duty");
            case "offers": return CrText.T("{=CR_LETTER_SubjectOffers}offers");
            case "children": return CrText.T("{=CR_LETTER_SubjectChildren}children");
            case "dark_dealings": return CrText.T("{=CR_LETTER_SubjectDarkDealings}dark dealings");
            case "requests": return CrText.T("{=CR_LETTER_SubjectRequests}requests");
            case "pleas": return CrText.T("{=CR_LETTER_SubjectPleas}pleas");
            case "reproaches": return CrText.T("{=CR_LETTER_SubjectReproaches}reproaches");
            case "spared_villages": return CrText.T("{=CR_LETTER_SubjectSparedVillages}spared villages");
            default: return LetterBoxPolicy.SubjectLabel(subject);
         }
      }
   }
}
