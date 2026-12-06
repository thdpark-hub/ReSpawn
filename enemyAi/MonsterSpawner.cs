using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;

namespace Game.Monsters
{
    /// <summary>
    /// 씬에 두는 몬스터 스포너 (이 오브젝트에도 NetworkObject 가 있어야 OnStartServer 가 온다).
    /// 서버만 몬스터를 만든다. 몬스터 프리팹은 DefaultPrefabObjects 에 등록돼 있어야 스폰된다.
    /// </summary>
    public sealed class MonsterSpawner : NetworkBehaviour
    {
        [SerializeField] private NetworkObject monsterPrefab;
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [SerializeField] private int maxAlive = 3;
        [Tooltip("초, 죽은 뒤 다시 나오기까지")]
        [SerializeField] private float respawnDelay = 20f;

        private readonly List<MonsterBrain> _alive = new List<MonsterBrain>();
        private readonly List<float> _respawnAt = new List<float>();

        // 서버 시작 시. 구현: maxAlive 만큼 ServerSpawnAt(spawnPoints[i % 길이])
        public override void OnStartServer()
        {
            base.OnStartServer();
        }

        // 구현: 남은 몬스터 정리는 FishNet 이 서버 종료 때 디스폰하므로 목록만 비움
        public override void OnStopServer()
        {
            base.OnStopServer();
        }

        // 구현: var nob = Instantiate(monsterPrefab, point.position, point.rotation); ServerManager.Spawn(nob);  — 소유자 없음
        //   brain = nob.GetComponent<MonsterBrain>(); _alive.Add(brain); brain.Health.ServerDied += _ => OnMonsterDied(brain);
        private void ServerSpawnAt(Transform point) { }

        // 서버. 구현: _alive.Remove(brain); _respawnAt.Add(Time.time + respawnDelay);
        private void OnMonsterDied(MonsterBrain brain) { }

        // 구현: if (!IsServerInitialized) return; 시간이 된 _respawnAt 항목마다 ServerSpawnAt(빈 자리 또는 무작위 지점)
        private void Update() { }
    }
}
