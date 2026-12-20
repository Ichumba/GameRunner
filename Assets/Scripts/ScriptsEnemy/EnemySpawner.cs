using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public enum SpawnMode
    {
        MismoSpawnpoint, 
        EnSecuencia      
    }

    [System.Serializable]
    public class SpawnGroup
    {
        public string name = "Grupo";
        public Enemy enemyPrefab;

        public FlyWeight stats;

        [Min(1)] public int cantidad = 1;
        public SpawnMode mode = SpawnMode.MismoSpawnpoint;

        public int spawnPoints = 0;

        [Min(0)] public float spawnsDelay = 1f;

        public Vector3 separacion = Vector3.zero;

        [Min(0)] public float groupsDelay = 0f;
    }

    [SerializeField] private Transform player;
    [SerializeField] private Transform[] spawnPoints;

    [SerializeField] private SpawnGroup[] grupos;
    [SerializeField] private bool gruposEnParalelo = false;
    [SerializeField] private bool spawnWithStart = true;

    [SerializeField] private bool spawnWithTriggerCollider = false;

    [SerializeField] private bool oneTime = true;

    private Coroutine mainRoutine;
    private bool active;

    private void Start()
    {
        if (player == null && PlayerFPS._me != null)
            player = PlayerFPS._me;

        if (player == null)
            Debug.LogWarning($"Need player transform", this);

        if (spawnWithTriggerCollider)
        {
            Collider zona = GetComponent<Collider>();
            if (zona == null || !zona.isTrigger)
                Debug.LogWarning($"You need a collider with 'Is Trigger' enabled on this object.", this);
        }

        if (spawnWithStart)
            StartSpawning();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!spawnWithTriggerCollider) return;
        if (other.gameObject.layer != Layer.Player) return;
        if (oneTime && active) return;

        active = true;
        StartSpawning();
    }

    public void StartSpawning()
    {
        StopSpawning();
        mainRoutine = StartCoroutine(MainRoutine());
    }

    public void StopSpawning()
    {
        if (mainRoutine != null)
        {
            StopAllCoroutines();
            mainRoutine = null;
        }
    }

    private IEnumerator MainRoutine()
    {
        if (gruposEnParalelo)
        {
            foreach (var grupo in grupos)
                StartCoroutine(GroupSpawn(grupo));
        }
        else
        {
            foreach (var grupo in grupos)
                yield return GroupSpawn(grupo);
        }
    }

    private IEnumerator GroupSpawn(SpawnGroup grupo)
    {
        if (grupo.enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning($"{name}: group has no prefab or spawn points.", this);
            yield break;
        }

        if (grupo.groupsDelay > 0f)
            yield return new WaitForSeconds(grupo.groupsDelay);

        for (int i = 0; i < grupo.cantidad; i++)
        {
            SpawnEnemy(grupo, i);

            if (i < grupo.cantidad - 1)
                yield return new WaitForSeconds(grupo.spawnsDelay);
        }
    }

    private void SpawnEnemy(SpawnGroup grupo, int indice)
    {
        Transform punto;
        Vector3 posicion;

        if (grupo.mode == SpawnMode.EnSecuencia)
        {
            int idx = (grupo.spawnPoints + indice) % spawnPoints.Length;
            punto = spawnPoints[idx];
            posicion = punto.position;
        }
        else
        {
            int idx = Mathf.Clamp(grupo.spawnPoints, 0, spawnPoints.Length - 1);
            punto = spawnPoints[idx];
            posicion = punto.position + punto.TransformDirection(grupo.separacion * indice);
        }

        Enemy enemigo = Instantiate(grupo.enemyPrefab, posicion, punto.rotation);
        enemigo.Init(player);

        if (grupo.stats != null)
            enemigo.SetData(grupo.stats);
    }



    private void OnDrawGizmos()
    {
        if (spawnPoints == null) return;

        Gizmos.color = Color.red;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null) continue;
            Gizmos.DrawWireSphere(spawnPoints[i].position, 0.5f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(spawnPoints[i].position + Vector3.up, i.ToString());
#endif
        }
    }
}
