using System;
using UnityEngine;

namespace HorrorGame.Story
{
    public enum StoryCue { Begin, Objective, Room, Note, Ending, Scene }

    [Serializable]
    public struct StoryLine
    {
        [Tooltip("Who speaks. Empty = the player's own thoughts (in italics).")]
        public string speaker;
        [TextArea(1, 4)] public string text;
        [Tooltip("Seconds on screen. 0 = as long as it takes to read.")]
        public float seconds;
        public AudioClip clip;
        [Tooltip("Dan's answers: the same words in the voice of the thing that heard them.")]
        public AudioClip echo;
    }

    [Serializable]
    public struct StoryBeat
    {
        [Tooltip("Remembered in the save file, so keep it the same.")]
        public string id;
        public StoryCue cue;
        [Tooltip("The objective's or note's asset name, or the room's name. Unused for Begin.")]
        public string key;
        [Tooltip("Rooms: the level (0-3), as some names exist twice.")]
        public int level;
        public float delay;
        public StoryLine[] lines;
        [Tooltip("Radio calls: said only if the player presses the button to answer.")]
        public StoryLine[] answer;
        [Tooltip("Said at the end, answered or not.")]
        public StoryLine[] after;
        [Tooltip("Something the player answered earlier in this game comes back, in Dan's own voice.")]
        public bool echo;
    }

    /// <summary>Everything that is said during the game, and what sets it off.</summary>
    [CreateAssetMenu(fileName = "Story", menuName = "Horror/Story Script")]
    public class StoryScript : ScriptableObject
    {
        public StoryBeat[] beats = new StoryBeat[0];
    }
}
