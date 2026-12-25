using System.Collections;
using HorrorGame.AI;
using HorrorGame.Fear;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>A hole drilled into fallen rock: needs dynamite, and air in the tunnel. Light it and get away.</summary>
    public class BlastCharge : Interactable, ISaveable
    {
        [SerializeField] private ItemData dynamite;
        [SerializeField] private PuzzlePanel air;
        [SerializeField] private string noAirMessage = "It smells of gas. A flame would kill me. The fan has to run first.";
        [SerializeField] private string noDynamiteMessage = "Somebody drilled a hole for a charge. There is nothing in it.";
        [SerializeField] private float fuse = 6f;
        [SerializeField] private float radius = 5.5f;
        [SerializeField] private float damage = 60f;
        [SerializeField] private GameObject charge;
        [SerializeField] private GameObject[] rocks = new GameObject[0];
        [SerializeField] private GameObject[] rubble = new GameObject[0];
        [SerializeField] private Light flash;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip fuseClip, blastClip;
        [SerializeField] private UnityEvent onBlast;

        private bool lit;
        public bool Blown { get; private set; }

        private void Awake() => Show();

        public override bool CanInteract(PlayerInteractor who) => !lit && !Blown;

        public override void Interact(PlayerInteractor who)
        {
            if (!who.Inventory.Has(dynamite)) { who.ShowMessage(noDynamiteMessage); return; }
            if (air != null && !air.IsSolved) { who.ShowMessage(noAirMessage); return; }
            who.Inventory.Remove(dynamite);
            StartCoroutine(Burn(who));
        }

        private IEnumerator Burn(PlayerInteractor who)
        {
            lit = true;
            if (charge != null) charge.SetActive(true);
            who.ShowMessage("GET BACK");
            if (source != null && fuseClip != null) source.PlayOneShot(fuseClip);
            yield return new WaitForSeconds(fuse);
            Blown = true;
            Show();
            if (source != null && blastClip != null) { source.Stop(); source.PlayOneShot(blastClip); }
            if (dust != null) dust.Play();
            NoiseSystem.Emit(transform.position, 60f, NoiseKind.Gunshot, gameObject);
            PlayerTarget player = PlayerTarget.Current;
            if (player != null)
            {
                float distance = Vector3.Distance(player.Position, transform.position);
                if (player.TryGetComponent(out PlayerLook look)) look.AddShake(1f);
                if (player.TryGetComponent(out PlayerFear fear)) fear.AddFear(30f);
                Vector3 away = (player.Position - transform.position).normalized;
                if (distance < radius) player.Health.TakeDamage(new Combat.DamageInfo(damage * (1f - distance / radius * 0.7f), player.Center, away, away, 4f, gameObject));
            }
            onBlast?.Invoke();
            if (flash == null) yield break;
            float bright = flash.intensity;
            flash.enabled = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { flash.intensity = bright * (1f - t); yield return null; }
            flash.enabled = false;
            flash.intensity = bright;
        }

        private void Show()
        {
            if (charge != null) charge.SetActive(false);
            foreach (GameObject go in rocks) if (go != null) go.SetActive(!Blown);
            foreach (GameObject go in rubble) if (go != null) go.SetActive(Blown);
            foreach (Collider c in GetComponents<Collider>()) c.enabled = !Blown;
        }

        public string CaptureState() => Blown ? "1" : "0";
        public void RestoreState(string state) { Blown = state == "1"; Show(); }
    }
}
