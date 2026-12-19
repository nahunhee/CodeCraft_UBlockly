using System;
using CodeCraft.Blocks;
using CodeCraft.Blocks.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>
/// GameManager component that builds each panel's catalog and supplies RunSession with timing and
/// execution limits.
/// </summary>
[DefaultExecutionOrder(-10000), DisallowMultipleComponent, RequireComponent(typeof(CodecraftGlobals))]
public class CodecraftSettings : MonoBehaviour
{
    [Header("Execution timing (seconds)")]
    [Min(0)]
    public float blockExecutionInterval = .1f;
    [Min(0)]
    public float blockExecutionDuration = .2f;
    public bool useUnscaledTime = true;
    [Header("Execution limits")]
    [Min(1)]
    public int instructionBudget = 512;
    [Min(1)]
    public int maximumConcurrentFlows = 128;
    [Min(1)]
    public int maximumClones = 128;
    [Header("Drag and drop")]
    [Min(1)]
    public float snapDistance = 68;
    [Range(.05f, .9f)]
    public float dropPreviewOpacity = .35f;
    [Range(.1f, 1)]
    public float draggedBlockOpacity = .7f;
    [Header("Workspace defaults")]
    [Tooltip("Standard block definitions for this scene. Uses the bundled standard pack when empty.")]
    public BlockPackAsset standardBlockPack;
    [Tooltip("Custom block definitions available to panels in this scene. Keep each pack beside its C# handlers under CodeCraft/CustomBlocks.")]
    public BlockPackAsset[] customBlockPacks = Array.Empty<BlockPackAsset>();
    public BlockTheme defaultTheme;
    public bool createEventSystem = true;

    BlockTheme fallbackTheme;
    internal BlockTheme Theme
    {
        get
        {
            if (defaultTheme) return defaultTheme;
            if (!fallbackTheme)
            {
                fallbackTheme = ScriptableObject.CreateInstance<BlockTheme>();
                fallbackTheme.hideFlags = HideFlags.HideAndDontSave;
            }
            return fallbackTheme;
        }
    }

    static CodecraftSettings instance;
    internal static CodecraftSpeechBubble SpeechDefaults => instance ? instance.GetComponent<CodecraftSpeechBubble>() : null;

    public static CodecraftSettings Require()
    {
        var settings = UnityEngine.Object.FindObjectsByType<CodecraftSettings>();
        CodecraftSettings found = null;
        foreach (var candidate in settings)
            if (candidate.isActiveAndEnabled)
            {
                if (found)
                    throw new InvalidOperationException("[CodeCraft] Only one active CodecraftSettings is allowed. Keep it on GameManager.");
                found = candidate;
            }

        if (!found)
            throw new InvalidOperationException("[CodeCraft] Missing required CodecraftSettings. Attach CodecraftSettings.cs to GameManager before loading a CodeCraft panel.");
        if (found.gameObject.name != "GameManager")
            throw new InvalidOperationException("[CodeCraft] CodecraftSettings.cs must be attached to the GameManager object.");
        found.CreateRunOptions();
        instance = found;
        return found;
    }

    public RunOptions CreateRunOptions() => new RunOptions(blockExecutionInterval, blockExecutionDuration, instructionBudget, maximumConcurrentFlows, maximumClones);

    public CodecraftGlobals Globals => TryGetComponent<CodecraftGlobals>(out var globals)
        ? globals : gameObject.AddComponent<CodecraftGlobals>();

    public BlockCatalog CreateBlockCatalog()
    {
        var catalog = BlockPackAsset.CreateStandardCatalog(standardBlockPack);
        if (defaultTheme) defaultTheme.ApplySetColorOptions(catalog);
        foreach (var pack in customBlockPacks)
        {
            // A deleted optional pack must not disable every panel in the scene.
            if (!pack) continue;
            if (pack.kind != BlockPackKind.Custom)
                throw new InvalidOperationException("[CodeCraft] Use Standard Block Pack for a standard pack: " + pack.name);
            foreach (var definition in pack.Read())
                catalog.Register(definition);
        }
        return catalog;
    }

    void Awake()
    {
        try
        {
            Require();
            if (Array.Exists(customBlockPacks, pack => !pack))
                Debug.LogWarning("[CodeCraft] Skipping missing custom packs. Check GameManager > CodecraftSettings > Custom Block Packs.", this);
            if (createEventSystem && !UnityEngine.Object.FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform, false);
        }
        catch
        {
            enabled = false;
            throw;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    void OnDestroy()
    {
        if (fallbackTheme)
            Destroy(fallbackTheme);
        if (instance == this)
            instance = null;
    }
}
