using Game.Characters;
using UnityEngine;

namespace Game.Monsters
{
    /// <summary>
    /// 예시 — 근접 휘두르기. 캐릭터와 같은 Hitbox 를 쓴다 (Root/Combat/Hitboxes/MeleeHitbox, owner 는 비움).
    /// 몬스터 Hitbox 는 진영 규칙상 Enemy 가 아닌 Hurtbox(플레이어)만 맞힌다.
    /// </summary>
    public sealed class MeleeSwingAttack : MonsterAttack
    {
        [SerializeField] private Hitbox hitbox;

        // 구현: hitbox.ServerOpen(new DamageInfo { amount = damage, attackerObjectId = Brain.ObjectId, hitDirection = transform.forward })
        protected override void OnServerActiveStart() { }

        // 구현: hitbox.ServerClose();
        protected override void OnServerActiveEnd() { }

        // 구현: 몸 붉게 번쩍임 + 휘두르기 예비 동작 소리 (모션은 Brain 이 PlaySkill 로 이미 재생)
        public override void OnObserversTelegraph(Transform target) { }
    }
}
