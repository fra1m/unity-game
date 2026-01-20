using Game.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [RequireComponent(typeof(Health))]
    public class WorldSpaceHealthBar : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.1f, 0f);
        [SerializeField] private Vector2 size = new Vector2(120f, 14f);
        [SerializeField] private Color fillColor = new Color(0.2f, 0.9f, 0.3f, 1f);
        [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] private Color damageColor = new Color(0.7f, 0.1f, 0.1f, 0.9f);
        [SerializeField] private Color flashColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private float damageHoldTime = 0.2f;
        [SerializeField] private float damageLerpSpeed = 2.5f;
        [SerializeField] private float flashDuration = 0.12f;
        [SerializeField] private float worldScale = 0.01f;

        private Health health;
        private Image fillImage;
        private RectTransform fillRect;
        private Image damageImage;
        private RectTransform damageRect;
        private Image backgroundImage;
        private RectTransform rootRect;
        private Camera targetCamera;
        private float lastNormalized = 1f;
        private float damageHoldTimer;
        private float flashTimer;
        private Color baseFillColor;
        private float currentNormalized = 1f;

        private void Awake()
        {
            health = GetComponent<Health>();
            BuildBar();
            UpdateVisual();
            baseFillColor = fillColor;
            health.OnHealthChanged += HandleHealthChanged;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera != null)
                {
                    Canvas canvas = rootRect != null ? rootRect.GetComponent<Canvas>() : null;
                    if (canvas != null)
                    {
                        canvas.worldCamera = targetCamera;
                    }
                }
            }

            if (targetCamera != null && rootRect != null)
            {
                Vector3 toCamera = rootRect.position - targetCamera.transform.position;
                rootRect.rotation = Quaternion.LookRotation(toCamera);
            }

            UpdateDamageEffects(UnityEngine.Time.deltaTime);
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (fillImage == null || max <= 0f)
            {
                return;
            }

            float normalized = Mathf.Clamp01(current / max);
            SetFillWidth(normalized);

            currentNormalized = normalized;

            if (damageRect != null)
            {
                if (normalized < lastNormalized)
                {
                    damageHoldTimer = damageHoldTime;
                    flashTimer = flashDuration;
                    SetDamageChunk(lastNormalized - normalized, normalized);
                }
                else if (normalized > lastNormalized)
                {
                    SetDamageChunk(0f, normalized);
                }
            }

            lastNormalized = normalized;
        }

        private void BuildBar()
        {
            GameObject root = new GameObject("HealthBar", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            root.transform.localPosition = offset;
            root.transform.localScale = Vector3.one * worldScale;

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;

            rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = size;

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            RectTransform bgRect = background.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImage = background.GetComponent<Image>();
            bgImage.color = backgroundColor;
            backgroundImage = bgImage;

            GameObject damage = new GameObject("Damage", typeof(RectTransform), typeof(Image));
            damage.transform.SetParent(background.transform, false);
            damageRect = damage.GetComponent<RectTransform>();
            damageRect.anchorMin = new Vector2(0f, 0f);
            damageRect.anchorMax = new Vector2(0f, 1f);
            damageRect.pivot = new Vector2(0f, 0.5f);
            damageRect.sizeDelta = new Vector2(0f, 0f);

            damageImage = damage.GetComponent<Image>();
            damageImage.color = damageColor;
            damageImage.raycastTarget = false;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(background.transform, false);
            fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.sizeDelta = new Vector2(size.x, 0f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.localScale = Vector3.one;

            fillImage = fill.GetComponent<Image>();
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            UpdateDamageColor();
        }

        private void UpdateVisual()
        {
            if (fillImage == null || health == null || health.MaxHealth <= 0f)
            {
                return;
            }

            float normalized = Mathf.Clamp01(health.CurrentHealth / health.MaxHealth);
            SetFillWidth(normalized);
            lastNormalized = normalized;
            currentNormalized = normalized;
            SetDamageChunk(0f, normalized);
        }

        public void ConfigureColors(Color fill, Color background)
        {
            fillColor = fill;
            backgroundColor = background;
            baseFillColor = fillColor;

            if (fillImage != null)
            {
                fillImage.color = fillColor;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = backgroundColor;
            }

            UpdateDamageColor();
        }

        private void UpdateDamageEffects(float deltaTime)
        {
            if (damageRect != null && damageRect.sizeDelta.x > 0f)
            {
                if (damageHoldTimer > 0f)
                {
                    damageHoldTimer -= deltaTime;
                }
                else
                {
                    float width = Mathf.MoveTowards(damageRect.sizeDelta.x, 0f, damageLerpSpeed * rootRect.sizeDelta.x * deltaTime);
                    damageRect.sizeDelta = new Vector2(width, 0f);
                    damageRect.anchoredPosition = new Vector2(rootRect.sizeDelta.x * currentNormalized, 0f);
                }
            }

            if (fillImage != null)
            {
                if (flashTimer > 0f && flashDuration > 0f)
                {
                    flashTimer -= deltaTime;
                    float t = Mathf.Clamp01(flashTimer / flashDuration);
                    fillImage.color = Color.Lerp(baseFillColor, flashColor, t);
                }
                else if (fillImage.color != baseFillColor)
                {
                    fillImage.color = baseFillColor;
                }
            }
        }

        private void UpdateDamageColor()
        {
            damageColor = new Color(fillColor.r * 0.35f, fillColor.g * 0.35f, fillColor.b * 0.35f, 0.9f);
            if (damageImage != null)
            {
                damageImage.color = damageColor;
            }
        }

        private void SetDamageChunk(float normalizedChunk, float normalizedStart)
        {
            if (damageRect == null || rootRect == null)
            {
                return;
            }

            float width = rootRect.sizeDelta.x * Mathf.Clamp01(normalizedChunk);
            damageRect.sizeDelta = new Vector2(width, 0f);
            damageRect.anchoredPosition = new Vector2(rootRect.sizeDelta.x * Mathf.Clamp01(normalizedStart), 0f);
        }

        private void SetFillWidth(float normalized)
        {
            if (fillRect == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(normalized);
            fillRect.localScale = new Vector3(clamped, 1f, 1f);
        }
    }
}
