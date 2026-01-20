using Game.Time;
using Game.World;
using Game.Combat;
using Game.UI;
using UnityEngine;

namespace Game.NPC
{
    public class NpcBrain : MonoBehaviour
    {
        private static readonly Color GoodHealthColor = new Color(0.2f, 0.9f, 0.3f, 1f);
        private static readonly Color EvilHealthColor = new Color(0.9f, 0.2f, 0.2f, 1f);
        private static readonly Color NeutralHealthColor = new Color(0.9f, 0.8f, 0.3f, 1f);
        private static readonly Color HealthBackgroundColor = new Color(0f, 0f, 0f, 0.6f);
        [Header("Identity")]
        [SerializeField] private string displayName = "NPC";
        [SerializeField] private NpcRole role = NpcRole.Guard;
        [SerializeField] private Faction faction = Faction.Neutral;
        [SerializeField] private NpcTraits traits = new NpcTraits(0.5f, 0.5f, 0.5f, 0.5f);
        [SerializeField] private RelationshipState relationship = new RelationshipState(0f, 0f, 0f, 0f);

        [Header("Behavior")]
        [SerializeField] private float wanderRadius = 2f;
        [SerializeField] private float moveSpeed = 1.2f;
        [SerializeField] private float idleDurationMin = 1f;
        [SerializeField] private float idleDurationMax = 2.5f;
        [SerializeField] private float lookAtDistance = 3f;

        [Header("Combat")]
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private float attackDamage = 8f;
        [SerializeField] private float attackRange = 1.4f;
        [SerializeField] private float chaseRange = 4.5f;
        [SerializeField] private float chaseSpeed = 2f;
        [SerializeField] private float attackCooldown = 1.1f;

        private NpcState state;
        private Vector3 homePosition;
        private Vector3 wanderTarget;
        private float idleTimer;
        private bool hasTarget;
        private Transform player;
        private NpcManager manager;
        private GameTimeService timeService;
        private Health health;
        private Health playerHealth;
        private WorldSpaceHealthBar healthBar;
        private float attackTimer;
        private System.Random rng;

        public string DisplayName => displayName;
        public NpcRole Role => role;
        public Faction Faction => faction;
        public NpcTraits Traits => traits;
        public RelationshipState Relationship => relationship;

        private void Awake()
        {
            homePosition = transform.position;
            EnsureHealth();
        }

        private void Start()
        {
            if (state == null)
            {
                BuildStateFromSerialized();
            }

            if (rng == null)
            {
                rng = new System.Random(state.id.value.GetHashCode());
            }

            EnsureHealthBar();
        }

        private void OnDestroy()
        {
            if (manager != null)
            {
                manager.Unregister(this);
            }

            if (health != null)
            {
                health.OnDied -= HandleDeath;
            }
        }

        private void Update()
        {
            if (health != null && !health.IsAlive)
            {
                return;
            }

            UpdateCombat();
            UpdateMovement();
            UpdateLookAt();
        }

        public void InitializeDefinition(string npcName, NpcRole npcRole, Faction npcFaction, NpcTraits npcTraits, RelationshipState npcRelationship, int seed)
        {
            displayName = npcName;
            role = npcRole;
            faction = npcFaction;
            traits = npcTraits;
            relationship = npcRelationship;

            BuildStateFromSerialized();
            EnsureHealth();
            EnsureHealthBar();
            rng = new System.Random(seed ^ state.id.value.GetHashCode());
        }

        public void SetManager(NpcManager npcManager)
        {
            manager = npcManager;
            manager.Register(this);
        }

        public void SetPlayer(Transform playerTransform)
        {
            player = playerTransform;
            playerHealth = playerTransform != null ? playerTransform.GetComponent<Health>() : null;
        }

        public void SetTimeService(GameTimeService service)
        {
            timeService = service;
        }

        public NpcState GetState()
        {
            if (state == null)
            {
                BuildStateFromSerialized();
            }

            state.name = displayName;
            state.role = role;
            state.faction = faction;
            state.traits = traits;
            state.relationshipToPlayer = relationship;
            state.position = transform.position;
            state.maxHealth = health != null ? health.MaxHealth : maxHealth;
            state.currentHealth = health != null ? health.CurrentHealth : maxHealth;
            return state;
        }

        public void ApplyState(NpcState newState)
        {
            if (newState == null)
            {
                return;
            }

            state = newState;
            state.EnsureId();
            displayName = state.name;
            role = state.role;
            faction = state.faction;
            traits = state.traits;
            relationship = state.relationshipToPlayer;
            transform.position = state.position;
            homePosition = state.position;
            ApplyHealthState();
            EnsureHealthBar();
        }

        public void Remember(string text, float importance)
        {
            if (state == null)
            {
                BuildStateFromSerialized();
            }

            int timestampMinutes = timeService != null ? timeService.TotalMinutes : 0;
            state.AddMemory(text, timestampMinutes, importance);
        }

        public void OnHitByPlayer()
        {
            if (health != null && !health.IsAlive)
            {
                return;
            }

            relationship.fear = Mathf.Clamp(relationship.fear + 0.2f, -1f, 1f);
            relationship.trust = Mathf.Clamp(relationship.trust - 0.15f, -1f, 1f);
            state.relationshipToPlayer = relationship;
            Remember("The player attacked me.", 0.8f);
        }

        private void BuildStateFromSerialized()
        {
            state = NpcState.Create(displayName, role, faction, traits, relationship, transform.position);
        }

        private void EnsureHealth()
        {
            health = GetComponent<Health>();
            if (health == null)
            {
                health = gameObject.AddComponent<Health>();
            }

            health.SetMaxHealth(maxHealth, true);
            health.OnDied -= HandleDeath;
            health.OnDied += HandleDeath;
        }

        private void ApplyHealthState()
        {
            if (health == null)
            {
                EnsureHealth();
            }

            float stateMax = state != null && state.maxHealth > 0f ? state.maxHealth : maxHealth;
            float stateCurrent = state != null && state.currentHealth > 0f ? state.currentHealth : stateMax;
            health.SetMaxHealth(stateMax, false);
            health.SetCurrentHealth(stateCurrent);
        }

        private void EnsureHealthBar()
        {
            if (healthBar == null)
            {
                healthBar = GetComponent<WorldSpaceHealthBar>();
            }

            if (healthBar == null)
            {
                healthBar = gameObject.AddComponent<WorldSpaceHealthBar>();
            }

            healthBar.ConfigureColors(GetHealthColor(), HealthBackgroundColor);
        }

        private Color GetHealthColor()
        {
            if (faction == Faction.Evil)
            {
                return EvilHealthColor;
            }

            if (faction == Faction.Good)
            {
                return GoodHealthColor;
            }

            return NeutralHealthColor;
        }

        private void HandleDeath(GameObject source)
        {
            if (manager != null)
            {
                manager.Unregister(this);
            }
        }

        private bool IsHostile()
        {
            return faction == Faction.Evil;
        }

        private void UpdateCombat()
        {
            if (!IsHostile() || player == null || playerHealth == null || !playerHealth.IsAlive)
            {
                attackTimer = Mathf.Max(0f, attackTimer - UnityEngine.Time.deltaTime);
                return;
            }

            float distanceToPlayer = Vector3.Distance(transform.position, player.position);
            if (distanceToPlayer > attackRange)
            {
                attackTimer = Mathf.Max(0f, attackTimer - UnityEngine.Time.deltaTime);
                return;
            }

            if (attackTimer > 0f)
            {
                attackTimer -= UnityEngine.Time.deltaTime;
                return;
            }

            playerHealth.TakeDamage(attackDamage, gameObject);
            attackTimer = attackCooldown;
        }

        private void UpdateMovement()
        {
            if (player != null && (playerHealth == null || playerHealth.IsAlive))
            {
                float distanceToPlayer = Vector3.Distance(transform.position, player.position);
                if (IsHostile() && distanceToPlayer <= chaseRange)
                {
                    if (distanceToPlayer > attackRange)
                    {
                        Vector3 toPlayer = player.position - transform.position;
                        toPlayer.y = 0f;
                        transform.position += toPlayer.normalized * chaseSpeed * UnityEngine.Time.deltaTime;
                    }
                    return;
                }

                if (distanceToPlayer <= lookAtDistance)
                {
                    return;
                }
            }

            if (!hasTarget)
            {
                if (idleTimer <= 0f)
                {
                    wanderTarget = homePosition + RandomOffset();
                    hasTarget = true;
                }
                else
                {
                    idleTimer -= UnityEngine.Time.deltaTime;
                }
                return;
            }

            Vector3 toTarget = wanderTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.1f)
            {
                hasTarget = false;
                idleTimer = RandomRange(idleDurationMin, idleDurationMax);
                return;
            }

            transform.position += toTarget.normalized * moveSpeed * UnityEngine.Time.deltaTime;
        }

        private void UpdateLookAt()
        {
            if (player == null)
            {
                return;
            }

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f)
            {
                return;
            }

            if (toPlayer.magnitude <= lookAtDistance)
            {
                Quaternion targetRotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, UnityEngine.Time.deltaTime * 6f);
            }
        }

        private Vector3 RandomOffset()
        {
            float angle = RandomRange(0f, Mathf.PI * 2f);
            float radius = RandomRange(0f, wanderRadius);
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        private float RandomRange(float min, float max)
        {
            if (rng == null)
            {
                rng = new System.Random();
            }

            return Mathf.Lerp(min, max, (float)rng.NextDouble());
        }
    }
}
