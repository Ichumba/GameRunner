using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LoadSceneOnClick : MonoBehaviour
{
    public enum Mode
    {
        SceneByName, 
        NextLevel,  
        RestartLevel 
    }

    [SerializeField] private Mode mode = Mode.SceneByName;

    [SerializeField] private string sceneName = "Menu";

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Load);
    }

    private void Load()
    {
        Time.timeScale = 1f;

        if (mode == Mode.RestartLevel)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (mode == Mode.NextLevel)
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(next);
                return;
            }
        }

        SceneManager.LoadScene(sceneName);
    }
}
