using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// All stats for one enemy type (Crawler, Stalker, ...). Create via
    /// Assets > Create > Horror > Enemy Data. Changes apply the next time you press Play.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyData", menuName = "Horror/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        public string displayName = "Enemy";
        public float maxHealth = 100f;
        [Tooltip("One of those who listened: a hummed tune holds it still for a few seconds.")]
        public bool listens;

        [Header("Movement")]
        public float walkSpeed = 1.2f;
        public float runSpeed = 4f;
        public float acceleration = 10f;
        [Tooltip("Turn speed in degrees per second.")]
        public float angularSpeed = 360f;
        public float agentRadius = 0.35f;
        public float agentHeight = 1.8f;
        [Tooltip("Speed multiplier while the player is looking at it. Below 1 = it slows when watched (and rushes when you look away).")]
        [Range(0f, 1f)] public float watchedSpeedMultiplier = 1f;
        [Tooltip("How directly the player must look at it to count as watching (degrees).")]
        public float watchedAngle = 20f;
        public float watchedRange = 25f;

        [Header("Sight")]
        public float sightRange = 12f;
        [Tooltip("Full width of the vision cone in degrees.")]
        public float sightAngle = 110f;
        [Tooltip("Sight range multiplier when the player stands in the dark (lit areas use full range).")]
        [Range(0f, 1f)] public float darkSightMultiplier = 0.5f;
        [Tooltip("Extra sight range (m) while the player's flashlight is on.")]
        public float flashlightSightBonus = 5f;
        [Tooltip("Sight range multiplier while the player crouches.")]
        [Range(0f, 1f)] public float crouchSightMultiplier = 0.7f;
        [Tooltip("Within this distance it always notices you, cone or not.")]
        public float proximityRadius = 1.5f;
        [Tooltip("Shining the flashlight in its face (within this angle and range) is noticed even from behind its cone.")]
        public bool noticesFlashlightBeam = true;
        public float flashlightNoticeAngle = 12f;
        public float flashlightNoticeRange = 14f;

        [Header("Awareness")]
        [Tooltip("Awareness gained per second while it sees you (faster up close). At 1 it chases.")]
        public float awarenessGain = 1.2f;
        [Tooltip("Awareness lost per second when it can't see you.")]
        public float awarenessDecay = 0.2f;
        [Tooltip("At this awareness, seeing you makes it come and look (investigate) before it is sure.")]
        [Range(0f, 1f)] public float suspiciousAwareness = 0.3f;

        [Tooltip("When it notices you it screams, and everything within this distance comes to look. 0 = keeps it to itself.")]
        public float callForHelpRadius = 0f;

        [Header("Hearing")]
        [Tooltip("Multiplies every noise radius. 1.5 = hears things 50% further away.")]
        public float hearingMultiplier = 1f;
        [Tooltip("Hearing multiplier when a wall is in the way.")]
        [Range(0f, 1f)] public float occludedHearingMultiplier = 0.5f;
        [Tooltip("Noises at least this loud (0 = barely heard, 1 = right next to it) make it run to investigate.")]
        [Range(0f, 1f)] public float urgentNoiseLoudness = 0.5f;
        [Tooltip("Awareness added by a noise at full loudness.")]
        public float noiseAwareness = 0.2f;

        [Header("Behaviour")]
        [Tooltip("Random idle time (seconds) between wanders.")]
        public Vector2 idleTime = new Vector2(2f, 5f);
        [Tooltip("Wanders this far from where it started (if it has no patrol points).")]
        public float wanderRadius = 8f;
        [Tooltip("Seconds it looks around after reaching a noise.")]
        public float investigateLookTime = 3f;
        [Tooltip("Seconds between path updates while chasing.")]
        public float repathInterval = 0.25f;
        [Tooltip("After losing sight it still 'senses' where you went for this long (follows you round corners).")]
        public float trackingGrace = 0.6f;
        [Tooltip("Seconds without seeing you before it gives up the chase and searches.")]
        public float loseSightTime = 4f;
        public float searchDuration = 14f;
        public float searchRadius = 6f;

        [Header("Attack")]
        public float attackRange = 1.5f;
        public float attackDamage = 15f;
        [Tooltip("Seconds from starting the attack to the hit landing (your chance to back off).")]
        public float attackWindup = 0.5f;
        [Tooltip("Seconds after the hit before it can move again.")]
        public float attackRecovery = 0.5f;
        [Tooltip("Extra wait before the next attack.")]
        public float attackCooldown = 0.6f;
        [Tooltip("Full width (degrees) in front of it that the hit covers.")]
        public float attackAngle = 90f;
        [Tooltip("Extra reach beyond attackRange when the hit lands.")]
        public float attackReach = 0.5f;
        [Tooltip("Distance it lunges forward during the windup (0 = none).")]
        public float lungeDistance = 0f;
        public float attackForce = 3f;

        [Header("Doors")]
        [Tooltip("Off: a closed door stops it until somebody else opens it. It only scratches at it.")]
        public bool canOpenDoors = true;
        [Tooltip("Seconds it beats on a closed door before it bursts. 0 = the door's own time.")]
        public float doorBreakTime = 0f;
        [Tooltip("While searching it goes from locker to locker and may open yours.")]
        public bool checksLockers = false;

        [Header("Hit reactions")]
        [Tooltip("A single hit doing at least this much damage staggers it.")]
        public float staggerDamage = 25f;
        public float staggerDuration = 0.5f;
        [Tooltip("Minimum seconds between staggers (so it can't be stun-locked).")]
        public float staggerCooldown = 1.5f;
        [Tooltip("Distance it is knocked back by a stagger.")]
        public float staggerKnockback = 0.4f;

        [Header("Death")]
        [Tooltip("Multiplies the killing hit's force on the ragdoll.")]
        public float deathForceMultiplier = 4f;
        [Tooltip("Seconds before the body is removed. 0 = never.")]
        public float corpseLifetime = 0f;

        [Header("Fear")]
        public float fearRadius = 8f;
        public float fearPerSecond = 12f;
        [Tooltip("Fear multiplier while it is chasing or attacking you.")]
        public float chaseFearMultiplier = 2f;

        [Header("Audio (3D)")]
        public AudioClip[] idleClips;
        [Tooltip("Growls and breath while it hunts or searches. Empty = the idle ones.")]
        public AudioClip[] huntClips;
        public AudioClip[] alertClips;
        public AudioClip[] attackClips;
        public AudioClip[] hurtClips;
        public AudioClip[] deathClips;
        public AudioClip[] footstepClips;
        [Range(0f, 1f)] public float voiceVolume = 1f;
        [Range(0f, 1f)] public float footstepVolume = 0.6f;
        [Tooltip("Random seconds between idle sounds.")]
        public Vector2 idleSoundInterval = new Vector2(4f, 8f);
        [Tooltip("Random seconds between growls while it hunts or searches.")]
        public Vector2 huntSoundInterval = new Vector2(3.5f, 8f);
        [Tooltip("A calm monster further away than this keeps quiet.")]
        public float idleHearDistance = 13f;
        [Tooltip("Minimum seconds between alert screams.")]
        public float alertCooldown = 6f;
        [Tooltip("Metres travelled per footstep sound.")]
        public float stepLength = 1f;
        [Tooltip("Full volume up to this distance.")]
        public float audioMinDistance = 1.5f;
        [Tooltip("Silent beyond this distance.")]
        public float audioMaxDistance = 25f;
    }
}
