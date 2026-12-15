using System.Collections.Generic;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// A screen or modal the navigator can drive. The router asks every registered screen, highest priority first,
    /// whether it is active now (from game state, never from hooks), and the first that is wins the keyboard.
    /// </summary>
    internal abstract class NavScreen
    {
        /// <summary>Identity; a change of key is a screen change (announced).</summary>
        public virtual string Key => GetType().Name;
        public abstract string Name { get; }
        public abstract bool IsActive();
        /// <summary>Fill the sections in meaning order. Called on entry and on every refresh.</summary>
        public abstract void Build(List<NavSection> sections);
        /// <summary>The message the screen shows when it opens (dialog text, a hint), spoken after the name.</summary>
        public virtual string Message() => null;
        /// <summary>Backspace when the focused section has no Back of its own. Return false if nothing happened.</summary>
        public virtual bool Back() => false;
        /// <summary>Extra keys for this screen, checked before navigation keys. Return true when handled.</summary>
        public virtual bool HandleKeys() => false;
        /// <summary>What typing in a field of this screen led to (how many things match a search), said after "done editing".</summary>
        public virtual string TypingResult(TMPro.TMP_InputField field) => null;
        /// <summary>Lines for F1 on this screen (keys specific to it).</summary>
        public virtual List<string> HelpLines() => null;
        /// <summary>Section to focus when entering the screen (key), or null for the first non-empty one.</summary>
        public virtual string DefaultSection() => null;
        /// <summary>Item to focus in the default section when entering (the current choice), or null for the first.</summary>
        public virtual string DefaultItem() => null;
        /// <summary>Called when the screen becomes active / inactive.</summary>
        public virtual void OnEnter() { }
        public virtual void OnExit() { }
        /// <summary>A mod overlay (menu over a screen): closing it returns to the screen below without announcing it again.</summary>
        public virtual bool IsOverlay => false;
        /// <summary>Seconds between rebuilds while active.</summary>
        public virtual float RefreshInterval => 0.25f;
        /// <summary>True while the screen's own state is changing over (a transition): its opening announcement waits.</summary>
        public virtual bool Busy => false;
    }
}
