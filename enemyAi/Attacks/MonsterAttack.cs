using Game.Characters;
using UnityEngine;

namespace Game.Monsters
{
    /// <summary>
    /// 몬스터 공격 1종의 베이스. Root/Attacks 아래 자식에 하나씩 붙인다 (캐릭터 능력 CharacterAbility 와 같은 확장 방식 —
    /// 공통 코드를 고치지 않고 컴포넌트만 추가). 실행은 서버가 주도하고, 클라는 예고 연출만 한다.
    ///
    /// 한 번의 공격 = 3단계. 플레이어가 피할 수 있게 하는 핵심이 선딜(예고)이다.
    ///   Windup   선딜: 표적 쪽으로 몸 돌림, 클라에 예고 표시 (바닥 경고, 몸 번쩍임)
    ///   Active   판정: 이 동안만 데미지가 들어간다 (Hitbox 열기, 돌진 등)
    ///   Recovery 후딜: 빈틈. 플레이어 반격 시간
    /// 시간은 애니메이션 이벤트가 아니라 여기 숫자(초)로 잰다 — 전용 서버는 애니메이션을 안 돌릴 수 있다.
    /// </summary>
    public abstract class MonsterAttack : MonoBehaviour
    {
        public enum Phase { None, Windup, Active, Recovery }

        [Header("사용 조건")]
        [SerializeField] protected float minRange = 0f;
        [SerializeField] protected float maxRange = 2.5f;
        [SerializeField] protected float cooldown = 2f;
        [Tooltip("여러 공격이 가능할 때 높은 것을 먼저")]
        [SerializeField] protected int priority;

        [Header("타이밍 (초)")]
        [SerializeField] protected float windup = 0.6f;
        [SerializeField] protected float active = 0.2f;
        [SerializeField] protected float recovery = 0.8f;

        [Header("데미지")]
        [SerializeField] protected float damage = 15f;

        public int Index { get; private set; }
        public int Priority => priority;
        public Phase CurrentPhase { get; private set; }
        protected MonsterBrain Brain { get; private set; }
        protected CharacterHealth Target { get; private set; }

        // 호출: MonsterBrain.OnStartNetwork (서버·클라). 구현: Brain = brain; Index = index; 쿨다운 리셋
        public virtual void Initialize(MonsterBrain brain, int index) { }

        /// <summary>서버. 지금 이 표적에 쓸 수 있나.</summary>
        // 구현: 쿨다운 끝 && minRange <= distance <= maxRange && Brain.Senses.CanSee(표적 위치)
        public virtual bool CanUse(CharacterHealth target, float distance) { return default; }

        /// <summary>서버. 공격 시작. MonsterBrain.BeginAttack 이 부른다.</summary>
        // 구현: Target = target; CurrentPhase = Windup; 단계 타이머 0; 쿨다운 시작; OnServerWindupStart()
        public void ServerBegin(CharacterHealth target) { }

        /// <summary>서버 매 프레임. 끝났으면 true.</summary>
        // 구현: 단계 타이머 += deltaTime
        //   Windup  : Brain.Motor.FaceTowards(표적, ...) → windup 지나면 Active 로, OnServerActiveStart()
        //   Active  : OnServerActiveTick(deltaTime) → active 지나면 OnServerActiveEnd(), Recovery 로
        //   Recovery: recovery 지나면 CurrentPhase = None, return true
        public bool ServerTick(float deltaTime) { return default; }

        /// <summary>서버. 사망·상태 전환으로 중간에 끊김.</summary>
        // 구현: Active 중이었다면 OnServerActiveEnd() (히트박스 닫기 등 정리 보장) → CurrentPhase = None
        public void ServerCancel() { }

        // 하위 클래스가 채우는 서버 지점들
        protected virtual void OnServerWindupStart() { }
        protected abstract void OnServerActiveStart();
        protected virtual void OnServerActiveTick(float deltaTime) { }
        protected virtual void OnServerActiveEnd() { }

        /// <summary>모든 클라. 예고 연출만 (바닥 경고 원, 몸 번쩍임, 소리). MonsterBrain.ObserversAttackStarted 가 부른다.</summary>
        public virtual void OnObserversTelegraph(Transform target) { }

        // 구현: maxRange 원 (공격 사거리 확인용)
        protected virtual void OnDrawGizmosSelected() { }
    }
}
