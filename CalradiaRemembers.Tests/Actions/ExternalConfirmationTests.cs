// Code written by Gabriel Mailhot, 16/12/2026.
// Decides whether another mod's own deed (registered through CrActions.Register, with ExternalActionSpec.ConfirmationQuestion) is asked of the player in the chat
// before it runs, and the words of that question. Wisp'nWisp (Discord, 16/12/2026): "CR, before creating task/quest ask
// you 'do you want to do it, yes/no'. Is this function accessable via API for other functions?" It was not: a
// registered deed ran the moment the model wrote it. Gabriel (16/12/2026) agreed to the door, on the condition that the
// existing contract stays as it is: a mod that registered before this, or registers without a question, is never asked
// about. Its answer feeds ActionConfirmationController.Preprocess: a question queues the deed behind the chat's [Y/n],
// null runs it at once. Wrong one way, a mod's deed that wanted a yes runs without one; wrong the other, every mod
// already shipped suddenly stops the conversation with a question its author never wrote.

#region

using CalradiaRemembers.Logic.Actions;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Actions
{
    [TestFixture]
    public sealed class ExternalConfirmationTests
    {
        // Gabriel (16/12/2026): protect the existing contracts. A mod that set no ConfirmationQuestion (every mod built
        // before 3.0.4) must see its deed run exactly as before, with no question appearing in its players' chat.
        [Test]
        public void GIVEN_a_mod_that_registered_without_a_question_WHEN_its_deed_comes_THEN_the_player_is_not_asked()
        {
            string question = ActionConfirmationPolicy.BuildExternalQuestion(new ExternalConfirmationFacts {
                ActionName = "summon_caravan", NpcName = "Lady Arwa", AsksFirst = false, Question = "Summon the caravan?"
            });

            question.Should().BeNull();
        }

        // Wisp'nWisp's request: the mod writes the question, and the player reads that question in the chat before the
        // deed is done, the same way CR asks before its own tasks.
        [Test]
        public void GIVEN_a_mod_that_asks_first_WHEN_its_deed_comes_THEN_the_player_reads_the_mods_own_question()
        {
            string question = ActionConfirmationPolicy.BuildExternalQuestion(new ExternalConfirmationFacts {
                ActionName = "summon_caravan", NpcName = "Lady Arwa", AsksFirst = true, Question = "  Send a caravan to Pravend for 500 coins?  "
            });

            question.Should().Be("Send a caravan to Pravend for 500 coins?");
        }

        // The chat adds "[Y/n]" itself; a mod that copied CR's own examples and wrote it too must not show it twice.
        [Test]
        public void GIVEN_a_question_that_already_ends_in_Y_n_WHEN_shown_THEN_the_chat_does_not_show_it_twice()
        {
            string question = ActionConfirmationPolicy.BuildExternalQuestion(new ExternalConfirmationFacts {
                ActionName = "summon_caravan", NpcName = "Lady Arwa", AsksFirst = true, Question = "Summon the caravan? [Y/n]"
            });

            question.Should().Be("Summon the caravan?");
        }

        // A mod may need a yes only for some cases (a large sum, a lasting deed): a blank question this time means this
        // deed runs at once, as the mod decided.
        [Test]
        public void GIVEN_a_mod_that_asks_first_but_wrote_no_question_this_time_WHEN_its_deed_comes_THEN_it_runs_without_asking()
        {
            string question = ActionConfirmationPolicy.BuildExternalQuestion(new ExternalConfirmationFacts {
                ActionName = "summon_caravan", NpcName = "Lady Arwa", AsksFirst = true, Question = "   "
            });

            question.Should().BeNull();
        }

        // The mod asked for the player's yes; its question failing must not turn that into a deed done without one. CR
        // asks in its own words instead, naming the character and the deed.
        [Test]
        public void GIVEN_the_mods_question_failed_WHEN_its_deed_comes_THEN_the_player_is_still_asked_in_CRs_words()
        {
            string question = ActionConfirmationPolicy.BuildExternalQuestion(new ExternalConfirmationFacts {
                ActionName = "summon_caravan", NpcName = "Lady Arwa", AsksFirst = true, QuestionFailed = true
            });

            question.Should().Be("Let Lady Arwa carry out summon caravan?");
        }
    }
}
