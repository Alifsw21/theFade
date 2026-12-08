using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine;

public class ColorCoreLevel : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private ColorCoreManager inventory;
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform checkpoint;
    [SerializeField] private Transform altar;
    [SerializeField] private SpriteRenderer altarRenderer;
    [SerializeField] private Sprite steppingStone;
    [SerializeField] private Transform ruins;
    [SerializeField] private MeshRenderer river;
    private MaterialPropertyBlock riverColor;
    // The guardian always carries the third fragment.
    private int remainingEnemyCores = RequiredCores - 1;
    private Material restoredScenery;
    private float restoredAt;
    private float altarChannel;
    [SerializeField] private SpriteRenderer guardian;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] slamFrames;
    [SerializeField] private Sprite[] guardianShotFrames;
    [SerializeField] private Sprite defeatedFrame;
    [SerializeField] private TMP_Text objective;

    [Header("Combat audio")]
    [SerializeField] private AudioClip hueSlash;
    [SerializeField] private AudioClip hueHurt;
    [SerializeField] private AudioClip hueDeath;
    [SerializeField] private AudioClip guardianSlam;
    [SerializeField] private AudioClip guardianWave;
    private AudioSource combatAudio;

    private const float DropHeight = .38f;
    private const float PickupRadius = 1f;
    private TextMeshPro pickupPrompt;
    private const int GuardianHitPoints = 5;
    private const float Windup = 0.95f;
    private const float Recovery = 1.35f;
    private int health = GuardianHitPoints;
    private const float SlamReach = 2.6f;
    private Vector3 guardianHome;
    [SerializeField] private HealthBar guardianBar;
    [SerializeField] private GameObject restoredCore;
    [SerializeField] private Transform drops, projectiles;
    private float phaseTime;
    private bool windingUp;
    private bool rangedGuardianAttack;
    private float nextGuardianShot;
    private float shotDirection;
    private int groundMask;
    private readonly List<Shot> shots = new List<Shot>();

    private class Shot
    {
        public SpriteRenderer sprite;
        public Vector2 velocity;
        public float damage;
        public float expires;
    }
    private bool hitThisOpening;
    public const int RequiredCores = 3;
    private bool HasAllCores => inventory.Count >= RequiredCores || complete;
    private Vector2 respawnPoint;
    private bool complete;

    [System.Serializable]
    private class Encounter
    {
        public SpriteRenderer actor;
        public HealthBar bar;
        public bool ranged;
        public float speed;
        public int health;
        public Sprite[] frames;
        public Sprite[] attackFrames;
        public AudioClip attackSound;
    }

    [SerializeField] private Encounter[] encounters;
    [SerializeField] private Sprite healthPickup;
    [SerializeField] private Sprite armorPickup;
    [SerializeField] private ColorCore corePrefab;
    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<SpriteRenderer> pickups = new List<SpriteRenderer>();

    private class Enemy
    {
        public SpriteRenderer renderer;
        public HealthBar bar;
        public Encounter encounter;
        public int health;
        public float home;
        public float leftEdge;
        public float rightEdge;
        public float nextAttack;
        public float attackStarted = -1f;
        public bool impactPlayed;
        public Vector2 direction;
        public float lastHit = -1f;
    }

    [System.Serializable]
    private sealed class HealthBar
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private GameObject track;

        public void SetHealth(int remaining, int maxHealth)
        {
            float fraction = Mathf.Clamp01((float)remaining / maxHealth);
            fill.anchorMax = new Vector2(Mathf.Lerp(.025f, .975f, fraction), .83f);
            track.SetActive(remaining > 0);
        }
    }

    private void Awake()
    {
        combatAudio = GetComponent<AudioSource>();
    }

    private void Start()
    {
        groundMask = LayerMask.GetMask("Ground");
        respawnPoint = startPoint.position;
        guardianHome = guardian.transform.position;
        foreach (Encounter encounter in encounters)
        {
            var sprite = encounter.actor;
            var position = sprite.transform.position;
            var ground = Physics2D.Raycast((Vector2)position + Vector2.up * 2f, Vector2.down, 8f, groundMask);
            Bounds bank = ground.collider ? ground.collider.bounds : sprite.bounds;
            float inset = sprite.bounds.extents.x;
            enemies.Add(new Enemy
            {
                renderer = sprite,
                encounter = encounter,
                health = encounter.health,
                home = position.x,
                leftEdge = bank.min.x + inset,
                rightEdge = bank.max.x - inset,
                bar = encounter.bar
            });
        }
    }

    private void RestoreAltar()
    {
        inventory.ChangeColorCore(-RequiredCores);
        restoredCore.SetActive(true);
        var fadedMaterial = altarRenderer.sharedMaterial;
        restoredScenery = new Material(fadedMaterial);
        restoredScenery.SetFloat("_AltarX", altar.position.x);
        restoredScenery.SetFloat("_ReturnRadius", 0f);
        foreach (var scenery in ruins.GetComponentsInChildren<Renderer>())
            if (scenery.sharedMaterial == fadedMaterial)
                scenery.sharedMaterial = restoredScenery;
        riverColor = new MaterialPropertyBlock();
        riverColor.SetFloat("_AltarX", altar.position.x);
        restoredAt = Time.time;
        complete = true;
        objective.text = "LEVEL SELESAI\nWarna Lembah Abu kembali.";
    }

    private void OnDestroy()
    {
        if (restoredScenery) Destroy(restoredScenery);
    }

    private SpriteRenderer Place(string label, Sprite sprite, float x, float y, Transform parent)
    {
        var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.position = new Vector3(x, y);
        renderer.sharedMaterial = guardian.sharedMaterial;
        renderer.sortingOrder = 5;
        renderer.sprite = sprite;
        return renderer;
    }

    private void Attack()
    {
        combatAudio.PlayOneShot(hueSlash, .67f);
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            Vector2 delta = player.transform.position - enemy.renderer.transform.position;
            if (Mathf.Abs(delta.x) > 1.35f || Mathf.Abs(delta.y) > 1f || Time.time - enemy.lastHit < .35f)
                continue;
            enemy.lastHit = Time.time;
            enemy.health--;
            enemy.bar.SetHealth(enemy.health, enemy.encounter.health);
            if (enemy.health == 0)
            {
                Vector3 drop = enemy.renderer.transform.position;
                if (Random.value < .40f)
                    DropSupply("Health", healthPickup, GroundDrop(drop, -.46f));
                if (Random.value < .24f)
                    DropSupply("Armor", armorPickup, GroundDrop(drop, .46f));
                // Sampling without replacement guarantees the outstanding drops on the last eligible kills.
                if (Random.Range(0, enemies.Count) < remainingEnemyCores)
                {
                    remainingEnemyCores--;
                    DropCore(drop);
                }
                Destroy(enemy.renderer.gameObject);
                enemies.RemoveAt(i);
            }
            return;
        }
        HitGuardian();
    }

    private Vector2 GroundDrop(Vector2 origin, float offset)
    {
        var probe = origin + Vector2.up * .3f;
        var hit = Physics2D.Raycast(probe + Vector2.right * offset, Vector2.down, 4f, groundMask);
        if (!hit) hit = Physics2D.Raycast(probe, Vector2.down, 4f, groundMask);
        return hit ? hit.point + Vector2.up * .28f : origin;
    }

    private void DropCore(Vector2 origin)
    {
        var core = Instantiate(corePrefab, GroundDrop(origin, 0f), Quaternion.identity, drops);
        var art = core.GetComponent<SpriteRenderer>();
        art.sharedMaterial = guardian.sharedMaterial;
        RegisterDrop(art, 38);
    }

    private void DropSupply(string label, Sprite sprite, Vector2 position)
    {
        var art = Place(label, sprite, position.x, position.y, drops);
        RegisterDrop(art, sprite == armorPickup ? 36 : 38);
    }

    // The 40 px cells include transparent padding. Match the opaque artwork height.
    private void RegisterDrop(SpriteRenderer art, int artworkPixels)
    {
        art.transform.localScale = Vector3.one * (DropHeight * art.sprite.pixelsPerUnit / artworkPixels);
        art.sortingOrder = 10;
        pickups.Add(art);
    }

    private void UpdatePickups(Vector2 position, bool pressed)
    {
        SpriteRenderer nearest = null;
        float best = PickupRadius * PickupRadius;
        foreach (var item in pickups)
        {
            if (item.sprite == healthPickup && player.Health >= PlayerMovement.MaxHealth) continue;
            float distance = ((Vector2)item.transform.position - position).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = item;
        }

        if (!nearest)
        {
            if (pickupPrompt) pickupPrompt.gameObject.SetActive(false);
            return;
        }
        if (!pickupPrompt)
        {
            var label = new GameObject("Petunjuk ambil - E", typeof(TextMeshPro));
            label.transform.SetParent(drops, false);
            pickupPrompt = label.GetComponent<TextMeshPro>();
            pickupPrompt.font = objective.font;
            pickupPrompt.fontSize = 2.7f;
            pickupPrompt.fontStyle = FontStyles.Bold;
            pickupPrompt.alignment = TextAlignmentOptions.Center;
            pickupPrompt.rectTransform.sizeDelta = new Vector2(.6f, .4f);
            pickupPrompt.text = "<mark=#241C2EFF> E </mark>";
            pickupPrompt.sortingOrder = 20;
        }
        pickupPrompt.transform.position = nearest.transform.position + Vector3.up * .42f;
        pickupPrompt.gameObject.SetActive(true);
        if (!pressed) return;

        if (nearest.TryGetComponent<ColorCore>(out var core))
            core.Collect(inventory);
        else if (!player.CollectSupply(nearest.sprite == armorPickup))
            return;

        pickups.Remove(nearest);
        Destroy(nearest.gameObject);
        pickupPrompt.gameObject.SetActive(false);
    }

    private void FireShot(Vector2 origin, Vector2 direction, bool fromGuardian)
    {
        var sprite = Place(fromGuardian ? "Gelombang batu" : "Duri abu", steppingStone, origin.x, origin.y, projectiles);
        sprite.color = fromGuardian ? new Color(1f, .67f, .36f) : new Color(.85f, .72f, 1f);
        sprite.transform.right = direction;
        sprite.transform.localScale = fromGuardian ? new Vector3(.75f, .36f, 1f) : new Vector3(.42f, .15f, 1f);
        shots.Add(new Shot { sprite = sprite, velocity = direction * (fromGuardian ? 4.6f : 3.5f),
            damage = fromGuardian ? 1.5f : .5f, expires = Time.time + 2.2f });
    }

    private void UpdateShots(Vector2 playerPosition)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            Vector2 start = shot.sprite.transform.position;
            Vector2 end = start + shot.velocity * Time.deltaTime;
            var wall = Physics2D.Linecast(start, end, groundMask);
            if (wall) end = wall.point;
            Vector2 path = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(playerPosition - start, path) / Mathf.Max(.000001f, path.sqrMagnitude));
            bool hit = Vector2.Distance(start + t * path, playerPosition) < .39f;
            if (hit) player.TakeDamage(shot.damage);
            if (hit || wall || Time.time >= shot.expires)
            {
                Destroy(shot.sprite.gameObject);
                shots.RemoveAt(i);
            }
            else shot.sprite.transform.position = end;
        }
    }

    private bool AnimateAttack(Enemy enemy, Vector2 target)
    {
        var sprite = enemy.renderer;
        Vector2 origin = sprite.transform.position;
        Vector2 offset = target - origin;
        bool ranged = enemy.encounter.ranged;
        if (enemy.attackStarted < 0f)
        {
            if (Time.time < enemy.nextAttack || offset.sqrMagnitude > (ranged ? 28f : .85f * .85f))
                return false;
            if (ranged && (offset.sqrMagnitude < .3f || Physics2D.Linecast(origin, target, groundMask)))
                return false;
            enemy.attackStarted = Time.time;
            enemy.direction = offset.normalized;
            enemy.impactPlayed = false;
            sprite.flipX = offset.x < 0f;
        }

        float elapsed = Time.time - enemy.attackStarted;
        float windup = ranged ? .8f : .32f;
        const float followThrough = .32f;
        var frames = enemy.encounter.attackFrames;
        int impact = frames.Length / 2;
        int frame = elapsed < windup ? (int)(impact * elapsed / windup) :
            impact + (int)((frames.Length - impact) * (elapsed - windup) / followThrough);
        sprite.sprite = frames[Mathf.Min(frame, frames.Length - 1)];
        if (!enemy.impactPlayed && elapsed >= windup)
        {
            enemy.impactPlayed = true;
            combatAudio.PlayOneShot(enemy.encounter.attackSound, .62f);
            if (ranged) FireShot(origin, enemy.direction, false);
            else if (offset.sqrMagnitude < .98f * .98f) player.TakeDamage(.5f);
        }
        if (elapsed >= windup + followThrough)
        {
            enemy.attackStarted = -1f;
            enemy.nextAttack = Time.time + (ranged ? 1.88f : .5f);
        }
        return true;
    }

    private void UpdateEnemies(Vector2 position)
    {
        foreach (Enemy enemy in enemies)
        {
            var sprite = enemy.renderer;
            sprite.sprite = enemy.encounter.frames[(int)(Time.time * 8) % enemy.encounter.frames.Length];
            sprite.color = Time.time - enemy.lastHit < .18f ? Color.red : Color.white;
            if (AnimateAttack(enemy, position)) continue;
            if (enemy.encounter.ranged)
            {
                sprite.flipX = position.x < sprite.transform.position.x;
                continue;
            }
            var next = sprite.transform.position;
            bool inSight = Mathf.Abs(position.x - next.x) < 5f && Mathf.Abs(position.y - next.y) < 2.5f;
            float target = inSight ? Mathf.Clamp(position.x, enemy.leftEdge, enemy.rightEdge) : enemy.home;
            if (Mathf.Abs(target - next.x) > .04f)
                sprite.flipX = target < next.x;
            next.x = Mathf.MoveTowards(next.x, target, enemy.encounter.speed * Time.deltaTime);
            sprite.transform.position = next;
        }
    }

    private void OnEnable()
    {
        player.Attacked += Attack;
        player.HealthLost += PlayHurt;
        player.Died += PlayDeath;
    }

    private void OnDisable()
    {
        if (pickupPrompt) pickupPrompt.gameObject.SetActive(false);
        player.Attacked -= Attack;
        player.HealthLost -= PlayHurt;
        player.Died -= PlayDeath;
    }

    private void PlayHurt() => combatAudio.PlayOneShot(hueHurt, .7f);
    private void PlayDeath() => combatAudio.PlayOneShot(hueDeath, .85f);

    private void FixedUpdate()
    {
        if (!player.TryRecoverFromFall(respawnPoint) || player.IsDead)
            return;

        foreach (var shot in shots) Destroy(shot.sprite.gameObject);
        shots.Clear();
        guardian.transform.position = guardianHome;
        ResetGuardianAttack();
    }

    private void Update()
    {
        if (player.IsDead) return;
        Vector2 position = player.transform.position;
        UpdateShots(position);
        UpdateEnemies(position);
        if (player.IsDead) return;
        UpdatePickups(position, Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
        if (player.IsStanding)
        {
            if (position.x >= checkpoint.position.x) respawnPoint = checkpoint.position;
            else if (position.x >= 73f && position.x < 79f && respawnPoint.x < 73f)
                respawnPoint = new Vector2(73f, .49f);
            else if (position.x >= 56f && position.x < 62f && respawnPoint.x < 56f)
                respawnPoint = new Vector2(56f, 1.49f);
            else if (position.x >= 41f && position.x < 53f && respawnPoint.x < 41f)
                respawnPoint = new Vector2(41f, .49f);
            else if (position.x >= 28f && position.x < 34f && respawnPoint.x < 28f)
                respawnPoint = new Vector2(28f, .49f);
            else if (position.x >= 11f && position.x < 17f && respawnPoint.x < 11f)
                respawnPoint = new Vector2(11f, 1.49f);
        }

        bool nearAltar = Vector2.Distance(position, altar.position) < 1.35f;
        if (!complete && HasAllCores && health == 0)
        {
            altarChannel = nearAltar ? altarChannel + Time.deltaTime : 0f;
            altarRenderer.color = Color.Lerp(Color.white, Color.green, altarChannel);
            if (altarChannel >= .85f) RestoreAltar();
        }

        bool fighting = health > 0 && position.x >= checkpoint.position.x - 1f &&
            position.y >= -.1f;
        if (health > 0)
            UpdateGuardian(position, fighting);

        if (complete)
        {
            float radius = Mathf.Min(altar.position.x - startPoint.position.x + 20f, (Time.time - restoredAt) * 12f);
            restoredScenery.SetFloat("_ReturnRadius", radius);
            riverColor.SetFloat("_ReturnRadius", radius);
            river.SetPropertyBlock(riverColor);
        }

    }

    private void UpdateGuardian(Vector2 playerPosition, bool fighting)
    {
        Vector3 position = guardian.transform.position;
        float targetX = guardianHome.x;
        float speed = 2.2f;
        if (fighting)
        {
            // Leave space for Hue to counterattack and plant the last instant before impact.
            float gap = playerPosition.x - position.x;
            targetX = position.x + Mathf.Sign(gap) * Mathf.Max(0f, Mathf.Abs(gap) - .9f);
            targetX = Mathf.Clamp(targetX, checkpoint.position.x - .5f, guardianHome.x + 5.3f);
            if (windingUp) speed = phaseTime > .28f ? 1.65f : 0f;
            else if (phaseTime > 0f) speed = 1.0f;
        }
        position.x = Mathf.MoveTowards(position.x, targetX, speed * Time.deltaTime);
        guardian.transform.position = position;
        float distance = Mathf.Abs(playerPosition.x - position.x);
        guardian.flipX = windingUp ? shotDirection < 0f : playerPosition.x < position.x;
        bool canShoot = distance > SlamReach && distance < 8f && Time.time >= nextGuardianShot;
        if (!fighting || (phaseTime <= 0f && distance > SlamReach - .4f && !canShoot))
        {
            ResetGuardianAttack();
            guardian.sprite = idleFrames[(int)(Time.time * 6f) % idleFrames.Length];
            return;
        }

        if (phaseTime <= 0f)
        {
            rangedGuardianAttack = canShoot;
            shotDirection = Mathf.Sign(playerPosition.x - position.x);
            windingUp = true;
            phaseTime = Windup;
        }

        phaseTime -= Time.deltaTime;
        if (phaseTime <= 0f)
        {
            if (windingUp)
            {
                combatAudio.PlayOneShot(rangedGuardianAttack ? guardianWave : guardianSlam, .8f);
                if (rangedGuardianAttack)
                {
                    FireShot(new Vector2(position.x + shotDirection * .6f, guardianHome.y - .77f),
                        Vector2.right * shotDirection, true);
                    nextGuardianShot = Time.time + 4.5f;
                }
                else if (distance <= SlamReach && playerPosition.y < position.y - .07f)
                    player.TakeDamage(1.5f);
                windingUp = false;
                phaseTime = Recovery;
                hitThisOpening = false;
            }
            else
            {
                ResetGuardianAttack();
                return;
            }
        }

        var attackFrames = rangedGuardianAttack ? guardianShotFrames : slamFrames;
        int frame = windingUp ? Mathf.Min(2, Mathf.FloorToInt((1f - phaseTime / Windup) * 3f)) :
            Mathf.Min(attackFrames.Length - 1, 3 + Mathf.FloorToInt((Recovery - phaseTime) * 9f));
        guardian.sprite = attackFrames[frame];
        guardian.color = windingUp ? Color.Lerp(Color.white, (rangedGuardianAttack ? new Color(1f, .66f, .32f) : new Color(1f, .62f, .82f)), 1f - phaseTime / Windup) : Color.white;
    }

    private void HitGuardian()
    {
        Vector2 offset = guardian.transform.position - player.transform.position;
        if (health == 0 || windingUp || phaseTime <= 0f || hitThisOpening ||
            Mathf.Abs(offset.x) > 1.65f || Mathf.Abs(offset.y) > 1.25f)
            return;

        hitThisOpening = true;
        health--;
        guardianBar.SetHealth(health, GuardianHitPoints);
        if (health == 0)
        {
            DropCore(guardian.transform.position);
            guardian.sprite = defeatedFrame;
            guardian.color = Color.white;
        }
    }

    private void ResetGuardianAttack()
    {
        windingUp = false;
        phaseTime = 0f;
        guardian.color = Color.white;
    }
}
