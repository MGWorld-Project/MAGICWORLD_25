using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MiniMapScript : MonoBehaviour
{
    [Header("Player Settings")]
    public Transform player;
    public float heightOffset = 30f;

    [Header("Label Settings")]
    public LayerMask nameDisplayLayers = -1;
    public float maxLabelDistance = 50f;
    public float labelHeightOffset = 2f;
    public int labelFontSize = 12;
    public Color labelColor = Color.white;
    public Color labelBackgroundColor = new Color(0, 0, 0, 0.5f);

    [Header("Render Texture Settings")]
    public int renderTextureSize = 512;
    public RawImage minimapDisplay; // UI RawImage to show the minimap

    [Header("Debug")]
    public bool enableDebugLogs = true;
    public bool show3DLabels = true; // Show 3D world space labels instead of UI

    private Camera minimapCamera;
    private Camera labelCamera; // Separate camera for labels
    private RenderTexture minimapRenderTexture;
    private List<GameObject> labeledObjects = new List<GameObject>();
    private Dictionary<GameObject, GameObject> object3DLabels = new Dictionary<GameObject, GameObject>();

    private void Awake()
    {
        minimapCamera = GetComponent<Camera>();
        if (minimapCamera == null)
        {
            Debug.LogError("MiniMapScript requires a Camera component on the same GameObject.");
            return;
        }

        SetupRenderTexture();
        SetupLabelCamera();
    }

    private void SetupRenderTexture()
    {
        // Create render texture for minimap
        minimapRenderTexture = new RenderTexture(renderTextureSize, renderTextureSize, 16);
        minimapRenderTexture.name = "MinimapRenderTexture";

        // Assign to minimap camera
        minimapCamera.targetTexture = minimapRenderTexture;

        // Assign to UI display
        if (minimapDisplay != null)
        {
            minimapDisplay.texture = minimapRenderTexture;
        }
        else
        {
            Debug.LogWarning("Minimap Display (RawImage) not assigned!");
        }

        if (enableDebugLogs)
        {
            Debug.Log($"Created render texture: {renderTextureSize}x{renderTextureSize}");
        }
    }

    private void SetupLabelCamera()
    {
        // Create a separate camera for labels
        GameObject labelCameraObj = new GameObject("MinimapLabelCamera");
        labelCameraObj.transform.SetParent(transform);
        labelCameraObj.transform.localPosition = Vector3.zero;
        labelCameraObj.transform.localRotation = Quaternion.identity;

        labelCamera = labelCameraObj.AddComponent<Camera>();
        labelCamera.targetTexture = minimapRenderTexture; // Same render texture
        labelCamera.clearFlags = CameraClearFlags.Nothing; // Don't clear, render on top
        labelCamera.cullingMask = 1 << LayerMask.NameToLayer("UI"); // Only render UI layer
        labelCamera.depth = minimapCamera.depth + 1; // Render after minimap camera
        labelCamera.orthographic = true;

        if (enableDebugLogs)
        {
            Debug.Log("Created label camera with depth: " + labelCamera.depth);
        }
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError("Player Transform is not assigned!");
            return;
        }

        FindObjectsOnLayers();
    }

    private void LateUpdate()
    {
        if (player == null || minimapCamera == null) return;

        // Update both cameras position and rotation
        Vector3 newPosition = player.position;
        newPosition.y = player.position.y + heightOffset;

        transform.position = newPosition;
        transform.rotation = Quaternion.Euler(90f, player.eulerAngles.y, 0f);

        // Update label camera to match
        if (labelCamera != null)
        {
            labelCamera.transform.position = transform.position;
            labelCamera.transform.rotation = transform.rotation;
            labelCamera.orthographicSize = minimapCamera.orthographicSize;
        }

        Update3DLabelPositions();
    }

    private void FindObjectsOnLayers()
    {
        // Clear existing labels
        foreach (var label in object3DLabels.Values)
        {
            if (label != null)
                Destroy(label);
        }
        labeledObjects.Clear();
        object3DLabels.Clear();

        int foundCount = 0;
        GameObject[] allObjects = FindObjectsOfType<GameObject>();

        if (enableDebugLogs)
        {
            Debug.Log($"Scanning {allObjects.Length} objects for layers matching: {nameDisplayLayers}");
        }

        foreach (GameObject obj in allObjects)
        {
            if (!obj.activeInHierarchy) continue;

            int objLayerMask = 1 << obj.layer;
            if ((objLayerMask & nameDisplayLayers) != 0)
            {
                labeledObjects.Add(obj);
                if (show3DLabels)
                {
                    Create3DLabelForObject(obj);
                }
                foundCount++;

                if (enableDebugLogs)
                {
                    Debug.Log($"Added label for: {obj.name} on layer {obj.layer}");
                }
            }
        }

        if (enableDebugLogs)
        {
            Debug.Log($"Created {foundCount} labels total");
        }
    }

    private void Create3DLabelForObject(GameObject target)
    {
        // Create a 3D world space canvas for this label
        GameObject labelObj = new GameObject("3DLabel_" + target.name);
        labelObj.layer = LayerMask.NameToLayer("UI"); // Put on UI layer so label camera can see it

        // Position it above the target object
        labelObj.transform.position = target.transform.position + Vector3.up * labelHeightOffset;

        // Create Canvas component (World Space)
        Canvas canvas = labelObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = labelCamera;

        // Set canvas size and scale
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(2, 0.5f); // World space size
        canvas.transform.localScale = Vector3.one * 0.1f; // Scale down

        // Add Canvas Scaler
        CanvasScaler scaler = labelObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        // Create background panel
        GameObject backgroundObj = new GameObject("Background");
        backgroundObj.transform.SetParent(labelObj.transform, false);
        backgroundObj.layer = LayerMask.NameToLayer("UI");

        Image background = backgroundObj.AddComponent<Image>();
        background.color = labelBackgroundColor;

        RectTransform bgRect = backgroundObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;

        // Create Text component
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(backgroundObj.transform, false);
        textObj.layer = LayerMask.NameToLayer("UI");

        Text labelText = textObj.AddComponent<Text>();
        labelText.text = target.name;
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ??
                        Resources.GetBuiltinResource<Font>("Arial.ttf");
        labelText.fontSize = labelFontSize;
        labelText.color = labelColor;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.raycastTarget = false;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;

        // Make it always face the camera (billboard effect)
        labelObj.AddComponent<Billboard>();

        object3DLabels[target] = labelObj;

        if (enableDebugLogs)
        {
            Debug.Log($"Created 3D label for {target.name}");
        }
    }

    private void Update3DLabelPositions()
    {
        foreach (var kvp in object3DLabels)
        {
            GameObject target = kvp.Key;
            GameObject label = kvp.Value;

            if (target == null || label == null) continue;

            // Check distance from player
            float distance = Vector3.Distance(player.position, target.transform.position);
            if (distance > maxLabelDistance)
            {
                label.SetActive(false);
                continue;
            }

            // Update label position
            label.transform.position = target.transform.position + Vector3.up * labelHeightOffset;
            label.SetActive(true);

            // Optional: Scale label based on distance
            float scale = Mathf.Lerp(0.05f, 0.15f, 1f - (distance / maxLabelDistance));
            label.transform.localScale = Vector3.one * scale;
        }
    }

    public void RefreshLabels()
    {
        FindObjectsOnLayers();
    }

    private void OnDestroy()
    {
        foreach (var label in object3DLabels.Values)
        {
            if (label != null)
                Destroy(label);
        }

        if (minimapRenderTexture != null)
        {
            minimapRenderTexture.Release();
            DestroyImmediate(minimapRenderTexture);
        }
    }

    private void OnDrawGizmos()
    {
        if (player == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(player.position, maxLabelDistance);

        foreach (GameObject obj in labeledObjects)
        {
            if (obj != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(obj.transform.position + Vector3.up * labelHeightOffset, Vector3.one * 0.3f);
            }
        }
    }
}
