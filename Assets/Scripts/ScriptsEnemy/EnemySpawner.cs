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
        public string nombre = "Grupo";
        public Enemy enemyPrefab;

        public FlyWeight estadisticas;

        [Min(1)] public int cantidad = 1;
        public SpawnMode modo = SpawnMode.MismoSpawnpoint;

        [Tooltip("MismoSpawnpoint: spawnpoint usado. EnSecuencia: spawnpoint donde arranca la secuencia.")]
        public int spawnPointInicial = 0;

        [Min(0)] public float delayEntreEnemigos = 1f;

        [Tooltip("Solo en MismoSpawnpoint: separación acumulada entre enemigos (en ejes locales del spawnpoint).")]
        public Vector3 separacion = Vector3.zero;

        [Min(0)] public float delayAntesDelGrupo = 0f;
    }

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform[] spawnPoints;

    [Header("Configuración")]
    [SerializeField] private SpawnGroup[] grupos;
    [Tooltip("Si está activo, todos los grupos arrancan a la vez. Si no, uno después del otro.")]
    [SerializeField] private bool gruposEnParalelo = false;
    [SerializeField] private bool iniciarAlComenzar = true;

    [Header("Activación por trigger")]
    [Tooltip("Si está activo, el spawn arranca cuando el jugador atraviesa el collider (Is Trigger) de este objeto.")]
    [SerializeField] private bool activarAlEntrarEnTrigger = false;
    [Tooltip("Si está activo, el trigger solo funciona la primera vez que el jugador entra.")]
    [SerializeField] private bool soloUnaVez = true;

    private Coroutine rutinaPrincipal;
    private bool yaActivado;

    private void Start()
    {
        if (player == null && PlayerFPS._me != null)
            player = PlayerFPS._me;

        if (player == null)
            Debug.LogWarning($"{name}: no hay referencia al jugador, los enemigos no van a poder atacarlo.", this);

        if (activarAlEntrarEnTrigger)
        {
            Collider zona = GetComponent<Collider>();
            if (zona == null || !zona.isTrigger)
                Debug.LogWarning($"{name}: para activar el spawn por trigger hace falta un Collider con 'Is Trigger' en este objeto.", this);
        }

        if (iniciarAlComenzar)
            StartSpawning();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!activarAlEntrarEnTrigger) return;
        if (other.gameObject.layer != Layer.Player) return;
        if (soloUnaVez && yaActivado) return;

        yaActivado = true;
        StartSpawning();
    }

    public void StartSpawning()
    {
        StopSpawning();
        rutinaPrincipal = StartCoroutine(RutinaPrincipal());
    }

    public void StopSpawning()
    {
        if (rutinaPrincipal != null)
        {
            StopAllCoroutines();
            rutinaPrincipal = null;
        }
    }

    private IEnumerator RutinaPrincipal()
    {
        if (gruposEnParalelo)
        {
            foreach (var grupo in grupos)
                StartCoroutine(RutinaGrupo(grupo));
        }
        else
        {
            foreach (var grupo in grupos)
                yield return RutinaGrupo(grupo);
        }
    }

    private IEnumerator RutinaGrupo(SpawnGroup grupo)
    {
        if (grupo.enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning($"{name}: el grupo '{grupo.nombre}' no tiene prefab o no hay spawnpoints.", this);
            yield break;
        }

        if (grupo.delayAntesDelGrupo > 0f)
            yield return new WaitForSeconds(grupo.delayAntesDelGrupo);

        for (int i = 0; i < grupo.cantidad; i++)
        {
            SpawnEnemy(grupo, i);

            if (i < grupo.cantidad - 1)
                yield return new WaitForSeconds(grupo.delayEntreEnemigos);
        }
    }

    private void SpawnEnemy(SpawnGroup grupo, int indice)
    {
        Transform punto;
        Vector3 posicion;

        if (grupo.modo == SpawnMode.EnSecuencia)
        {
            int idx = (grupo.spawnPointInicial + indice) % spawnPoints.Length;
            punto = spawnPoints[idx];
            posicion = punto.position;
        }
        else
        {
            int idx = Mathf.Clamp(grupo.spawnPointInicial, 0, spawnPoints.Length - 1);
            punto = spawnPoints[idx];
            posicion = punto.position + punto.TransformDirection(grupo.separacion * indice);
        }

        Enemy enemigo = Instantiate(grupo.enemyPrefab, posicion, punto.rotation);
        enemigo.Init(player); // se asigna antes de que corra el Start del enemigo

        if (grupo.estadisticas != null)
            enemigo.SetData(grupo.estadisticas);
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
