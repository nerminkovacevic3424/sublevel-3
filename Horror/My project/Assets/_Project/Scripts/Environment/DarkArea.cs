using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>A part of the mine without any light of its own: other air and fog, and next to no ambient light, while the player is in it.</summary>
    [DefaultExecutionOrder(50)] // after OutdoorArea has decided about the forest
    public class DarkArea : MonoBehaviour
    {
        [SerializeField] private Vector3 size = new Vector3(56f, 20f, 60f);
        [SerializeField] private AtmosphereController atmosphere;
        [SerializeField] private AtmosphereSettings dark;
        [SerializeField] private AtmosphereSettings usual;

        public bool Inside { get; private set; }

        private void LateUpdate()
        {
            AI.PlayerTarget player = AI.PlayerTarget.Current;
            if (player == null) return;
            bool here = new Bounds(transform.position, size).Contains(player.Position);
            if (here == Inside) return;
            Inside = here;
            atmosphere.SetSettings(here ? dark : usual);
        }
    }
}
