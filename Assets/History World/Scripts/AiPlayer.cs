using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class AiPlayer : MonoBehaviour
{
    public GameObject canvas;
    public NavMeshAgent ai;

    public void Update()
    {
        FaceCanvasToCamera();
        FaceAIToPlayer();
    }

    private void FaceCanvasToCamera()
    {
        if (canvas != null)
        {
            canvas.transform.LookAt(Camera.main.transform);
            canvas.transform.rotation = Quaternion.Euler(0, canvas.transform.rotation.eulerAngles.y + 180, 0);
            
           
        }
    }

    private void FaceAIToPlayer()
    {
        if (ai != null)
        {
            ai.transform.LookAt(Camera.main.transform);
            ai.transform.rotation = Quaternion.Euler(0, ai.transform.rotation.eulerAngles.y, 0);
        }
    }
}
