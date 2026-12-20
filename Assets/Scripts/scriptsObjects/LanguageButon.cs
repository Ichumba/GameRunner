using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LanguageButon : MonoBehaviour
{
    private Button _me;
    private Localization _localization;

    private void Start()
    {
        _localization = Localization.Instance;
        _me.GetComponent<Button>();
       
    }


    private void Update()
    {
        
    }
}
