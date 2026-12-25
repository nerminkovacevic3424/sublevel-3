using UnityEngine;

namespace HorrorGame.Saving
{
    /// <summary>Nothing but a reason to be in the save file: for lights and props that a puzzle switches on or off.</summary>
    public class SavedSwitch : MonoBehaviour, ISaveable
    {
        public string CaptureState() => "";
        public void RestoreState(string state) { }
    }
}
