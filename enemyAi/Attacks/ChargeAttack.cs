using UnityEngine;

namespace Game.Monsters
{
    /// <summary>
    /// 예시 — 보스 돌진. 선딜 동안 방향을 고정하고, 판정 동안 그 방향으로 빠르게 달린다.
    /// 맵과 연결되는 지점: 아레나의 바위·나무(Potioneer.Meadow.ArenaObstacle)에 부딪히면 obstacle.ReceiveBossCharge() 를 부른다.
    ///   맵 쪽 주석 그대로 "보스 컨트롤러가 돌진 접촉이 확정됐을 때 부른다" — breakOnCharge 인 나무는 부서지고 true 를 돌려준다.
    ///   [TODO: 결정 필요] 바위(안 부서짐)에 부딪히면 보스가 기절하는 패턴으로 쓸지
    /// </summary>
    public sealed class ChargeAttack : MonsterAttack
    {
        [SerializeField] private float chargeSpeed = 14f;
        [Tooltip("돌진 중 플레이어·장애물 판정 반지름")]
        [SerializeField] private float hitRadius = 1.2f;
        [SerializeField] private LayerMask hitMask = ~0;

        private Vector3 _direction;

        // 구현: _direction = 표적 쪽 수평 방향 (선딜 시작 때 한 번 정하고 고정 — 플레이어가 옆으로 피할 수 있게)
        protected override void OnServerWindupStart() { }

        // 구현: Brain.Motor.Stop(); NavMeshAgent 대신 직접 이동하려면 agent.updatePosition 을 끄거나 agent.Move 사용
        protected override void OnServerActiveStart() { }

        // 구현: agent.Move(_direction * chargeSpeed * deltaTime)
        //   Physics.OverlapSphereNonAlloc(앞쪽, hitRadius, hitMask, Collide):
        //     !IsEnemy 인 Hurtbox → 플레이어마다 한 번 ServerApplyDamage(damage) (+넉백 [TODO])
        //     ArenaObstacle → ReceiveBossCharge(); 부서지지 않았으면(false) 돌진을 여기서 끝냄
        protected override void OnServerActiveTick(float deltaTime) { }

        // 구현: 이동 원상 복구 (agent 경로 초기화), 맞은 대상 목록 비우기
        protected override void OnServerActiveEnd() { }

        // 구현: 돌진 경로를 따라 바닥에 직사각형 경고 표시 (선딜 길이만큼)
        public override void OnObserversTelegraph(Transform target) { }
    }
}
