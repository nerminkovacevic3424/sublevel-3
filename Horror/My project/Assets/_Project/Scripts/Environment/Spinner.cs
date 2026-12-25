using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>Turns something for as long as this is switched on: a fan, a wheel.</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 0f, 90f);

        private void Update() => target.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
