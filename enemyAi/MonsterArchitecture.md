# 몬스터 AI 기초 구조

전제: CharacterArchitecture.md 와 같은 프로젝트(NetWork) · FishNet 4 · Unity 6000.4 · AI Navigation 2.0.12(설치돼 있음).
스크립트는 이 폴더 (Unity 프로젝트에서는 `Assets/_Game/Scripts/Monsters/` 에 둔다) — 캐릭터 때와 같이 **본문은 비어 있고 `호출:`/`구현:` 주석만** 있다 (구현은 직접).
Unity 배치 컴파일 오류 0 확인 (FishNet 코드 생성 포함). 구현 전까지 "안 쓰는 필드/이벤트" 경고는 정상.

## 1. 원칙 세 줄

1. **AI 는 서버에서만 돈다.** 클라는 결과(위치·상태·예고 연출·체력)만 받는다. 몬스터는 소유자가 없다.
2. **판단은 주기적으로, 이동은 매 프레임.** 표적 찾기·상태 전환은 `thinkInterval`(기본 0.2초)마다 — 서버 부하를 몬스터 수에 덜 묶이게.
3. **전투 부품은 플레이어와 공유한다.** `CharacterHealth`·`Hurtbox`·`Hitbox`·`CharacterAnimatorBridge` 를 그대로 쓴다 → 플레이어가 몬스터를, 몬스터가 플레이어를 같은 경로로 때린다.

## 2. 하이어라키 (몬스터 프리팹)

```
PF_Monster_Base  (Root, Layer = Character)
│ NetworkObject
│ NetworkTransform        Client Authoritative 끔 (서버 권한)
│ NavMeshAgent            서버에서만 켜짐 (MonsterMotor 가 클라에선 끔)
│ CharacterHealth         플레이어와 같은 컴포넌트
│ CharacterAnimatorBridge 플레이어와 같은 컴포넌트·같은 Animator 파라미터 이름
│ MonsterBrain            허브 + 상태 기계
│ MonsterSenses           누구를 노릴까 (시야·어그로)
│ MonsterMotor            어떻게 갈까 (NavMesh)
├── Visual
│   └── (Model)           Animator — 모델은 프리팹에 넣어 둔다 (런타임 교체 안 함)
├── Attacks               MonsterAttack 컴포넌트 담는 상자 (캐릭터 Abilities 와 같은 방식)
│   ├── Attack_Swing      MeleeSwingAttack
│   └── Attack_Charge     ChargeAttack (보스)
├── Sockets               루트 기준 — 서버 판정용
│   ├── Eyes              시야 원점 (MonsterSenses.eyes)
│   ├── Center
│   └── Feet
├── Combat
│   ├── Hurtbox           CapsuleCollider(isTrigger) + Rigidbody(isKinematic) + Hurtbox
│   │                     Layer = Hurtbox, Tag = Enemy, Hurtbox.core 는 비움
│   └── Hitboxes
│       └── MeleeHitbox   Hitbox (owner 비움)
└── (머리 위 체력바)       CharacterNameplate 는 CharacterCore 전용이라 그대로는 못 씀 [TODO]
```

- **Tag = Enemy** 는 기존 규칙 그대로다 — 지금 쓰는 `AttackKnife` 가 `CompareTag("Enemy")` 로 적을 알아본다.
- **Hurtbox 에 kinematic Rigidbody** 를 붙이는 이유: 칼(트리거) ↔ Hurtbox(트리거)끼리 `OnTriggerEnter` 가 나려면 한쪽에 Rigidbody 가 필요하다.
- 씬에는 `MonsterSpawner` (+ NetworkObject) 를 둔다. 몬스터 프리팹은 DefaultPrefabObjects 에 등록돼 있어야 스폰된다.

## 3. 스크립트

| 파일 | 역할 |
|---|---|
| [MonsterDefinition.cs](MonsterDefinition.cs) | ScriptableObject. 종마다 다른 숫자: 체력·속도·시야·추격 포기 거리·판단 주기 (`MonsterStats`) |
| [MonsterBrain.cs](MonsterBrain.cs) | 허브 + 서버 FSM. 상태 `MonsterState` 를 SyncVar 로 클라에 알림. 공격 예고 RPC |
| [MonsterSenses.cs](MonsterSenses.cs) | 표적 찾기 (Hurtbox 물리 쿼리 + 시야각 + 시선 가림), 위협치(어그로) |
| [MonsterMotor.cs](MonsterMotor.cs) | NavMeshAgent 이동. 서버만 Agent 켬, 클라는 위치 변화로 애니 속도 계산 |
| [MonsterAttack.cs](Attacks/MonsterAttack.cs) | 공격 베이스. 선딜 → 판정 → 후딜, 쿨다운, 사용 조건 |
| [MeleeSwingAttack.cs](Attacks/MeleeSwingAttack.cs) | 예시: 근접 휘두르기 (공용 Hitbox 사용) |
| [ChargeAttack.cs](Attacks/ChargeAttack.cs) | 예시: 보스 돌진 — 맵의 `ArenaObstacle.ReceiveBossCharge()` 와 연결 |
| [MonsterSpawner.cs](MonsterSpawner.cs) | 서버가 스폰 지점에 몬스터 생성, 죽으면 일정 시간 뒤 다시 생성 |

## 4. 상태 기계

`Think()` (thinkInterval 마다) 가 전환을 결정하고, `UpdateXxx()` (매 프레임) 가 그 상태에서 할 일을 한다.

| 지금 | 조건 | 다음 |
|---|---|---|
| Idle | 표적 발견 | Chase |
| Idle | 한동안 대기 + 순찰 지점 있음 | Patrol |
| Patrol | 표적 발견 | Chase |
| Patrol | 순찰 지점 도착 | Idle |
| Chase | 쓸 수 있는 공격 있음 (`CanUse`) | Attack |
| Chase | 표적 잃음 (죽음 / `loseTargetRange` 밖 / `forgetSeconds` 동안 못 봄) | Return |
| Chase | 집에서 `leashRadius` 밖 | Return |
| Attack | 공격 끝 (후딜까지) | 표적 있으면 Chase, 없으면 Return |
| Return | 집 도착 | Idle |
| (아무 상태) | `CharacterHealth.ServerDied` | Dead → `corpseSeconds` 뒤 디스폰 |

- Attack 중에는 새 판단을 안 한다 — 공격은 끝까지 간다 (끊는 건 사망뿐). 경직으로 끊을지는 [TODO].
- Return 중에는 보통 새 표적을 무시한다 — 플레이어가 몬스터를 끌고 다니는 것 방지 [TODO].
- 표적 선택: 위협치(받은 데미지 합)가 가장 높은 플레이어, 같으면 가까운 쪽. 안 보이는 곳에서 맞아도 표적이 된다.

## 5. 공격

한 번의 공격 = **선딜(Windup) → 판정(Active) → 후딜(Recovery)**. 시간은 애니메이션 이벤트가 아니라 컴포넌트의 초 단위 숫자로 잰다 (전용 서버는 애니메이션을 안 돌릴 수 있다).

| 단계 | 서버 | 클라 |
|---|---|---|
| 선딜 | 표적 쪽으로 몸 돌림, 방향 고정(돌진) | `OnObserversTelegraph` — 바닥 경고, 몸 번쩍임, 공격 모션 시작 |
| 판정 | Hitbox 열기 / 돌진 이동·충돌 검사 → `ServerApplyDamage` | — (체력 SyncVar 로 결과만) |
| 후딜 | 아무것도 안 함 (빈틈) | — |

- 플레이어가 피할 수 있게 하는 핵심이 선딜이다. 선딜이 짧을수록 어렵다.
- 애니메이션: 캐릭터와 같은 공통 컨트롤러 구조를 쓴다. 공격 0/1/2 → `Skill1/2/3` 슬롯 (`Bridge.PlaySkill((AbilitySlot)index)`). 공격이 3개를 넘으면 컨트롤러에 범용 슬롯을 더 만든다 (CharacterArchitecture.md 4-4).

## 6. 네트워크 흐름

| 무엇 | 방법 | 늦게 들어온 클라 |
|---|---|---|
| 위치·회전 | NetworkTransform (서버 → 클라) | 받음 |
| AI 상태 | `MonsterBrain._state` SyncVar → `OnStateChanged` (연출) | 받음 |
| 공격 예고 | `ObserversAttackStarted(공격번호, 표적 ID)` RPC | 안 받음 (일회성이라 괜찮음) |
| 체력·사망 | `CharacterHealth` SyncVar | 받음 |
| 이동 애니 | 클라가 위치 변화량으로 속도 계산 → `Bridge.SetLocomotion` | — |

- 호스트: 서버 코드와 클라 코드가 한 프로세스에서 돈다 → **Server\* 에는 연출을 넣지 않는다** (캐릭터와 같은 규칙).
- 클라에서 NavMeshAgent 를 켜 두면 NetworkTransform 과 서로 당겨서 떨린다 → `MonsterMotor.Initialize` 에서 서버만 켠다.

## 7. 플레이어 ↔ 몬스터 피격 규칙

| 공격자 | 맞히는 대상 |
|---|---|
| 플레이어 (Hitbox·투사체·AttackKnife) | `Hurtbox.IsEnemy` (Tag = Enemy) 인 것만 |
| 몬스터 (Hitbox·돌진) | `IsEnemy` 가 아닌 Hurtbox 만 |

데미지는 항상 `hurtbox.Health.ServerApplyDamage(...)` 로 들어간다 (서버에서만).

**이번에 공유 부품에 바꾼 것** (캐릭터 스켈레톤, 모두 주석 수준 — 프리팹 연결은 그대로):
- `CharacterHealth.Initialize(CharacterCore)` → **`Initialize(float maxHealth)`**. 체력이 허브(CharacterCore)를 모르게 해서 몬스터도 쓸 수 있게.
- `CharacterHealth` 에 서버 이벤트 추가: **`ServerDamaged(info, 깎인 양)`** (어그로), **`ServerDied(info)`** (이동 잠금·능력 취소·AI 정지는 구독자가).
- `CharacterHealth` 는 피격·사망 모션을 같은 오브젝트의 `CharacterAnimatorBridge` 로 직접 건다 (없으면 생략).
- `Hurtbox.Health` (부모의 CharacterHealth), `Hurtbox.IsEnemy` 추가. `Hurtbox.core` 는 플레이어만 채운다.
- `CharacterCore`·`AbilityController`·`Hitbox` 주석을 위 API 에 맞게 갱신.

## 8. 맵(포셔니어 초원)과 연결할 곳

- **NavMesh 굽기**: 지형에 NavMeshSurface 를 붙여 굽는다. 맵 팀 원본 씬을 건드리지 않으려면 `Meadow_NetTest` 쪽에서 [TODO: 결정 필요].
- **보스 돌진**: `ChargeAttack` 이 아레나의 `ArenaObstacle.ReceiveBossCharge()` 를 부른다 — 맵 팀이 남긴 연결 지점 그대로.
- **아레나**: `MeadowMap.arenaCenter` 를 보스의 집(home)·스폰 지점으로.
- **데모 경계**: 몬스터 목적지를 `MeadowMap.ReachableEdge` 로 경계 안에 잘라 넣을지 [TODO].

## 9. 새 몬스터 만들기

- [ ] 모델 FBX(Humanoid 또는 Generic) 임포트, 공통 컨트롤러 구조의 Override Controller 만들기
- [ ] `PF_Monster_Base` 를 만들고(2장 구조) 그걸로 Prefab Variant
- [ ] Visual 아래 모델, NavMeshAgent 반지름·높이, Hurtbox 캡슐 크기, Sockets/Eyes 위치 조정
- [ ] `MD_이름` (Monster Definition) 만들고 `MonsterBrain.definition` 에 연결
- [ ] Attacks 아래 공격 컴포넌트 추가, 사거리·쿨다운·선딜 숫자 조정 (0~2번 = Skill1~3 모션)
- [ ] Hurtbox 오브젝트 Tag = Enemy, Rigidbody isKinematic 확인
- [ ] `Tools > Fish-Networking > Utility > Refresh Default Prefabs` 로 등록 확인
- [ ] 씬의 `MonsterSpawner.monsterPrefab` 에 지정, 스폰 지점 배치, NavMesh 굽기
- [ ] 호스트 + 클라로: 발견 → 추격 → 공격 예고 → 피격 → 사망·리스폰, 집에서 멀어지면 복귀, 늦게 들어온 클라에서 상태·체력 확인

## 10. 지금 쓰는 prototype 플레이어와의 관계

`Meadow_NetTest` 가 스폰하는 `prototype` 에는 `CharacterHealth`·`Hurtbox` 가 없다 → **몬스터가 표적으로 찾지 못한다.**
쓰려면 prototype 에 `CharacterHealth` (루트) + `Combat/Hurtbox` (트리거 캡슐, Layer = Hurtbox, Tag 는 Enemy 아님) 를 붙이고,
누군가 `health.Initialize(최대 체력)` 을 불러야 한다 (예: `PlayerController.OnStartNetwork`). 반대 방향(prototype 의 칼 → 몬스터)은 Tag = Enemy 만으로 감지까지 된다 (데미지 연결은 `AttackKnife` 에서 `hurtbox.Health` 로).

## 11. [TODO: 결정 필요] 모음

| 항목 | 위치 | 선택지 |
|---|---|---|
| 순찰 | MonsterBrain | 쓴다(지점 배열) / 제자리 대기 |
| 공격 끊김 | MonsterBrain.Think | 사망만 / 일정 데미지 누적 시 경직 |
| 복귀 중 표적 | MonsterBrain.UpdateReturn | 무시 / 다시 추격 |
| 복귀 후 회복 | MonsterBrain | 전부 회복 / 그대로 |
| 보스 패턴 | MonsterBrain | FSM + 체력 구간 페이즈 / Behaviour Tree |
| 판단 시계 | MonsterBrain.Update | Update / FishNet TimeManager.OnTick |
| NavMesh 굽는 씬 | MonsterMotor | 맵 원본 / 테스트 씬 |
| 경계 밖 플레이어 | MonsterSenses | 무시 / 추격 |
| 바위 돌진 충돌 | ChargeAttack | 그냥 멈춤 / 보스 기절 |
| 몬스터 체력바 | (없음) | CharacterNameplate 일반화 / 몬스터 전용 |
