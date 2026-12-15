using UnityEngine;

namespace Patchwork
{
    // Anyone you can talk to. The dialogue box asks them for their name, lines and voice.
    public abstract class Npc : MonoBehaviour
    {
        public abstract string DisplayNameText { get; }
        public virtual Color NameColor { get { return new Color(0.62f, 0.27f, 0.3f); } }
        public abstract Vector3 HeadPosition { get; }
        public bool Talking { get; set; }
        // Never cut short, even where the level keeps chats brief (it holds an answer to something).
        public bool KeepWhole;
        // The word on the floating prompt ("Talk" for people, "Read" for a museum plaque).
        public virtual string PromptVerb { get { return "Talk"; } }

        // What they say this time (one card per line).
        public abstract string[] NextLines();
        // One syllable of their voice.
        public abstract void Blip();
        // A syllable for a particular letter of what they're saying (questions go up at the end).
        public virtual void Blip(char letter, bool questionEnd) { Blip(); }
        // When Patch walks up to them.
        public virtual void Greet() { }
        // Called when a chat with them finishes (used to start things like the wedding).
        public virtual void OnTalkEnd() { }
    }
}
