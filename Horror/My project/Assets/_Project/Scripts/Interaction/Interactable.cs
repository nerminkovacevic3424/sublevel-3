using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Base for anything the player can use with E: doors, pickups, notes, switches.
    /// Needs a (non-trigger) collider on itself or a child so the player's look ray can hit it.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Shown on screen as  [E]  <prompt>.")]
        [SerializeField] protected string prompt = "Use";

        /// <summary>Text for the on-screen prompt. Keep it cached: it is read every frame while looked at.</summary>
        public virtual string GetPrompt(PlayerInteractor who) => prompt;

        /// <summary>False hides the prompt (e.g. already used).</summary>
        public virtual bool CanInteract(PlayerInteractor who) => true;

        public abstract void Interact(PlayerInteractor who);
    }
}
