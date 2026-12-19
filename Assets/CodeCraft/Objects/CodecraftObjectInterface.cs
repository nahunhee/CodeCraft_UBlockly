using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Binds a panel to its original GameObject and supplies a separate IBlockHost for each clone created
    /// by RunSession.
    /// </summary>
    [MovedFrom(true, "CodeCraft.Blocks.UI", "CodeCraft.Blocks.UGUI", "CodecraftPanelController")]
    [DefaultExecutionOrder(-9000), DisallowMultipleComponent, RequireComponent(typeof(CodecraftBlockEditor))]
    public class CodecraftObjectInterface : MonoBehaviour
    {
        [Tooltip("Assign the original GameObject. Add IBlockMotion for movement and CodecraftObjectBehaviour for clicks, reset and cloning.")]
        public GameObject targetObject;
        public bool loadExampleOnStart;

        [Tooltip("Show only the checked blocks in this panel's library. Existing programs can still run all registered blocks.")]
        public bool useCustomBlockSelection;
        public List<string> enabledBlockTypes = new List<string>();

        public CodecraftBlockEditor Workspace
        {
            get
            {
                var editors = GetComponents<CodecraftBlockEditor>();
                if (editors.Length != 1)
                    throw new InvalidOperationException("[CodeCraft] Each panel requires exactly one CodecraftBlockEditor. Check the prefab and scene component overrides.");
                return editors[0];
            }
        }

        public GameObject TargetObject => targetObject;
        public IBlockHost Host => Original;
        public string Speech => original?.Speech ?? "";

        TargetBinding original;
        TargetBinding Original
        {
            get
            {
                if (original == null || original.TargetObject != targetObject)
                {
                    original?.Detach();
                    original = new TargetBinding(this, targetObject);
                }
                return original;
            }
        }

        public void Bind(GameObject target)
        {
            if (!target)
                throw new ArgumentNullException(nameof(target), "[CodeCraft] Assign Target Object on CodecraftObjectInterface.");

            if (Workspace.Runner != null)
                Workspace.Stop();

            original?.Detach();
            targetObject = target;
            original = new TargetBinding(this, target);
        }

        public void ResetTarget() => Original.Reset();
        public void ClearSpeech() => original?.ClearSpeech();
        internal void RefreshColor()
        {
            if (original?.ColorKey != null && original.TargetObject == targetObject)
                original.SetColor(original.ColorKey);
        }

        public void NotifyTargetClicked() => NotifyClicked(Host);

        void NotifyClicked(IBlockHost target)
        {
            var editor = Workspace;
            editor.Safe(() => editor.Runner?.Click(target));
        }

        // UI buttons, quest triggers and other game systems can use the same signal blocks.
        public void SendSignal(string signal)
        {
            if (!string.IsNullOrWhiteSpace(signal))
                Workspace.Safe(() => CodecraftSettings.Require().Globals.SendSignal(signal));
        }

        // Connect PlayerInput's Invoke Unity Events to this method; only performed sends a signal.
        public void OnInputAction(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (context.performed)
                SendSignal(context.action.name);
        }

        public void Run() => Workspace.Run();
        public void Stop() => Workspace.Stop();
        void OnDisable() => ClearSpeech();
        void OnDestroy() => original?.Detach();

        public static CodecraftObjectInterface Spawn(CodecraftObjectInterface prefab, GameObject target, Transform parent = null)
        {
            if (!prefab)
                throw new ArgumentNullException(nameof(prefab));
            CodecraftSettings.Require();
            _ = prefab.Workspace;
            var holder = new GameObject("CodeCraft Panel Setup");
            holder.SetActive(false);
            try
            {
                var panel = Instantiate(prefab, holder.transform, false);
                panel.targetObject = target;
                panel.transform.SetParent(parent, false);
                return panel;
            }
            finally
            {
                Destroy(holder);
            }
        }

        /// <summary>
        /// Implements IBlockHost for one target and routes interpreter requests to its motion component,
        /// renderer and world-space speech bubble.
        /// </summary>
        class TargetBinding : IBlockHost
        {
            readonly CodecraftObjectInterface panel;
            readonly bool isClone;
            CodecraftObjectBehaviour behaviour;
            CodecraftSpeechBubble bubble;
            readonly CodecraftRenderer appearance = new CodecraftRenderer();
            int speechRevision;
            bool missingMotionReported;

            public GameObject TargetObject { get; }
            public object Target => TargetObject;
            public string ColorKey { get; private set; }
            public string Speech => bubble && bubble.Revision == speechRevision ? bubble.Message : "";

            public TargetBinding(CodecraftObjectInterface panel, GameObject target, bool isClone = false)
            {
                this.panel = panel;
                TargetObject = target;
                this.isClone = isClone;
                FindBehaviour();
            }

            CodecraftObjectBehaviour FindBehaviour()
            {
                if (!behaviour && TargetObject && TargetObject.TryGetComponent(out behaviour))
                    behaviour.Clicked += Click;
                return behaviour && behaviour.isActiveAndEnabled ? behaviour : null;
            }

            void Click() => panel.NotifyClicked(this);

            public void Detach()
            {
                if (behaviour) behaviour.Clicked -= Click;
                ClearSpeech();
            }

            public IBlockMotion Motion
            {
                get
                {
                    FindBehaviour();
                    if (TargetObject && TargetObject.TryGetComponent<IBlockMotion>(out var motion)
                        && motion is Behaviour component && component.isActiveAndEnabled)
                    {
                        missingMotionReported = false;
                        return motion;
                    }
                    if (!missingMotionReported)
                    {
                        missingMotionReported = true;
                        string name = TargetObject ? TargetObject.name : "missing target";
                        Debug.Log($"[CodeCraft] '{name}' has no active IBlockMotion; movement skipped.", panel);
                    }
                    return null;
                }
            }

            public void Reset()
            {
                appearance.RestoreColor();
                ColorKey = null;
                FindBehaviour()?.ResetState();
            }

            public void SetColor(string name)
            {
                if (TargetObject && panel.Workspace.Settings.Theme.ResolveSetColor(name) is Color color
                    && appearance.SetColor(TargetObject, color))
                    ColorKey = name;
            }

            public void Say(string text)
            {
                if (string.IsNullOrEmpty(text))
                {
                    ClearSpeech();
                    return;
                }
                if (!TargetObject) return;
                bubble = CodecraftSpeechBubble.GetOrAdd(TargetObject);
                if (!bubble.font) bubble.font = panel.Workspace.font;
                bubble.Say(text);
                speechRevision = bubble.Revision;
            }

            public void ClearSpeech()
            {
                // Preserve newer messages from another panel or a game script.
                if (bubble && bubble.Revision == speechRevision) bubble.Clear();
                bubble = null;
            }

            public IBlockHost CreateClone()
            {
                var target = FindBehaviour();
                if (!target) return null;
                var clone = target.CreateClone();
                if (!clone) return null;
                if (clone == TargetObject || clone == panel.targetObject)
                    throw new InvalidOperationException("CreateClone must return a new object.");
                return new TargetBinding(panel, clone, true);
            }

            public void RemoveClone()
            {
                if (!isClone) return;
                Detach();
                if (TargetObject) UnityEngine.Object.Destroy(TargetObject);
            }
        }
    }
}
