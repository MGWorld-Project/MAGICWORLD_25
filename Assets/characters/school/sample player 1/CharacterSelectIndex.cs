using UnityEngine;

public class CharacterSelectIndex : MonoBehaviour
{
    private static CharacterSelectIndex _instance;

    [Header("Character Index")]
    [SerializeField] private int selectedIndex = 0;

    [Header("Settings")]
    [SerializeField] private bool debugMode = false;

    // Singleton instance
    public static CharacterSelectIndex Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<CharacterSelectIndex>();

                if (_instance == null)
                {
                    GameObject singleton = new GameObject("CharacterSelectIndex");
                    _instance = singleton.AddComponent<CharacterSelectIndex>();

                    if (Application.isPlaying)
                    {
                        DontDestroyOnLoad(singleton);
                    }
                }
            }
            return _instance;
        }
    }

    void Awake()
    {
        // Ensure only one instance exists
        if (_instance == null)
        {
            _instance = this;

            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }

            if (debugMode)
            {
                Debug.Log("CharacterSelectIndex singleton created");
            }
        }
        else if (_instance != this)
        {
            Debug.LogWarning("Multiple CharacterSelectIndex instances detected. Destroying duplicate.");
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Sets the selected character index. Called by CharacterSelect script.
    /// </summary>
    /// <param name="index">The index of the selected character</param>
    public void SetSelectedIndex(int index)
    {
        if (selectedIndex != index)
        {
            selectedIndex = index;

            if (debugMode)
            {
                Debug.Log($"CharacterSelectIndex: Selected index changed to {selectedIndex}");
            }
        }
    }

    /// <summary>
    /// Gets the currently selected character index. Used by CharacterSelectReceiver script.
    /// </summary>
    /// <returns>The currently selected character index</returns>
    public int GetSelectedIndex()
    {
        return selectedIndex;
    }

    /// <summary>
    /// Sets the selected index without logging (useful for initialization)
    /// </summary>
    /// <param name="index">The index to set</param>
    public void SetSelectedIndexSilent(int index)
    {
        selectedIndex = index;
    }

    /// <summary>
    /// Resets the selected index to 0
    /// </summary>
    public void ResetToDefault()
    {
        SetSelectedIndex(0);
    }

    /// <summary>
    /// Checks if the singleton instance exists
    /// </summary>
    /// <returns>True if instance exists, false otherwise</returns>
    public static bool HasInstance()
    {
        return _instance != null;
    }

    void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Character Select/Create Character Index Singleton")]
    static void CreateSingleton()
    {
        if (FindFirstObjectByType<CharacterSelectIndex>() == null)
        {
            GameObject singleton = new GameObject("CharacterSelectIndex");
            singleton.AddComponent<CharacterSelectIndex>();
            UnityEditor.Selection.activeGameObject = singleton;
            Debug.Log("CharacterSelectIndex singleton created in scene");
        }
        else
        {
            Debug.LogWarning("CharacterSelectIndex already exists in scene");
        }
    }

    [UnityEditor.MenuItem("Tools/Character Select/Log Current Selected Index")]
    static void LogCurrentIndex()
    {
        if (HasInstance())
        {
            Debug.Log($"Current selected index: {Instance.GetSelectedIndex()}");
        }
        else
        {
            Debug.Log("No CharacterSelectIndex instance found");
        }
    }
#endif
}