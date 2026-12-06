using Game.Characters;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Monsters
{
    /// <summary>
    /// 이동 = "어떻게 갈까". 서버에서는 NavMeshAgent 로 길을 찾아 움직이고, 클라에서는 Agent 를 끈다
    /// (클라 위치는 NetworkTransform 이 옮긴다 — 둘 다 켜 두면 서로 당겨서 떨린다).
    /// AI Navigation 패키지(2.0.12)가 이미 설치돼 있다. 맵에 NavMeshSurface 를 굽는 작업이 필요 [TODO: 결정 필요] 굽는 위치(맵 씬 vs 테스트 씬).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class MonsterMotor : MonoBehaviour
    {
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private CharacterAnimatorBridge animatorBridge;
        [Tooltip("m, 목표가 이만큼 움직였을 때만 경로를 다시 계산")]
        [SerializeField] private float repathDistance = 1f;

        private bool _isServer;
        private Vector3 _lastDestination;
        private Vector3 _lastPosition;

        /// <summary>m/s. 서버는 Agent 속도, 클라는 위치 변화량에서 계산. 애니메이터 MoveSpeed 에 쓴다.</summary>
        public float CurrentSpeed { get; private set; }

        // 호출: MonsterBrain.OnStartNetwork.
        // 구현: _isServer = isServer; agent.enabled = isServer;
        //       서버: agent.angularSpeed = brain.Stats.turnSpeed; agent.updateRotation = true;
        public void Initialize(MonsterBrain brain, bool isServer) { }

        /// <summary>서버. 목적지로 이동.</summary>
        // 구현: agent.speed = speed; 목적지가 _lastDestination 에서 repathDistance 이상 바뀌었을 때만 agent.SetDestination(destination)
        //   [TODO: 결정 필요] 데모 경계가 켜져 있으면 MeadowMap.ReachableEdge(destination) 로 안쪽에 잘라 넣기
        public void MoveTo(Vector3 destination, float speed) { }

        /// <summary>서버. 그 자리에 멈춤.</summary>
        // 구현: if (agent.enabled) agent.ResetPath();
        public void Stop() { }

        /// <summary>서버. 공격 선딜 동안 표적 쪽으로 몸 돌리기 (Agent 회전은 이동할 때만 돌아서 따로 필요).</summary>
        // 구현: Y 축만 Quaternion.RotateTowards(현재, 목표, turnSpeed * deltaTime)
        public void FaceTowards(Vector3 point, float turnSpeed, float deltaTime) { }

        /// <summary>서버. 남은 거리가 stoppingDistance 이하이고 경로 계산이 끝났으면 true.</summary>
        // 구현: !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance
        public bool HasArrived => default;

        /// <summary>서버. 순간이동 (스폰·복귀 실패 시). 구현: agent.Warp(position)</summary>
        public void Warp(Vector3 position) { }

        // 서버·클라 매 프레임. 구현:
        //   서버: CurrentSpeed = agent.velocity.magnitude
        //   클라: CurrentSpeed = (transform.position - _lastPosition).magnitude / Time.deltaTime; _lastPosition = 현재
        //   animatorBridge.SetLocomotion(CurrentSpeed / chaseSpeed 로 0~1, 로컬 이동 방향, true, 0)
        private void Update() { }
    }
}
