using FishNet.Object;
using FishNet.Object.Synchronizing;
using Game.Characters;
using UnityEngine;

namespace Game.Monsters
{
    /// <summary>AI 상태. 이름 = 클라 애니/연출이 보는 값이기도 하다 (SyncVar).</summary>
    public enum MonsterState : byte
    {
        Idle,    // 집 근처 대기
        Patrol,  // 순찰 지점 사이 이동 [TODO: 결정 필요] 순찰을 쓸지
        Chase,   // 표적 추격
        Attack,  // 공격 1회 진행 중 (선딜→판정→후딜이 끝날 때까지 다른 판단 안 함)
        Return,  // 추격 포기, 집으로 복귀
        Dead,
    }

    /// <summary>
    /// 몬스터의 뇌 = 서버 전용 상태 기계(FSM). 몬스터 프리팹 루트의 허브 (캐릭터의 CharacterCore 자리).
    ///
    /// 네트워크 원칙: AI 는 서버에서만 돈다. 클라는 결과만 받는다.
    ///   위치    → NetworkTransform (서버 권한, Client Authoritative 끔)
    ///   상태    → _state SyncVar (늦게 들어온 클라도 받음) → 애니메이션/표정
    ///   공격    → ObserversAttackStarted RPC (예고 연출·모션, 일회성)
    ///   체력/사망 → CharacterHealth SyncVar (플레이어와 같은 컴포넌트)
    /// 몬스터는 소유자가 없다 (ServerManager.Spawn(obj) — 연결 인자 없이).
    ///
    /// 왜 FSM 인가: 상태가 6개뿐이라 읽기·디버그가 쉽다. 보스처럼 패턴이 많아지면
    ///   같은 FSM 위에 "페이즈"(체력 구간별로 쓸 공격 묶음)를 얹고, 그래도 부족할 때 Behaviour Tree 를 검토. [TODO: 결정 필요]
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MonsterBrain : NetworkBehaviour
    {
        [SerializeField] private MonsterDefinition definition;
        [SerializeField] private CharacterHealth health;
        [SerializeField] private MonsterSenses senses;
        [SerializeField] private MonsterMotor motor;
        [SerializeField] private CharacterAnimatorBridge animatorBridge; // 캐릭터와 같은 브리지·같은 파라미터 이름 재사용
        [Tooltip("Root/Attacks")]
        [SerializeField] private Transform attacksContainer;

        private readonly SyncVar<MonsterState> _state = new SyncVar<MonsterState>();

        private MonsterAttack[] _attacks = new MonsterAttack[0];
        private MonsterAttack _currentAttack;
        private Vector3 _home;
        private float _nextThinkTime;
        private float _stateEnteredTime;

        public MonsterDefinition Definition => definition;
        public MonsterStats Stats => definition.Stats;
        public CharacterHealth Health => health;
        public MonsterSenses Senses => senses;
        public MonsterMotor Motor => motor;
        public MonsterState State => _state.Value;
        public Vector3 Home => _home;

        // 호출: Unity. 구현: 모델 Animator 연결 — animatorBridge.Bind(GetComponentInChildren<Animator>())
        //   (몬스터는 모델을 프리팹에 넣어 두는 방식만 쓴다 → CharacterVisualLoader 불필요)
        private void Awake() { }

        // 호출: FishNet, 서버·클라 모두.
        // 구현: 순서대로
        //   health.Initialize(Stats.maxHealth)
        //   _attacks = attacksContainer.GetComponentsInChildren<MonsterAttack>(true); 각 a.Initialize(this, 인덱스)
        //   senses.Initialize(this); motor.Initialize(this, IsServerInitialized)
        //   _state.OnChange += OnStateChanged;
        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
        }

        // 호출: FishNet, 서버만.
        // 구현: _home = transform.position; health.ServerDied += OnServerDied; health.ServerDamaged += (info, amount) => senses.AddThreat(info, amount);
        //       SetState(MonsterState.Idle);
        public override void OnStartServer()
        {
            base.OnStartServer();
        }

        // 구현: OnStartServer 에서 구독한 이벤트 해제
        public override void OnStopServer()
        {
            base.OnStopServer();
        }

        // 구현: if (!IsServerInitialized) return; ServerTick(Time.deltaTime);
        //   [TODO: 결정 필요] 플레이어 이동을 예측(틱)으로 가면 여기도 TimeManager.OnTick 으로 맞춘다
        private void Update() { }

        // 서버 매 프레임.
        // 구현:
        //   if (State == Dead) return;
        //   if (Time.time >= _nextThinkTime) { _nextThinkTime = Time.time + Stats.thinkInterval; Think(); }   — 무거운 판단은 주기적으로
        //   switch (State) → UpdateIdle/UpdatePatrol/UpdateChase/UpdateAttack/UpdateReturn (가벼운 매 프레임 처리)
        private void ServerTick(float deltaTime) { }

        // 서버, thinkInterval 마다. 상태 전환은 전부 여기서 결정한다 (전환 표는 MonsterArchitecture.md).
        // 구현:
        //   senses.RefreshTarget();
        //   Attack 중이면 아무것도 안 함 (공격은 끝까지 간다 — 끊기는 건 사망뿐) [TODO: 결정 필요] 경직(스태거)으로 끊을지
        //   Idle/Patrol: senses.Target 있으면 → Chase
        //   Chase: 표적 없음 → Return / 집에서 leashRadius 밖 → Return / ChooseAttack() 있으면 BeginAttack
        //   Return: 집 도착(motor.HasArrived) → Idle (체력 회복 여부 [TODO: 결정 필요])
        private void Think() { }

        // 구현: Idle 오래 지속 + 순찰 지점 있으면 Patrol (없으면 제자리)
        private void UpdateIdle(float deltaTime) { }

        // 구현: 현재 순찰 지점으로 motor.MoveTo(점, Stats.walkSpeed); 도착하면 Idle
        private void UpdatePatrol(float deltaTime) { }

        // 구현: motor.MoveTo(senses.Target 위치, Stats.chaseSpeed) — 경로 재계산은 목표가 1m 이상 움직였을 때만 (매 프레임 SetDestination 금지)
        private void UpdateChase(float deltaTime) { }

        // 구현: if (_currentAttack.ServerTick(deltaTime)) { _currentAttack = null; SetState(senses.Target ? Chase : Return); }
        private void UpdateAttack(float deltaTime) { }

        // 구현: motor.MoveTo(_home, Stats.walkSpeed). 복귀 중에는 새 표적을 무시할지 [TODO: 결정 필요] (보통 무시 — 끌고 다니기 방지)
        private void UpdateReturn(float deltaTime) { }

        // 구현: 쓸 수 있는 공격 중 고른다 — a.CanUse(표적, 거리) 인 것 중 priority 가 높은 것, 같으면 무작위. 없으면 null
        private MonsterAttack ChooseAttack() { return default; }

        // 서버. 구현: motor.Stop(); _currentAttack = attack; attack.ServerBegin(senses.Target); SetState(Attack);
        //   ObserversAttackStarted(attack.Index, 표적 NetworkObject.ObjectId 또는 -1);
        private void BeginAttack(MonsterAttack attack) { }

        // 서버 → 모든 클라. 공격 예고·모션 (일회성 — 늦게 들어온 클라에게 다시 안 감)
        // 구현: animatorBridge.PlaySkill((AbilitySlot)attackIndex)  — 공격 0~2 를 공통 컨트롤러의 Skill1~3 슬롯에 맞춤
        //       _attacks[attackIndex].OnObserversTelegraph(표적 Transform)
        //   호스트: 서버 쪽에서 이미 연출하지 말 것 (Server* 엔 연출 금지 규칙 — 캐릭터와 같음)
        [ObserversRpc]
        private void ObserversAttackStarted(int attackIndex, int targetObjectId) { }

        // 서버. 구현: 이전 상태 Exit 처리(예: Attack 이면 _currentAttack.ServerCancel()) → _state.Value = next; _stateEnteredTime = Time.time;
        private void SetState(MonsterState next) { }

        // 서버, health.ServerDied. 구현: _currentAttack?.ServerCancel(); motor.Stop(); senses.ClearThreat(); SetState(Dead);
        //   Stats.corpseSeconds 뒤 ServerManager.Despawn(gameObject) — 스포너가 있으면 스포너가 리스폰을 예약하게 이벤트로 알림
        private void OnServerDied(DamageInfo lastHit) { }

        // 클라(호스트 포함). 연출만. 구현: if (asServer) return; Dead 면 콜라이더·이름표 끄기 등 / Chase 진입 시 포효 소리 등
        private void OnStateChanged(MonsterState prev, MonsterState next, bool asServer) { }

        // 에디터. 구현: 비어 있는 참조를 GetComponent 로 채움
        protected override void OnValidate()
        {
            base.OnValidate();
        }

        // 에디터 시각화. 구현: 집 위치·leashRadius 원, 현재 상태 라벨 (UnityEditor.Handles.Label)
        private void OnDrawGizmosSelected() { }
    }
}
