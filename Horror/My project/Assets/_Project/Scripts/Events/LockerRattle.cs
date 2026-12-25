using HorrorGame.Interaction;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>Something inside a locker shakes its doors. It is empty when you look.</summary>
    public class LockerRattle : MonoBehaviour, IScarePart
    {
        [SerializeField] private HidingSpot locker;
        [SerializeField] private AudioClip[] clips;

        public void PlayScare() { if (locker != null) locker.Rattle(clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : null); }

        public void SkipScare() { }
    }
}
