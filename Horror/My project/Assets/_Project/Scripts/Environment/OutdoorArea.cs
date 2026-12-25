using HorrorGame.Story;
using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>
    /// The forest above the mine. While the picture is taken from inside this box, the moon shines and
    /// the fog is blue night mist; everywhere else the mine's own darkness applies.
    /// </summary>
    public class OutdoorArea : MonoBehaviour
    {
        [SerializeField] private Vector3 size = new Vector3(120f, 60f, 140f);
        [SerializeField] private AtmosphereController atmosphere;
        [SerializeField] private AtmosphereSettings outside;
        [SerializeField] private AtmosphereSettings inside;
        [Tooltip("Switched on only out here: the moon, wind, blinking lights.")]
        [SerializeField] private GameObject[] onlyOutside;

        private Camera player, intro;
        private Color playerBackground, introBackground;
        private bool? isOutside;

        public bool IsOutside => isOutside == true;

        private void Start()
        {
            player = Camera.main;
            if (player != null) playerBackground = player.backgroundColor;
            var sequence = FindAnyObjectByType<IntroSequence>();
            intro = sequence != null ? sequence.View : null;
            if (intro != null) introBackground = intro.backgroundColor;
        }

        private void LateUpdate()
        {
            Camera now = intro != null && intro.enabled ? intro : player;
            if (now == null) return;
            bool here = new Bounds(transform.position, size).Contains(now.transform.position);
            if (isOutside == here) return;
            isOutside = here;
            atmosphere.SetSettings(here ? outside : inside);
            foreach (GameObject go in onlyOutside) if (go != null) go.SetActive(here);
            if (player != null) player.backgroundColor = here ? outside.fogColor : playerBackground;
            if (intro != null) intro.backgroundColor = here ? outside.fogColor : introBackground;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
