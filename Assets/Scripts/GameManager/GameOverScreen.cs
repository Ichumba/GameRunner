using UnityEngine;

/// <summary>
/// Pantalla de derrota: cuando el jugador muere, abre esta pantalla usando el ScreenManager
/// (igual que la pausa y la victoria). Va en el mismo objeto que el Canvas con SimpleUiScreen.
/// Ese canvas tiene que estar en la raíz de la escena, fuera del objeto que tiene GameplayScreen.
/// </summary>
[RequireComponent(typeof(SimpleUiScreen))]
public class GameOverScreen : MonoBehaviour
{
    /// <summary>Verdadero mientras la pantalla de derrota está abierta. ClientDebugger lo usa para bloquear la pausa.</summary>
    public static bool IsOpen { get; private set; }

    private SimpleUiScreen screen;

    private void Awake()
    {
        screen = GetComponent<SimpleUiScreen>();
        IsOpen = false;
    }

    private void OnEnable()
    {
        PlayerFPS.death += Show;
    }

    private void OnDisable()
    {
        PlayerFPS.death -= Show;
    }

    private void OnDestroy()
    {
        IsOpen = false;
    }

    private void Show()
    {
        if (IsOpen || ScreenManager.Instance == null) return;

        IsOpen = true;

        // Mismo flujo que la pausa: pantalla encima, cursor libre y tiempo detenido.
        // Con el tiempo en 0 el jugador no llega a destruirse (Destroy con demora usa tiempo escalado)
        // y la cámara, que es hija del jugador, sigue mostrando la escena congelada.
        ScreenManager.Instance.Push(screen);
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }
}
