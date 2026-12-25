using System.Collections.Generic;
using HorrorGame.AI;
using HorrorGame.Lighting;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>Kills every lamp around the player, and the torch, and gives them back afterwards.</summary>
    internal sealed class Blackout
    {
        private readonly List<Light> dark = new List<Light>();

        public void On(Vector3 centre, float radius, float seconds)
        {
            Off();
            foreach (Light l in Object.FindObjectsByType<Light>())
            {
                if (!l.enabled || (l.transform.position - centre).sqrMagnitude > radius * radius) continue;
                if (l.GetComponentInParent<Player.PlayerMotor>() != null) continue;
                l.enabled = false;
                dark.Add(l);
            }
            PlayerTarget player = PlayerTarget.Current;
            var torch = player != null ? player.GetComponentInChildren<Flashlight>() : null;
            if (torch != null) torch.Blackout(seconds);
        }

        public void Off()
        {
            foreach (Light l in dark) if (l != null) l.enabled = true;
            dark.Clear();
        }
    }
}
