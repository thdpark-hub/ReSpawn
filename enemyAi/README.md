# enemyAi — 몬스터 AI 사용법

서버에서만 도는 몬스터 AI 의 **스크립트 틀**이다: 상태 기계(`MonsterBrain`), 감지(`MonsterSenses`), 이동(`MonsterMotor`), 공격(`MonsterAttack` + 예시 2개), 스포너(`MonsterSpawner`), 데이터(`MonsterDefinition`).

- 본문은 **비어 있다**. 각 메서드의 `호출:`·`구현:` 주석을 보고 직접 채운다. 구현 전에는 값을 바꿔도 몬스터가 움직이지 않는다.
- 설계 이유·상태 전환 표·네트워크 흐름은 [MonsterArchitecture.md](MonsterArchitecture.md). 이 README 는 **세팅과 값 조정**을 다룬다.
- 몬스터 프리팹은 아직 없다 — 아래 2장 순서로 만든다.

---

## 1. 프로젝트에 넣기

| 필요한 것 | 이유 |
|---|---|
| **[CharacterBase](../CharacterBase/README.md) 폴더** | 체력(`CharacterHealth`)·피격(`Hurtbox`/`Hitbox`)·애니메이션 브리지를 플레이어와 공유한다. 없으면 컴파일 안 됨 |
| AI Navigation 패키지 2.x | NavMeshAgent 이동, NavMeshSurface 굽기 (NetWork 에는 2.0.12 설치됨) |
| FishNet 4 | 서버 권한 AI, 스폰 |
| 태그 **Enemy** | 몬스터 진영 표시 (NetWork 에 이미 있음 — 기존 `AttackKnife` 가 쓰는 태그) |

이 폴더를 `.meta` 까지 통째로 `Assets/_Game/Scripts/Monsters/` 에 넣는다.

## 2. 몬스터 하나 세팅하기

1. **프리팹 루트** (레이어 Character): `NetworkObject`, `NetworkTransform` (**Client Authoritative 끔**), `NavMeshAgent`, `CharacterHealth`, `CharacterAnimatorBridge`, `MonsterBrain`, `MonsterSenses`, `MonsterMotor`.
2. **자식**:
   - `Visual/모델` — Animator 가 모델 루트에. 모델은 프리팹에 넣어 둔다 (런타임 교체 안 함).
   - `Attacks/` — 공격마다 자식 하나에 공격 컴포넌트.
   - `Sockets/Eyes` — 시야 원점 (눈높이, 루트 기준).
   - `Combat/Hurtbox` — CapsuleCollider(Is Trigger) + **Rigidbody(Is Kinematic)** + `Hurtbox`, 레이어 **Hurtbox**, 태그 **Enemy**, `core` 칸은 비움.
   - `Combat/Hitboxes/MeleeHitbox` — `Hitbox` (owner 칸 비움, Hurtbox Mask = Hurtbox).
3. **연결**: MonsterBrain 의 Health·Senses·Motor·Animator Bridge·Attacks Container 칸, Senses 의 Eyes 칸, 공격의 Hitbox 칸.
4. **데이터**: `Create > Game/Monster Definition` → 값 조정(3장) → MonsterBrain › Definition.
5. **NavMesh**: 맵 지형에 `NavMeshSurface` 를 붙이고 Bake. 맵 팀 원본 씬을 건드리지 않으려면 테스트 씬에서.
6. **스폰**: 씬에 빈 오브젝트 + `NetworkObject` + `MonsterSpawner` → Monster Prefab, Spawn Points 지정.
   `Tools > Fish-Networking > Utility > Refresh Default Prefabs` 로 몬스터 프리팹 등록 확인.

## 3. 값 조정 — `MonsterDefinition › Stats`

| 값 | 기본 | 뜻 | 올리면 / 내리면 |
|---|---|---|---|
| maxHealth | 120 | 최대 체력 | 오래 버팀 / 빨리 죽음 |
| walkSpeed | 2 | 순찰·복귀 속도 m/s | |
| chaseSpeed | 4.5 | 추격 속도 m/s | 플레이어 걷기보다 빠르면 걸어서는 못 도망감 (CharacterBase 기본 4, 지금 prototype 은 5·달리기 8) |
| turnSpeed | 360 | 회전 deg/s | 낮으면 옆으로 돌면 공격을 피하기 쉬움 |
| sightRange | 14 | 발견 거리 m | 멀리서도 달려옴 / 가까이 가야 반응 |
| sightAngle | 140 | 정면 시야각 (360 = 사방) | 낮으면 뒤로 몰래 접근 가능 |
| loseTargetRange | 22 | 이보다 멀어지면 추격 포기 | sightRange 보다 **크게** — 같으면 경계에서 쫓다 말다 깜빡임 |
| forgetSeconds | 4 | 시야에서 사라진 표적을 기억하는 시간 | 길면 숨어도 계속 찾음 |
| leashRadius | 30 | 집에서 이만큼 멀어지면 복귀 | 짧으면 끌고 다니기 어려움 |
| thinkInterval | 0.2 | 표적 찾기·판단 주기 (초) | 낮으면 반응 빠르지만 서버 부하 ↑ (몬스터 수 × 초당 횟수) |
| corpseSeconds | 5 | 사망 후 사라지기까지 (초) | |

**거리 관계를 지킨다**: (가장 긴 공격 사거리) < `sightRange` ≤ `loseTargetRange` ≤ `leashRadius`.

## 4. 공격 값 — `Attacks` 아래 공격 컴포넌트

| 값 | 기본 | 뜻 |
|---|---|---|
| minRange / maxRange | 0 / 2.5 | 이 거리 안에서만 쓴다 |
| cooldown | 2 | 다시 쓰기까지 (초) |
| priority | 0 | 여러 공격이 가능하면 높은 것 먼저 (같으면 무작위) |
| **windup** | 0.6 | 선딜 = **예고 시간**. 짧을수록 피하기 어렵다 |
| active | 0.2 | 데미지가 들어가는 시간 |
| recovery | 0.8 | 후딜 = 플레이어 반격 시간 |
| damage | 15 | 한 번 맞을 때 데미지 |

- 공격 순서(Attacks 아래 0/1/2번째) = 애니메이터 **Skill1/2/3** 슬롯 모션. 3개를 넘으면 컨트롤러에 범용 슬롯을 더 만든다.
- `ChargeAttack`(보스 돌진) 추가 값: chargeSpeed 14 (돌진 m/s), hitRadius 1.2, hitMask. 아레나 나무·바위(`ArenaObstacle`)에 부딪히면 `ReceiveBossCharge()` 를 부른다.

## 5. 나머지 컴포넌트 값

| 컴포넌트 | 값 | 설정 |
|---|---|---|
| MonsterSenses | Hurtbox Mask | **Hurtbox 레이어만** |
| | Obstacle Mask | 지형·바위·나무. **Character·Hurtbox 는 빼기** (빼지 않으면 다른 플레이어 몸이 시야를 가림) |
| | Eyes / Max Candidates | 시야 원점 / 한 번에 검사할 후보 수 (16) |
| MonsterMotor | Repath Distance | 표적이 이만큼(1m) 움직였을 때만 경로 재계산 |
| NavMeshAgent | Stopping Distance | 공격 **maxRange 보다 작게** — 크면 사거리 밖에서 멈춰 공격을 못 함 |
| | Radius / Height | 몸집에 맞게 (Hurtbox 와 비슷하게) |
| MonsterSpawner | Max Alive / Respawn Delay | 동시에 살아 있는 수 (3) / 죽은 뒤 다시 나오기까지 (20초) |
| MonsterDefinition | Is Boss | 보스 체력바·페이즈 연출용 표시 |

## 6. 보스 만들 때

- 집(Home) = 스폰 위치 → 아레나 중앙(`MeadowMap.arenaCenter`)에 스폰 지점을 둔다.
- `ChargeAttack` + 근접 공격을 섞고, 체력 구간마다 쓸 공격을 바꾸는 "페이즈"는 MonsterBrain 위에 얹는다 (MonsterArchitecture.md 11장 결정 필요).
- leashRadius 를 아레나 반지름 정도로 — 아레나 밖으로 끌려 나가지 않게.

## 7. 자주 하는 실수

- Hurtbox 태그를 Enemy 로 안 함 → 플레이어 공격이 안 맞고 `AttackKnife` 도 감지 못 함.
- Hurtbox 에 Rigidbody 없음 → 칼(트리거) ↔ Hurtbox(트리거) `OnTriggerEnter` 가 안 남.
- NetworkTransform 의 Client Authoritative 를 켜 둠 → 소유자 없는 몬스터가 안 움직임.
- Obstacle Mask 에 Character 포함 → 플레이어끼리 서로 가려 몬스터가 못 봄.
- Stopping Distance ≥ 공격 사거리 → 다가와서 쳐다만 봄.
- 몬스터 프리팹 미등록 → 스폰 안 됨 (Refresh Default Prefabs).
- Server\* 쪽에 이펙트·소리 → 호스트에서 두 번 나옴 (연출은 `OnObserversTelegraph` 에서만).
- 지금 NetWork 에서 쓰는 **prototype 플레이어는 표적이 안 된다** — `CharacterHealth` + `Hurtbox` 가 없다. 붙이는 법은 MonsterArchitecture.md 10장.

## 8. 구현 후 확인 순서

호스트 + 클라이언트로: 발견 → 추격 → 공격 예고 → 피격 → 사망·리스폰 / 집에서 멀어지면 복귀 / 늦게 접속한 클라에서 상태·체력이 맞는지.
씬 뷰에서 몬스터를 선택하면 시야 범위·공격 사거리·복귀 반경 기즈모가 보이게 `OnDrawGizmosSelected` 를 구현해 두면 조정이 쉽다.

## 9. 관련 문서

- [MonsterArchitecture.md](MonsterArchitecture.md) — 설계 전체 (상태 전환 표, 네트워크 흐름, 피격 규칙, 결정 필요 목록)
- [../CharacterBase/README.md](../CharacterBase/README.md) — 플레이어 캐릭터 더미 사용법
