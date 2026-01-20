using System;
using UnityEngine;

namespace Game.Combat
{
    [DisallowMultipleComponent]
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField] private bool disableOnDeath;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsAlive => currentHealth > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<GameObject> OnDied;

        private void Awake()
        {
            if (maxHealth <= 0f)
            {
                maxHealth = 1f;
            }

            if (currentHealth <= 0f)
            {
                currentHealth = maxHealth;
            }
            else
            {
                currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            }
        }

        public void Initialize(float max, float current = -1f)
        {
            maxHealth = Mathf.Max(1f, max);
            currentHealth = current < 0f ? maxHealth : Mathf.Clamp(current, 0f, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                Die(source);
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void SetMaxHealth(float max, bool fill)
        {
            maxHealth = Mathf.Max(1f, max);
            if (fill)
            {
                currentHealth = maxHealth;
            }
            else
            {
                currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            }
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void SetCurrentHealth(float current)
        {
            currentHealth = Mathf.Clamp(current, 0f, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void ConfigureDeath(bool destroy, bool disable)
        {
            destroyOnDeath = destroy;
            disableOnDeath = disable;
        }

        private void Die(GameObject source)
        {
            OnDied?.Invoke(source);

            if (disableOnDeath)
            {
                gameObject.SetActive(false);
            }

            if (destroyOnDeath)
            {
                Destroy(gameObject);
            }
        }
    }
}
