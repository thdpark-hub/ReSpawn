using System;
using UnityEngine;

namespace Game.Monsters
{
    /// <summary>
    /// 몬스터 1종의 데이터. 캐릭터의 CharacterDefinition 과 같은 역할 — "종마다 다른 숫자"만 담고 로직은 없다.
    /// 공격별 수치(사거리·쿨다운·선딜)는 데이터가 아니라 Attacks 아래 MonsterAttack 컴포넌트에 둔다 (캐릭터 능력과 같은 방식).
    /// 생성: Create > Game/Monster Definition
    /// </summary>
    [CreateAssetMenu(fileName = "MD_NewMonster", menuName = "Game/Monster Definition")]
    public sealed class MonsterDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private MonsterStats stats = MonsterStats.Default;
        [Tooltip("보스면 체력바·페이즈 연출 등을 켠다")]
        [SerializeField] private bool isBoss;

        public string DisplayName => displayName;
        public MonsterStats Stats => stats;
        public bool IsBoss => isBoss;

        // 에디터 검증. 구현: 거리 관계가 맞는지 경고 —
        //   (가장 긴 공격 사거리) < sightRange <= loseTargetRange <= leashRadius, thinkInterval > 0
        private void OnValidate() { }
    }

    [Serializable]
    public struct MonsterStats
    {
        public float maxHealth;
        [Tooltip("m/s, 순찰")] public float walkSpeed;
        [Tooltip("m/s, 추격")] public float chaseSpeed;
        [Tooltip("deg/s")] public float turnSpeed;

        [Header("감지")]
        [Tooltip("m, 이 안에 들어온 플레이어를 발견")] public float sightRange;
        [Tooltip("deg, 정면 시야각. 360 이면 사방")] public float sightAngle;
        [Tooltip("m, 표적이 이보다 멀어지면 놓침 (sightRange 보다 크게 — 경계에서 깜빡임 방지)")] public float loseTargetRange;
        [Tooltip("초, 시야에서 사라진 표적을 기억하는 시간")] public float forgetSeconds;

        [Header("영역")]
        [Tooltip("m, 스폰 지점(집)에서 이만큼 멀어지면 추격을 포기하고 복귀")] public float leashRadius;

        [Header("서버 부하")]
        [Tooltip("초, 표적 찾기·판단 주기. 이동은 매 프레임, 판단은 이 주기로")] public float thinkInterval;
        [Tooltip("초, 사망 후 디스폰까지")] public float corpseSeconds;

        // 새 자산 기본값 (임시 수치)
        public static MonsterStats Default => new MonsterStats
        {
            maxHealth = 120f, walkSpeed = 2f, chaseSpeed = 4.5f, turnSpeed = 360f,
            sightRange = 14f, sightAngle = 140f, loseTargetRange = 22f, forgetSeconds = 4f,
            leashRadius = 30f, thinkInterval = 0.2f, corpseSeconds = 5f,
        };
    }
}
