using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 피격 영역. Root/Combat/Hurtbox 의 트리거 콜라이더(Layer = Hurtbox)에 붙는 데이터 홀더.
    /// 공격 쪽(Hitbox, 투사체, 범위기)은 물리 쿼리로 Hurtbox 레이어만 찾고 → hurtbox.Health 로 데미지를 넣는다.
    /// CharacterController 캡슐과 분리하는 이유: 이동 충돌 크기와 피격 크기·레이어를 독립적으로 조정하기 위해.
    ///
    /// 진영: 몬스터 Hurtbox 오브젝트는 Tag = Enemy (기존 AttackKnife 가 CompareTag("Enemy") 로 쓰는 규칙 그대로).
    ///   플레이어 공격은 IsEnemy 인 것만, 몬스터 공격은 IsEnemy 가 아닌 것만 맞힌다.
    ///   몬스터 Hurtbox 에는 isKinematic Rigidbody 를 같이 붙인다 — 트리거끼리(칼 ↔ Hurtbox) OnTriggerEnter 가 나려면 한쪽에 Rigidbody 가 필요.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hurtbox : MonoBehaviour
    {
        // 플레이어일 때만 채운다. 몬스터 Hurtbox 는 비워 둔다.
        [SerializeField] private CharacterCore core;
        // [TODO: 결정 필요] 부위 판정(머리 1.5배 등)을 할지. 하면 본에 붙은 Hurtbox 가 필요한데,
        //   전용 서버가 애니메이션을 안 돌리면 본 위치가 틀리므로 서버 Animator 를 AlwaysAnimate 로 둬야 한다.
        [SerializeField] private float damageMultiplier = 1f;

        private CharacterHealth _health;

        public CharacterCore Core => core;
        public float DamageMultiplier => damageMultiplier;
        /// <summary>맞는 쪽 체력 — 플레이어·몬스터 공통 (부모에서 찾는다).</summary>
        public CharacterHealth Health => _health ? _health : (_health = GetComponentInParent<CharacterHealth>());
        public bool IsEnemy => CompareTag("Enemy");

        // 에디터에서 컴포넌트를 처음 붙일 때. 구현: GetComponent<Collider>().isTrigger = true; core = GetComponentInParent<CharacterCore>();
        private void Reset() { }
    }
}
