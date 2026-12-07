// Code written by Gabriel Mailhot, 11/07/2026.

#region

using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;

#endregion

namespace CalradiaRemembers.Chat
{
    /// <summary>
    ///   The chat's quick-input field, on top of a plain <see cref="EditableTextWidget" />. While it holds focus, Enter
    ///   (or the numpad Enter) sends the message, exactly as clicking Send would (player request); the send guard lives
    ///   in <see cref="ChatViewModel.ExecuteSendMessage" />. Shift+Enter types a paragraph mark instead (Modslave, Discord
    ///   06/12/2026, "format parity"; Gabriel's ruling the same day): the engine's box cannot hold a real line break,
    ///   so the mark stands for one and becomes one when the message is sent
    ///   (<see cref="Logic.Chat.PlayerTextLayoutPolicy.ToSent" />). The review panel on the left shows the text in blocks.
    /// </summary>
    public class ChatInputWidget : EditableTextWidget
    {
        private bool _focused;

        // The field holding the keyboard, so Escape can leave it before it closes the conversation (03/10/2026).
        private static ChatInputWidget _typingIn;

        /// <summary>True while the message field holds the keyboard.</summary>
        internal static bool IsTyping => _typingIn != null;

        /// <summary>Leaves the message field, keeping what was typed.</summary>
        internal static void StopTyping() => _typingIn?.EventManager?.ClearFocus();

        // Set by "Something else..." under a scene's narration (branching tales, 04/10/2026): the field takes the keyboard
        // on its next frame, so the player can write freely at once.
        private static bool _focusWanted;

        /// <summary>Puts the cursor in the message field on the next frame.</summary>
        internal static void RequestFocus() => _focusWanted = true;

        public ChatInputWidget(UIContext context) : base(context)
        {
        }

        protected override void OnGainFocus()
        {
            base.OnGainFocus();
            _focused = true;
            _typingIn = this;
        }

        protected override void OnLoseFocus()
        {
            base.OnLoseFocus();
            _focused = false;
            if (ReferenceEquals(_typingIn, this)) _typingIn = null;
        }

        // A chat closed while the field held the keyboard never loses focus first: drop the reference with the widget.
        protected override void OnDisconnectedFromRoot()
        {
            base.OnDisconnectedFromRoot();
            if (ReferenceEquals(_typingIn, this)) _typingIn = null;
        }

        protected override void OnLateUpdate(float dt)
        {
            base.OnLateUpdate(dt);

            if (_focusWanted && IsVisible && EventManager != null)
            {
                _focusWanted = false;
                EventManager.FocusedWidget = this;
            }

            if (!_focused) return;
            if (!Input.IsKeyPressed(InputKey.Enter) && !Input.IsKeyPressed(InputKey.NumpadEnter)) return;

            if (Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift))
            {
                TypeParagraphMark();

                return;
            }

            ChatManager.ActiveViewModel?.ExecuteSendMessage();
        }

        /// <summary>
        ///   Types the paragraph mark at the cursor, replacing a selection as any typed character would. Internal so the
        ///   self-test can drive the real insertion.
        /// </summary>
        internal void TypeParagraphMark()
        {
            if (_editableText != null && _editableText.SelectedTextBegin != _editableText.SelectedTextEnd)
                DeleteText(_editableText.SelectedTextBegin, _editableText.SelectedTextEnd);

            AppendCharacter(ParagraphMarkForThisFont());
        }

        // The pilcrow, or the bar where the font the game maps in for this language cannot draw one.
        private char ParagraphMarkForThisFont()
        {
            try
            {
                var font = ReadOnlyBrush?.Font ?? Context?.FontFactory?.DefaultFont;
                string mapped = font == null ? null : Context.FontFactory.GetMappedFontForLocalization(font.Name)?.Name;

                return Logic.Chat.PlayerTextLayoutPolicy.MarkForFont(mapped ?? font?.Name);
            }
            catch
            {
                return Logic.Chat.PlayerTextLayoutPolicy.NarrowFontParagraphMark;
            }
        }
    }
}
