TRANSLATING CALRADIA REMEMBERS

What can be translated today: the Mod Configuration Menu page (every setting's name, its explanation, the group
names, the buttons and, since 2.8.10, the choices inside drop-down lists). The English file in EN/ is the template; it
lists every text with its id. A choice's id names its setting (CR_MCM_ReplyLength_Short), so "Off" can be translated
differently in each list. Translate a choice's text freely: the mod reads which choice is picked, never its words.

Since 2.9.0 the greetings characters open a conversation with are translatable too: std_CalradiaRemembers_greetings.xml
in EN/. Copy it beside the MCM file and add a second <LanguageFile> line for it in your language_data.xml, as the
English one does. A greeting's id comes from its English words: if a later version rewords a line, it gets a new id
and shows in English until you translate the new one.

Since 2.9.0 the two setup guides (MCM, Wizards: Connection setup, Chat setup and the others) are translatable as well:
std_CalradiaRemembers_setup.xml in EN/, copied and listed the same way. Keep every {NAME} in a line as it is: the
guide fills it in (a model, a cost, the end of a key). The field names its summary shows come from the MCM file.

Since 2.9.1 the written tales (the quests in ModuleData/Quests) are translatable too, for what the player reads: a tale's
title, its journal lines, the choices offered in a scene, the scene's own title, closing and finds, and the popup that
offers the tale. The file is std_CalradiaRemembers_tales.xml in EN/, copied and listed the same way. An id names its tale
and its stage, as in CR_TALE_the_drowned_bridge_Stage_the_request_Journal. Keep every {giver}, {village} and other
{role} in a line: the game puts that character's or place's name there, so you may move it where your sentence needs it.
If a later version rewords a tale, the id stays, and your text then describes the old wording: read the tale again.
What the characters know and say in a tale is written for the language model, and stays English.

Since 2.9.1 everything the mod shows outside the options page is in one main file, std_CalradiaRemembers_text.xml in EN/:
the notices that appear during play, the mod's own windows (chat, council, letters, the setup and offer windows), the
encyclopedia pages it adds, the chat lines that report what an action did, and the refusals. Copy it the same way and
list it in your language_data.xml with its own <LanguageFile> line. Keep every id exactly as it is and every {NAME} in a
line: the mod fills it in (a character, a place, a sum), so you may move it where your sentence needs it. A gendered or
plural form has its own id (a line for a man, a line for a woman, a line for one and a line for several): translate each
one. What the characters write (letters, replies, memories) is written by the language model in the "Reply Language"
chosen in the options, and is in no file.

Since 2.9.2 each version also brings TRANSLATION_DELTA.txt in this folder: only the lines that changed in EN/ since the
previous version (added, reworded under the same id, removed), grouped by file, the added ones ready to paste. A
translation made for the previous version can be brought up to date from it alone, without translating everything again.

To make a translation (example: Simplified Chinese, the game's "CNs" folder):

1. Copy the EN folder and name the copy after the language, for example CNs.
2. In the copy's language_data.xml, copy the whole <LanguageData ...> opening line from the game's own
   Modules/Native/ModuleData/Languages/<language>/language_data.xml: id, name, subtitle_extension, supported_iso
   AND text_processor (leaving text_processor out takes the language's grammar rules away in the whole game). The id
   must be exactly the game's, accents included (Turkish is "Türkçe", French "Français"); save the file as UTF-8.
   Change xml_path to the new folder ("CNs/std_CalradiaRemembers_mcm.xml").
3. In std_CalradiaRemembers_mcm.xml, set the tag language to that same name and translate each text="...". Keep
   every id exactly as it is. A text left out simply shows in English.
4. Keep each explanation short: the menu shows about 250 characters before it cuts the text off.
5. Inside a text, write &quot; for " and &amp; for &. One bare " or & breaks the whole file, and the game skips it
   without a word.
6. Put nothing between the first line (<?xml ... ?>) and <base>: the game reads only the node right after the first
   line, so a comment there makes it load nothing.
7. Restart the game after a change: language files are read at startup.

You can ship a translation as its own small mod (its own ModuleData/Languages folder, the same ids): the game reads
the language files of every loaded module.

Not translatable: the provider names (OpenRouter, NanoGPT...) and the prompt profile names stay as they are, and so do
a few lines still being converted (they show in English until a later version tags them). What characters say follows
the game's language (MCM "Reply Language").
