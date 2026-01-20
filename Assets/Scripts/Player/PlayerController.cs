using System.Collections;
using Game.NPC;
using Game.UI;
using Game.Combat;
using Game.World;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float dashSpeed = 9f;
        [SerializeField] private float dashDuration = 0.2f;
        [SerializeField] private float dashCooldown = 1.2f;
        [SerializeField] private float fixedY = 0f;

        [Header("Combat")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float attackDamage = 12f;
        [SerializeField] private float attackWindup = 0.05f;
        [SerializeField] private float attackActiveTime = 0.15f;
        [SerializeField] private float attackRecovery = 0.1f;
        [SerializeField] private float attackCooldown = 0.4f;
        [SerializeField] private float respawnDelay = 2.5f;

        [Header("Interaction")]
        [SerializeField] private float interactRange = 2.2f;

        private Rigidbody body;
        private Vector3 moveInput;
        private float dashTimer;
        private float dashCooldownTimer;
        private float attackCooldownTimer;
        private bool isAttacking;
        private bool isDead;
        private AttackHitbox hitbox;
        private NpcManager npcManager;
        private ChatUI chatUI;
        private Health health;
        private Vector3 spawnPoint;
#if ENABLE_INPUT_SYSTEM
        private bool useFixedInput;
#endif
#if ENABLE_INPUT_SYSTEM
        private bool wasDashPressed;
        private bool wasAttackPressed;
        private bool wasInteractPressed;
#endif

        public float DashCooldownRemaining => Mathf.Max(0f, dashCooldownTimer);
        public Health Health => health;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            fixedY = transform.position.y;
            spawnPoint = transform.position;

            EnsureHitbox();
            EnsureHealth();
#if ENABLE_INPUT_SYSTEM
            useFixedInput = InputSystem.settings.updateMode == InputSettings.UpdateMode.ProcessEventsInFixedUpdate;
#endif
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDied -= HandleDeath;
            }
        }

        public void Initialize(NpcManager manager, ChatUI chat)
        {
            npcManager = manager;
            chatUI = chat;
        }

        public void SetPosition(Vector3 position)
        {
            transform.position = position;
            body.position = position;
            fixedY = position.y;
        }

        private void Update()
        {
            if (isDead)
            {
                moveInput = Vector3.zero;
                return;
            }

            if (dashCooldownTimer > 0f)
            {
                dashCooldownTimer -= UnityEngine.Time.deltaTime;
            }

            if (dashTimer > 0f)
            {
                dashTimer -= UnityEngine.Time.deltaTime;
            }

            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= UnityEngine.Time.deltaTime;
            }

#if ENABLE_INPUT_SYSTEM
            if (!useFixedInput)
            {
                SampleInput();
            }
#else
            moveInput = Vector3.zero;
#endif
        }

        private void FixedUpdate()
        {
            if (isDead)
            {
                if (body != null)
                {
                    body.linearVelocity = Vector3.zero;
                }
                return;
            }

#if ENABLE_INPUT_SYSTEM
            if (useFixedInput)
            {
                SampleInput();
            }
#endif

            float speed = dashTimer > 0f ? dashSpeed : moveSpeed;
            Vector3 desired = body.position + (moveInput * speed * UnityEngine.Time.fixedDeltaTime);
            desired.y = fixedY;
            body.MovePosition(desired);

            if (moveInput.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveInput, Vector3.up);
                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, UnityEngine.Time.fixedDeltaTime * 12f));
            }
        }

        private IEnumerator AttackRoutine()
        {
            isAttacking = true;
            yield return new WaitForSeconds(attackWindup);

            if (hitbox != null)
            {
                hitbox.BeginAttack(gameObject, attackDamage);
                hitbox.gameObject.SetActive(true);
            }

            yield return new WaitForSeconds(attackActiveTime);

            if (hitbox != null)
            {
                hitbox.gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(attackRecovery);

            attackCooldownTimer = attackCooldown;
            isAttacking = false;
        }

        private void EnsureHitbox()
        {
            hitbox = GetComponentInChildren<AttackHitbox>();
            if (hitbox != null)
            {
                hitbox.gameObject.SetActive(false);
                return;
            }

            GameObject hitboxObject = new GameObject("AttackHitbox");
            hitboxObject.transform.SetParent(transform);
            hitboxObject.transform.localPosition = new Vector3(0f, 0.5f, 0.8f);
            hitboxObject.transform.localRotation = Quaternion.identity;

            BoxCollider collider = hitboxObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(0.8f, 1f, 0.8f);

            hitbox = hitboxObject.AddComponent<AttackHitbox>();
            hitboxObject.SetActive(false);
        }

        private void EnsureHealth()
        {
            health = GetComponent<Health>();
            if (health == null)
            {
                health = gameObject.AddComponent<Health>();
            }

            health.ConfigureDeath(false, false);
            health.SetMaxHealth(maxHealth, true);
            health.OnDied -= HandleDeath;
            health.OnDied += HandleDeath;
        }

        private void HandleDeath(GameObject source)
        {
            moveInput = Vector3.zero;
            if (isDead)
            {
                return;
            }

            isDead = true;
            isAttacking = false;
            attackCooldownTimer = 0f;
            dashTimer = 0f;
            dashCooldownTimer = 0f;
#if ENABLE_INPUT_SYSTEM
            wasAttackPressed = false;
            wasDashPressed = false;
            wasInteractPressed = false;
#endif

            if (hitbox != null)
            {
                hitbox.gameObject.SetActive(false);
            }

            StopAllCoroutines();
            StartCoroutine(RespawnRoutine());
        }

        private void TrySelectNpc()
        {
            if (npcManager == null || chatUI == null)
            {
                return;
            }

            NpcBrain nearest = FindNearestFriendlyNpc();
            if (nearest != null)
            {
                chatUI.OpenDialogue(nearest);
            }
        }

        private NpcBrain FindNearestFriendlyNpc()
        {
            if (npcManager == null)
            {
                return null;
            }

            NpcBrain nearest = null;
            float bestDistance = interactRange;
            foreach (NpcBrain npc in npcManager.Npcs)
            {
                if (npc == null || npc.Faction == Faction.Evil)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, npc.transform.position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    nearest = npc;
                }
            }

            return nearest;
        }

        public void SetHealth(float max, float current)
        {
            if (health == null)
            {
                EnsureHealth();
            }

            health.SetMaxHealth(max, false);
            health.SetCurrentHealth(current);
        }

        public void SetSpawnPoint(Vector3 position)
        {
            spawnPoint = position;
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);

            SetPosition(spawnPoint);

            if (health != null)
            {
                health.SetCurrentHealth(health.MaxHealth);
            }

            isDead = false;
        }

#if ENABLE_INPUT_SYSTEM
        private void SampleInput()
        {
            if (isDead)
            {
                moveInput = Vector3.zero;
                return;
            }

            Vector2 rawInput = ReadMoveInput();
            moveInput = new Vector3(rawInput.x, 0f, rawInput.y);

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Touchscreen touchscreen = Touchscreen.current;
            Pointer pointer = Pointer.current;

            bool dashPressed = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            bool interactPressed = keyboard != null && keyboard.eKey.isPressed;
            bool attackPressed = (mouse != null && mouse.leftButton.isPressed) ||
                                 (touchscreen != null && touchscreen.primaryTouch.press.isPressed) ||
                                 (pointer != null && pointer.press.isPressed);

            if (dashPressed && !wasDashPressed && dashCooldownTimer <= 0f)
            {
                dashTimer = dashDuration;
                dashCooldownTimer = dashCooldown;
            }

            if (interactPressed && !wasInteractPressed)
            {
                TrySelectNpc();
            }

            if (attackPressed && !wasAttackPressed && !isAttacking)
            {
                if (attackCooldownTimer <= 0f && health != null && health.IsAlive)
                {
                    StartCoroutine(AttackRoutine());
                }
            }

            wasDashPressed = dashPressed;
            wasInteractPressed = interactPressed;
            wasAttackPressed = attackPressed;
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 input = Vector2.zero;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float x = 0f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    x -= 1f;
                }
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    x += 1f;
                }

                float y = 0f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    y -= 1f;
                }
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    y += 1f;
                }

                input = new Vector2(x, y);
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.01f)
                {
                    input = stick;
                }
                else
                {
                    Vector2 dpad = gamepad.dpad.ReadValue();
                    if (dpad.sqrMagnitude > 0.01f)
                    {
                        input = dpad;
                    }
                }
            }

            return Vector2.ClampMagnitude(input, 1f);
        }
#endif
    }
}
