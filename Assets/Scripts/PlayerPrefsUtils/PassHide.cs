using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PassHide : MonoBehaviour
{
    [SerializeField] private Toggle passwordToggle;
    [SerializeField] private TMP_InputField passwordShow;
    // Start is called before the first frame update
    void Start()
    {
        passwordShow.contentType = TMP_InputField.ContentType.Password;
    }

    // Update is called once per frame
    void Update()
    {
        if (passwordToggle.isOn)
        {
            passwordShow.contentType = TMP_InputField.ContentType.Password;
        }
        else
        {
            passwordShow.contentType = TMP_InputField.ContentType.Standard;
        }
        passwordShow.ForceLabelUpdate(); // Refresh the UI
    }
}
