using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TaskMaster : MonoBehaviour
{
    public TextMeshProUGUI taskStatus;
    private CreditManager creditManager;

    int token = 0;

    private void Start()
    {
        taskStatus.text = "";
        creditManager = FindObjectOfType<CreditManager>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject.tag == "Farm")
        {
            taskStatus.text = "Token Earned Executing Task :" + token + 2;
            creditManager.StartTask();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == "Farm")
        {
            taskStatus.text = "";
            token = 0;
            creditManager.StopTask();
        }
    }
}
