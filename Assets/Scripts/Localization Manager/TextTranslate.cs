using TMPro;
using UnityEngine;

public class TextTranslate : MonoBehaviour
{
    [SerializeField] private string _id;

    private Localization _localization;

    private TMP_Text _text;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
    }

    private void Start()
    {
        _localization = Localization.Instance;

        if (_localization == null)
        {
            Debug.LogWarning($"There is no Localization instance in the scene.", this);
            return;
        }

        _localization.OnUpdate += ChangeLang;

        if (_localization.IsReady)
            ChangeLang();
    }

    void ChangeLang()
    {
        string translated = _localization.GetTranslate(_id);

        if (!string.IsNullOrEmpty(translated))
            _text.text = translated;
    }

    private void OnDestroy()
    {
        if (_localization != null)
            _localization.OnUpdate -= ChangeLang;
    }
}
