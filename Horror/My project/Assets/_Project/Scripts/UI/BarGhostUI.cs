using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>A pale copy of a bar that lags behind when it drops, so you see how much a hit cost.</summary>
    public class BarGhostUI : MonoBehaviour
    {
        [SerializeField] private Image bar;
        [SerializeField] private Image ghost;
        [SerializeField] private float delay = 0.5f;
        [SerializeField] private float speed = 0.45f;

        private float wait, last = 1f;

        private void Update()
        {
            if (bar.fillAmount < last - 0.0001f) wait = delay;
            last = bar.fillAmount;
            if (ghost.fillAmount <= last) { ghost.fillAmount = last; return; }
            wait -= Time.deltaTime;
            if (wait <= 0f) ghost.fillAmount = Mathf.MoveTowards(ghost.fillAmount, last, speed * Time.deltaTime);
        }
    }
}
