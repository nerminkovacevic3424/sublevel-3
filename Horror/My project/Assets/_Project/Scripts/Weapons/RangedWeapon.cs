using System.Collections;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Gun: pistol/SMG (one bullet), revolver (a bullet that pierces bodies), shotgun (several
    /// pellets with spread) or flare gun (a physical projectile).
    /// Magazine reloads swap the whole mag at the end, so interrupting one wastes the time
    /// but no ammo. One-at-a-time reloads (shotgun) load shells individually and can be
    /// interrupted by firing. The muzzle flash light briefly lights up the surroundings.
    /// </summary>
    public class RangedWeapon : Weapon
    {
        [SerializeField] private Transform muzzle;
        [Tooltip("Point light at the muzzle, off except for a frame or two per shot.")]
        [SerializeField] private Light muzzleLight;
        [Tooltip("Optional particle burst at the muzzle.")]
        [SerializeField] private ParticleSystem muzzleParticles;

        private const float AutoReloadDelay = 0.15f;

        private Coroutine reloadRoutine;
        private CasingEjector casings; // optional
        private float flashTimer;
        private WaitForSeconds reloadWait;
        private WaitForSeconds reloadStartWait;
        private WaitForSeconds insertWait, endWait, finishWait; // a magazine reload in three parts, so its sounds match the hands

        protected override void SetUp()
        {
            base.SetUp();
            TryGetComponent(out casings);
            reloadWait = new WaitForSeconds(data.reloadTime);
            reloadStartWait = new WaitForSeconds(data.reloadStartDelay);
            float endAt = Mathf.Max(data.reloadInsertAt, data.reloadEndAt);
            insertWait = new WaitForSeconds(data.reloadTime * data.reloadInsertAt);
            endWait = new WaitForSeconds(data.reloadTime * (endAt - data.reloadInsertAt));
            finishWait = new WaitForSeconds(data.reloadTime * (1f - endAt));

            if (muzzleLight != null)
            {
                muzzleLight.enabled = false;
                muzzleLight.color = data.flashColor;
                muzzleLight.range = data.flashRange;
                muzzleLight.shadows = LightShadows.None;
            }
        }

        private void OnDisable()
        {
            CancelReload();
            if (muzzleLight != null) muzzleLight.enabled = false;
            flashTimer = 0f;
        }

        public override void TryFire(bool pressedThisFrame)
        {
            if (!data.automatic && !pressedThisFrame) return;
            if (Time.time < nextFireTime) return;

            if (IsReloading)
            {
                // Shotgun: firing stops the reload if at least one shell is loaded.
                if (data.reloadOneAtATime && LoadedAmmo > 0) CancelReload();
                else return;
            }

            if (LoadedAmmo <= 0)
            {
                if (pressedThisFrame)
                {
                    owner.PlayClip(data.dryFireClip);
                    nextFireTime = Time.time + 0.25f;
                }
                return;
            }

            nextFireTime = Time.time + data.TimeBetweenShots;
            LoadedAmmo--;

            FirePellets();
            StartMuzzleFlash();
            if (rig != null) rig.OnFired();
            if (casings != null) casings.OnFired();
            AddViewKick(new Vector3(0f, 0f, -data.viewKickBack), new Vector3(-data.viewKickRotation, Random.Range(-1f, 1f), 0f));
            owner.OnWeaponFired(this);
        }

        private void FirePellets()
        {
            Transform aim = owner.AimTransform;
            float spread = owner.CurrentSpread(data);

            if (data.kind == WeaponKind.Projectile)
            {
                LaunchProjectile(aim, SpreadDirection(aim, spread));
                return;
            }

            int pellets = Mathf.Max(1, data.pelletsPerShot);
            for (int i = 0; i < pellets; i++)
            {
                Vector3 direction = SpreadDirection(aim, spread);
                if (data.penetration > 0)
                {
                    FirePiercing(aim.position, direction);
                    continue;
                }
                if (Physics.Raycast(aim.position, direction, out RaycastHit hit, data.range, owner.HitMask, QueryTriggerInteraction.Ignore))
                {
                    float falloff = data.damageFalloff.Evaluate(hit.distance / data.range);
                    owner.ProcessHit(hit, direction, data.damage * falloff, data.impactForce, leaveDecal: true);
                }
            }
        }

        // Reused, so piercing shots allocate nothing.
        private readonly RaycastHit[] pierceHits = new RaycastHit[16];
        private readonly Comparer byDistance = new Comparer();

        /// <summary>
        /// A bullet that passes through up to `penetration` bodies (each hitbox of one body counts
        /// once) and stops at the first wall.
        /// </summary>
        private void FirePiercing(Vector3 origin, Vector3 direction)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, pierceHits, data.range, owner.HitMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(pierceHits, 0, count, byDistance);

            float damage = data.damage;
            int bodiesLeft = data.penetration + 1;
            Transform lastBody = null;
            for (int i = 0; i < count && bodiesLeft > 0; i++)
            {
                RaycastHit hit = pierceHits[i];
                var body = hit.collider.GetComponentInParent<Combat.Health>();
                if (body != null && body.transform == lastBody) continue; // second hitbox of the same body
                float falloff = data.damageFalloff.Evaluate(hit.distance / data.range);
                owner.ProcessHit(hit, direction, damage * falloff, data.impactForce, leaveDecal: body == null);
                if (body == null) break; // walls stop it
                lastBody = body.transform;
                bodiesLeft--;
                damage *= 1f - data.penetrationDamageLoss;
            }
        }

        private sealed class Comparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private const float CloseRange = 2.5f;

        private void LaunchProjectile(Transform aim, Vector3 direction)
        {
            if (data.projectilePrefab == null) return;
            Vector3 start = muzzle != null ? muzzle.position : aim.position + aim.forward * 0.5f;
            // Aim from the camera so it goes where the crosshair points, not where the barrel does.
            bool aimed = Physics.Raycast(aim.position, direction, out RaycastHit hit, 200f, owner.HitMask, QueryTriggerInteraction.Ignore);
            Vector3 target = aimed ? hit.point : aim.position + direction * 200f;
            Vector3 toTarget = target - start;
            // Close up the muzzle is beside or past the target and the shot could slip by it:
            // start on the line of sight instead, just short of what the crosshair is on.
            if (aimed && hit.distance < CloseRange)
            {
                start = aim.position + direction * Mathf.Max(0f, hit.distance - 0.3f);
                toTarget = direction;
            }
            Projectile p = Instantiate(data.projectilePrefab, start, Quaternion.LookRotation(toTarget));
            p.Launch(toTarget.normalized * data.projectileSpeed, owner.transform.root.gameObject, data.damage, data.impactForce);
        }

        /// <summary>Random direction inside a cone of the given angle around the aim direction.</summary>
        private static Vector3 SpreadDirection(Transform aim, float spreadDegrees)
        {
            if (spreadDegrees <= 0f) return aim.forward;
            float angle = Random.Range(0f, spreadDegrees) * Mathf.Sqrt(Random.value); // denser in the middle
            float around = Random.Range(0f, 360f);
            Quaternion offset = Quaternion.AngleAxis(around, aim.forward) * Quaternion.AngleAxis(angle, aim.right);
            return offset * aim.forward;
        }

        private void StartMuzzleFlash()
        {
            if (muzzleParticles != null) muzzleParticles.Play(true);
            if (muzzleLight == null) return;
            muzzleLight.enabled = true;
            muzzleLight.intensity = data.flashIntensity;
            flashTimer = data.flashDuration;
        }

        private void Update()
        {
            // Empty magazine: reload by itself after a beat (also after picking up ammo or switching to an empty gun).
            if (LoadedAmmo <= 0 && !IsReloading && owner.CanAutoReload && Time.time >= nextFireTime + AutoReloadDelay)
                TryReload();

            if (flashTimer <= 0f) return;
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) muzzleLight.enabled = false;
            else muzzleLight.intensity = data.flashIntensity * Random.Range(0.6f, 1f);
        }

        public override void TryReload()
        {
            if (!data.UsesAmmo || IsReloading) return;
            if (LoadedAmmo >= data.magazineSize) return;
            if (owner.Ammo.Get(data.ammoType) <= 0) return;

            if (casings != null) casings.OnReloadStarted(data.reloadTime);
            reloadRoutine = StartCoroutine(data.reloadOneAtATime ? ReloadOneAtATime() : ReloadMagazine());
        }

        public override void CancelReload()
        {
            if (!IsReloading) return;
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            IsReloading = false;
            if (casings != null) casings.OnReloadCancelled();
            owner.NotifyStateChanged();
        }

        private IEnumerator ReloadMagazine()
        {
            IsReloading = true;
            owner.NotifyStateChanged();
            owner.PlayClip(data.reloadStartClip);

            yield return insertWait;
            owner.PlayClip(data.reloadInsertClip);
            yield return endWait;
            owner.PlayClip(data.reloadEndClip);
            yield return finishWait;

            int taken = owner.Ammo.Take(data.ammoType, data.magazineSize - LoadedAmmo);
            LoadedAmmo += taken;
            FinishReload();
        }

        private IEnumerator ReloadOneAtATime()
        {
            IsReloading = true;
            owner.NotifyStateChanged();
            owner.PlayClip(data.reloadStartClip);

            yield return reloadStartWait;

            while (LoadedAmmo < data.magazineSize && owner.Ammo.Get(data.ammoType) > 0)
            {
                yield return reloadWait;
                if (owner.Ammo.Take(data.ammoType, 1) == 1)
                {
                    LoadedAmmo++;
                    owner.PlayClip(data.reloadInsertClip);
                    owner.NotifyStateChanged();
                }
            }

            owner.PlayClip(data.reloadEndClip);
            FinishReload();
        }

        private void FinishReload()
        {
            IsReloading = false;
            reloadRoutine = null;
            owner.NotifyStateChanged();
        }
    }
}
