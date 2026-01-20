using Game.NPC;
using Game.Combat;
using UnityEngine;
using System.Collections.Generic;

namespace Game.Player
{
    public class AttackHitbox : MonoBehaviour
    {
        [SerializeField] private float damage = 10f;

        private readonly HashSet<Health> hitTargets = new HashSet<Health>();
        private GameObject owner;
        private BoxCollider hitboxCollider;

        private void Awake()
        {
            hitboxCollider = GetComponent<BoxCollider>();
        }

        private void OnEnable()
        {
            hitTargets.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            TryApplyDamage(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryApplyDamage(other);
        }

        public void BeginAttack(GameObject attackOwner, float attackDamage)
        {
            owner = attackOwner;
            damage = attackDamage;
            hitTargets.Clear();
            PerformImmediateHitCheck();
        }

        private void TryApplyDamage(Collider other)
        {
            Health health = other.GetComponentInParent<Health>();
            if (health == null || !health.IsAlive)
            {
                return;
            }

            if (owner != null && health.gameObject == owner)
            {
                return;
            }

            if (hitTargets.Contains(health))
            {
                return;
            }

            health.TakeDamage(damage, owner);
            hitTargets.Add(health);

            NpcBrain npc = other.GetComponentInParent<NpcBrain>();
            if (npc != null)
            {
                npc.OnHitByPlayer();
            }
        }

        private void PerformImmediateHitCheck()
        {
            if (hitboxCollider == null)
            {
                return;
            }

            Vector3 center = transform.TransformPoint(hitboxCollider.center);
            Vector3 halfExtents = Vector3.Scale(hitboxCollider.size * 0.5f, transform.lossyScale);
            Collider[] hits = Physics.OverlapBox(center, halfExtents, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                TryApplyDamage(hits[i]);
            }
        }
    }
}
