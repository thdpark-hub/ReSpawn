using System.Collections.Generic;
using Game.Characters;
using UnityEngine;

namespace Game.Monsters
{
    /// <summary>
    /// 감지 = "누구를 노릴까". 서버에서만 쓴다 (MonsterBrain.Think 가 thinkInterval 마다 RefreshTarget 호출).
    /// 표적은 플레이어의 CharacterHealth — 플레이어 쪽 Hurtbox(Tag 가 Enemy 가 아닌 것)를 물리 쿼리로 찾는다.
    /// 어그로: 맞은 만큼 위협치가 쌓이고, 위협치가 가장 높은 플레이어를 노린다 (같으면 가까운 쪽).
    /// </summary>
    public sealed class MonsterSenses : MonoBehaviour
    {
        [Tooltip("Hurtbox 레이어만")]
        [SerializeField] private LayerMask hurtboxMask;
        [Tooltip("시야를 가리는 것 (지형·바위·나무). Character/Hurtbox 레이어는 빼야 다른 플레이어 몸이 시야를 가리지 않는다")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        [Tooltip("시야 원점. Root/Sockets/Eyes (루트 기준 — 서버 판정이므로 본에 붙이지 않음)")]
        [SerializeField] private Transform eyes;
        [SerializeField] private int maxCandidates = 16;

        private readonly Dictionary<CharacterHealth, float> _threat = new Dictionary<CharacterHealth, float>();
        private Collider[] _buffer;
        private MonsterBrain _brain;
        private float _lastSeenTime;

        /// <summary>현재 표적. 없으면 null.</summary>
        public CharacterHealth Target { get; private set; }

        // 호출: MonsterBrain.OnStartNetwork. 구현: _brain = brain; _buffer = new Collider[maxCandidates];
        public void Initialize(MonsterBrain brain) { }

        // 서버, thinkInterval 마다.
        // 구현:
        //   1) Target 유지 검사: 죽음·디스폰·loseTargetRange 밖·forgetSeconds 동안 못 봄 → Target = null, 위협치에서 제거
        //   2) 후보 찾기: Physics.OverlapSphereNonAlloc(eyes.position, sightRange, _buffer, hurtboxMask, QueryTriggerInteraction.Collide)
        //      → Hurtbox 중 !IsEnemy, Health 살아 있음, 시야각 안(Vector3.Angle(eyes.forward, 방향) <= sightAngle/2), CanSee
        //      본 후보는 위협치 0 으로라도 _threat 에 등록 (발견만 해도 표적 후보)
        //   3) _threat 중 위협치 최대(같으면 가까운) 를 Target 으로. 보이는 동안 _lastSeenTime 갱신
        //   [TODO: 결정 필요] 맵 데모 경계 밖 플레이어는 무시할지 (MeadowMap.InsideDemo)
        public void RefreshTarget() { }

        // 서버, CharacterHealth.ServerDamaged. 공격자에게 위협치 += amount
        // 구현: info.attackerObjectId 로 공격자 찾기 —
        //   _brain.ServerManager.Objects.Spawned.TryGetValue(id, out var nob) → nob.GetComponent<CharacterHealth>()
        //   못 보는 곳에서 맞아도 표적이 된다 (원거리 견제 대응)
        public void AddThreat(DamageInfo info, float amount) { }

        // 구현: _threat.Clear(); Target = null;  (사망·복귀 완료 때)
        public void ClearThreat() { }

        // 구현: eyes → point 로 Physics.Linecast(obstacleMask, QueryTriggerInteraction.Ignore) 가 안 막히면 true
        public bool CanSee(Vector3 point) { return default; }

        // 구현: eyes 위치에 sightRange 원과 시야각 두 선, Target 까지 선
        private void OnDrawGizmosSelected() { }
    }
}
