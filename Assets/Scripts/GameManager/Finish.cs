using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class Finish : MonoBehaviour
{
    [SerializeField] private SimpleUiScreen winScreen;

    [SerializeField] private GameObject nextLevelButton;

    [SerializeField] private UnityEvent onLevelCompleted;

    public static bool LevelCompleted { get; private set; }

    private bool triggered;

    private void Start()
    {

        if (nextLevelButton != null && !HasNextLevel())
            nextLevelButton.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        if (other.GetComponentInParent<PlayerFPS>() == null) return;

        triggered = true;
        LevelCompleted = true;

        ScreenManager.Instance.Push(winScreen);
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
        Time.timeScale = 0f;

        onLevelCompleted?.Invoke();
    }

    private void OnDestroy()
    {
        LevelCompleted = false;
    }

    private static bool HasNextLevel()
    {
        return SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings;
    }
}
