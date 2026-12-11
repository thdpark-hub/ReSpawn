# CharacterBase — 플레이어 캐릭터 더미 사용법

4명의 캐릭터가 공유하는 **더미 프리팹 + 스크립트 틀**이다. 캐릭터마다 다른 것(외형·애니메이션·스탯·특수 기능)만 Prefab Variant 에서 바꾼다.

- 로직 스크립트는 **본문이 빈 틀**이다. 각 메서드의 `호출:`(누가 부르나)·`구현:`(무엇을 넣나) 주석을 보고 직접 채운다.
- 카메라·HUD 연결 스크립트 5개는 **완성본**이다: `LocalPlayerBinder`, `PlayerCameraRig`, `PlayerHUD`, `SkillSlotView`, `CharacterNameplate`.
- 설계 이유·애니메이터 표·멀티플레이 방식 비교는 [CharacterArchitecture.md](CharacterArchitecture.md). 이 README 는 **쓰는 법**만 다룬다.

---

## 1. 프로젝트에 넣기

| 필요한 것 | 비고 |
|---|---|
| Unity 6000.4 | 더 새 버전에서 저장한 자산은 6000.4 에서 안 열릴 수 있다 |
| FishNet 4, Cinemachine 3.1, Input System, TextMesh Pro | NetWork 프로젝트에는 다 있다 |
| 레이어 **8 = Character**, **10 = Hurtbox** | 프리팹이 레이어 **번호**로 저장돼 있어 번호까지 같아야 한다 |

1. 이 폴더를 `.meta` 파일까지 통째로 `Assets/` 아래에 넣는다 (`Assets/_Game` 이름이면 문서 경로와 같다).
   `.meta` 를 빼면 프리팹의 스크립트가 전부 Missing 이 된다.
2. `PF_Character_Base` 의 CharacterInput 에서 Move / Jump / Sprint 를 그 프로젝트의 `InputSystem_Actions` 로 다시 지정한다 (다른 프로젝트에서는 비어 있다).
3. Skill1 / Skill2 / Ultimate 입력 액션은 아직 없다 — `InputSystem_Actions` 에 추가하고 CharacterInput 에 연결한다.

## 2. 씬에 붙이기

1. **Main Camera** 에 `CinemachineBrain` 을 붙인다.
2. `Prefabs/Camera/PF_PlayerFollowCamera` 와 `Prefabs/UI/PF_PlayerHUD` 를 씬에 **하나씩** 놓는다.
3. NetworkManager 의 **PlayerSpawner → Player Prefab** 에 캐릭터 Variant 를 넣는다.
   `PF_Character_Base` 자체는 Visual 이 비어 있어 화면에 보이지 않는다.
4. 프리팹 등록 확인: `Tools > Fish-Networking > Utility > Refresh Default Prefabs`.
5. 호스트를 시작하면 **내 캐릭터에만** 카메라·HUD·입력이 붙는다 (LocalPlayerBinder 가 자동으로).

> 아직 안 되는 것: 이동·점프·스킬·체력 감소. `CharacterMovement`, `CharacterInput`, `CharacterHealth`, `AbilityController` 를 구현해야 동작한다.

## 3. 새 캐릭터 만들기 (요약 — 자세한 체크리스트는 CharacterArchitecture.md 5장)

1. **외형 프리팹**: FBX(Humanoid)를 씬에 놓고 → 모델 루트에 Animator 확인 → 손·머리 본 아래에 빈 오브젝트 `Socket_RightHand`, `Socket_LeftHand`, `Socket_Head` → 콜라이더 제거
   → `Prefabs/Models/` 로 끌어다 **Prefab Variant** 로 저장 (`PF_Model_CharA`).
2. `PF_Character_Base` 우클릭 › Create › **Prefab Variant** → `Prefabs/Characters/PF_Char_A`.
3. Variant 를 열고 **`Visual` 의 첫 번째 자식**으로 외형 프리팹을 넣는다 (Position/Rotation 0).
4. `Create > Animator Override Controller` → 베이스 컨트롤러 지정 → `__플레이스홀더` 칸마다 클립.
5. `Create > Game/Character Definition` → ID·이름·모델·Override Controller·스탯·아이콘·능력 정보 → Variant 의 CharacterCore 에 연결.
6. `Abilities` 아래 자식마다 능력 컴포넌트 추가, Slot 지정 (Skill1 / Skill2 / Ultimate).
7. 키·몸집에 맞게 아래 5장의 값들을 조정.

**외형 프리팹 위치 정리**

| 무엇 | 어디 |
|---|---|
| FBX·텍스처·머티리얼 | `Models/CharA/` |
| 외형 프리팹 파일 | `Prefabs/Models/PF_Model_CharA.prefab` |
| 하이어라키 | **캐릭터 Variant** 의 `Visual` 첫 번째 자식 — 베이스에 넣으면 4명이 다 그 외형이 된다 |

---

## 4. 요소별 용도와 바꿀 때 영향

먼저 **어디서 고치느냐**:

| 고치는 곳 | 영향 범위 |
|---|---|
| 씬 하이어라키의 인스턴스 | 그 오브젝트만 (Overrides › Apply 해야 프리팹에 반영) |
| `PF_Character_Base` (더블클릭) | 모든 캐릭터 Variant |
| `PF_Char_A` 같은 Variant | 그 캐릭터만 |

공통 구조는 베이스에서, 키·크기·위치는 Variant 에서. 오브젝트 **이름은 대부분 바꿔도 된다** (스크립트가 인스펙터 참조로 연결) — 예외는 `Sockets` 아래 4개와 모델 안 `Socket_*` 마커 (이름으로 찾는다).

### 루트 `PF_Character_Base` (레이어 Character)

| 컴포넌트 | 용도 | 바꾸거나 지우면 |
|---|---|---|
| NetworkObject | 네트워크 객체 | 지우면 스폰 불가, 등록 목록에서 빠짐 |
| NetworkTransform | 위치 동기화 (Client Authoritative 켜짐 = 소유자가 움직임) | 끄면 소유자 이동이 다른 화면에서 멈춰 보임. 서버 예측 방식으로 가면 제거 |
| CharacterController | 이동 충돌 캡슐 (height 1.8 / radius 0.3 / center y 0.9) | 아래 5장 표대로 다른 값도 같이 |
| CharacterCore 외 캐릭터 스크립트 | 공통 로직. Core 가 참조를 들고 초기화 순서를 정함 | 하나라도 지우면 Core 참조가 비어 구현 후 NullReference. 컴포넌트 순서는 상관없음 |
| **CharacterInput (꺼짐)** | 내 키보드 입력 | **켜 두면 안 된다** — 남의 캐릭터까지 내 입력을 읽어 다 같이 움직임 |
| LocalPlayerBinder | 내 캐릭터일 때 카메라·HUD·입력 연결 | 지우면 카메라·HUD 가 안 붙음 |

- 루트 레이어를 Default 로 바꾸면 바닥 검사가 자기 캡슐을 땅으로 인식 → 공중에서도 항상 착지 상태.

### 자식 오브젝트

| 요소 | 용도 | 바꿀 때 영향 |
|---|---|---|
| `Visual` | 외형 모델 자리 (베이스는 비어 있음) | 모델은 **첫 번째 자식**이어야 함 (코드가 첫 자식을 모델로 봄). 정면이 +Z 가 아니면 루트가 아니라 **Visual 을** 돌린다 |
| `Abilities` | 특수 기능 상자. 이 아래(꺼진 것 포함) CharacterAbility 를 모음 | 밖에 두면 인식 안 됨. 오브젝트를 꺼도 수집됨 — 빼려면 컴포넌트 삭제. 같은 Slot 두 개는 오류 |
| `Sockets/Center` (0, 1.2, 0) | 범위 판정 중심 | 판정 중심 이동 |
| `Sockets/Overhead` (0, 2.1, 0) | 머리 위 이펙트 | 이펙트 위치만 |
| `Sockets/ProjectileOrigin` (0, 1.4, 0.5) | 서버 발사 원점 | 실제 탄 위치 + 서버의 원점 오차 검사 기준이 같이 이동 |
| `Sockets/Feet` (0, 0, 0) | 바닥 범위기 중심 | 범위가 뜨거나 가라앉음 |
| `GroundCheck` (0, 0.2, 0), 반경 0.25 | 바닥 검사 구 (발밑 5cm 까지) | 올리면 점프 불가·낙하 모션 / 내리거나 반경 키우면 공중 점프·계단 깜빡임 / 반경 ≥ 0.3 이면 벽을 땅으로 인식 |
| `CameraTarget` (0, 1.6, 0) | 카메라가 따라가고 보는 점 | 카메라 높이·조준 기준 이동. 머리 본에 붙이면 걸을 때 화면이 흔들림 |
| `Combat/Hurtbox` 트리거 캡슐 (radius 0.35), 레이어 Hurtbox | 맞는 판정 | 크기 = 맞는 크기. Is Trigger 끄면 자기 캡슐과 부딪혀 이동이 튐. 레이어 바꾸면 공격이 안 맞음 |
| `Combat/Hitboxes/MeleeHitbox` (0, 1, 0.8), 반크기 (0.6, 0.6, 0.8) | 근접 공격 사거리 (콜라이더 없음이 정상) | 무기 길이에 맞춰 Variant 에서 조정 |
| `NameplateAnchor` (0, 2.2, 0) / `Nameplate` | 머리 위 이름·체력바 (World Canvas, scale 0.01) | 회전은 매 프레임 카메라 쪽으로 덮어씀. `Name`, `HealthBar/Fill` 은 지우면 오류. Fill 은 Filled + 스프라이트 필요 |

### 씬 프리팹

| 프리팹 | 조정할 곳 | 주의 |
|---|---|---|
| `PF_PlayerFollowCamera` | Orbital Follow **Radius 4** = 거리 / Input Axis Controller Gain = 마우스 감도·반전 / Deoccluder = 벽 뚫림 방지 (Character·Hurtbox·UI·Ignore Raycast 제외) | 씬에 하나만 (두 번째는 스스로 꺼짐). Main Camera 에 CinemachineBrain 필수 |
| `PF_PlayerHUD` | 위치·색·크기 자유. 스킬 칸의 **Slot** 값이 보여 줄 능력을 정함 | PlayerHUD 가 붙은 **루트를 끄지 말 것** (연결 실패). `Content` 는 시작 시 숨겨졌다가 내 캐릭터가 생기면 보임 |

## 5. 키·몸집이 다른 캐릭터: Variant 에서 같이 맞출 값

| 바꾸는 것 | 같이 맞출 것 |
|---|---|
| CharacterController height | center.y (= height / 2), Hurtbox 캡슐, CameraTarget y, NameplateAnchor y, Sockets 의 Center·Overhead·ProjectileOrigin y |
| CharacterController radius | GroundCheck 반경 (radius 보다 작게), Hurtbox 반경 |
| 무기 길이 | MeleeHitbox 위치·반크기 |

## 6. 스탯 (CharacterDefinition › Base Stats)

| 값 | 기본 | 뜻 |
|---|---|---|
| maxHealth | 100 | 최대 체력 (`CharacterHealth.Initialize` 로 전달) |
| moveSpeed | 4 | 걷기 m/s |
| sprintMultiplier | 1.5 | 달리기 배율 |
| jumpHeight | 1.2 | 점프 높이 m |
| turnSpeed | 720 | 회전 deg/s |

능력별 숫자(쿨다운·아이콘)는 Definition 의 Abilities 목록, 능력 고유 값(대시 거리 등)은 능력 컴포넌트 인스펙터.

## 7. 자주 하는 실수

- CharacterInput 을 켠 채 저장 → 모든 캐릭터가 내 입력을 받음.
- `.meta` 없이 복사 → 스크립트 전부 Missing.
- 레이어 번호가 다른 프로젝트에 넣음 → 바닥 검사·피격이 엉뚱하게 동작.
- 바닥용 레이어를 새로 만들었는데 GroundCheck 마스크(CharacterMovement › Ground Mask)에 안 넣음 → 그 위에서 공중 판정. (Unity 가 마스크를 "이름 있는 레이어만" 으로 다시 저장해서, 새 레이어는 자동으로 포함되지 않는다.)
- 소켓 이름 변경 → 코드가 못 찾고 루트로 대체.
- 모델 정면을 루트 회전으로 맞춤 → 이동 방향까지 돌아감.
- Visual 아래에 이펙트를 모델보다 먼저 넣음 → 그걸 모델로 착각.
- 씬에 카메라·HUD 프리팹을 두 개씩 놓음.
- Server\* 메서드에 연출(이펙트·소리)을 넣음 → 호스트에서 두 번 나옴.

## 8. 관련 문서

- [CharacterArchitecture.md](CharacterArchitecture.md) — 설계 전체 (하이어라키 트리, 애니메이터 파라미터·상태 표, 멀티플레이 방식 비교, 결정 필요 목록)
- [../enemyAi/README.md](../enemyAi/README.md) — 몬스터 AI 사용법 (체력·피격 부품을 이 폴더와 공유)
