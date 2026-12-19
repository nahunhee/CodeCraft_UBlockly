using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CodeCraft.Blocks.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeCraft.Blocks.Editor
{
    /// <summary>
    /// Unity Editor window for browsing packs, editing definitions and invoking BlockCreator to scaffold
    /// new custom blocks.
    /// </summary>
    public class BlockCatalogWindow : EditorWindow
    {
        const string Folder = "Assets/CodeCraft/Editor/BlockCatalog/";
        const string Icons = "Assets/CodeCraft/UI/Icons/";
        readonly List<(BlockPackAsset pack, BlockDefinition block)> entries = new();
        readonly HashSet<string> collapsed = new();
        [SerializeField] BlockPackAsset selected;
        [SerializeField] string selectedId, filter = "all", search = "", language = "English";
        [SerializeField] string draftJson, originalPack;
        [SerializeField] bool creating, dirty, showJson;
        BlockDefinition draft, original;
        BlockPreview preview;
        BlockTheme theme;
        CodecraftSettings manager;
        TextField json, query;
        ScrollView list, form;
        bool valid;
        string loadError;
        bool Editable => creating || (selected && selected.kind == BlockPackKind.Custom && !selected.definitionFile);
        T Get<T>(string key) where T : VisualElement => rootVisualElement.Q<T>(key);

        [MenuItem("CodeCraft/Block Catalog")]
        public static void Open()
        {
            bool firstOpen = !HasOpenInstances<BlockCatalogWindow>();
            var window = GetWindow<BlockCatalogWindow>("Block Catalog");
            window.minSize = new Vector2(920, 640);
            if (!window.docked && firstOpen)
                window.position = new Rect(100, 65, 1140, 800);
            window.Show();
        }

        void OnEnable() => Undo.undoRedoPerformed += Refresh;
        void OnDisable() => Undo.undoRedoPerformed -= Refresh;
        void OnProjectChange() => Refresh();
        void OnFocus()
        {
            if (list != null && rootVisualElement.Contains(list)) UpdatePackWarning();
        }
        void OnHierarchyChange()
        {
            if (list != null && manager != FindManager()) Refresh();
        }

        static CodecraftSettings FindManager()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            return FindObjectsByType<CodecraftSettings>(FindObjectsInactive.Include)
                .FirstOrDefault(s => s.gameObject.scene == scene);
        }

        public void CreateGUI()
        {
            minSize = new Vector2(920, 640);
            rootVisualElement.Clear();
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "BlockCatalogWindow.uxml").CloneTree(rootVisualElement);
            query = Get<TextField>("search");
            query.textEdition.placeholder = "Search blocks, IDs, categories";
            query.SetValueWithoutNotify(search);
            query.RegisterValueChangedCallback(e => { search = e.newValue; Filter(true); });
            Get<Button>("clear-search").clicked += () => query.value = "";
            list = Get<ScrollView>("library");
            form = Get<ScrollView>("form");
            json = Get<TextField>("json");
            json.verticalScrollerVisibility = ScrollerVisibility.Auto;
            json.RegisterValueChangedCallback(e => ReadJson(e.newValue));
            var logo = Get<Image>("logo");
            logo.image = Icon("Categories/Custom");
            logo.tintColor = CodecraftBlockEditor.Hex("62DFCF");
            preview = new BlockPreview(Get<VisualElement>("preview"));
            var locale = Get<DropdownField>("language");
            locale.choices = new List<string> { "English", "한국어" };
            locale.SetValueWithoutNotify(language);
            locale.RegisterValueChangedCallback(e => { language = e.newValue; SetLanguage(); });
            foreach (string key in new[] { "all", "standard", "custom" })
                Get<Button>(key).clicked += () => { filter = key; Filter(true); };
            Get<Button>("new").clicked += NewBlock;
            Get<Button>("revert").clicked += Revert;
            Get<Button>("save").clicked += Commit;
            Get<Button>("definition-tab").clicked += () => Tab(false);
            Get<Button>("json-tab").clicked += () => Tab(true);
            Get<Button>("registry").clicked += () =>
            {
                try { BlockRegistryGenerator.Generate(); Refresh(); Status("Registry generated."); }
                catch (Exception ex) { Status(ex.Message, true); }
            };
            saveChangesMessage = "Save the changes to this block?";
            SetLanguage();
            Refresh();
        }

        void SetLanguage()
        {
            preview.SetLanguage(language == "English" ? "en" : "ko");
            if (draft != null && valid && theme) preview.Show(draft, theme);
        }

        static Texture2D Icon(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(Icons + path + ".png");

        void UpdatePackWarning()
        {
            var warning = Get<Label>("missing-packs");
            int missing = manager ? manager.customBlockPacks.Count(p => !p) : 0;
            warning.style.display = missing > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            warning.text = $"GameManager · {missing} missing pack reference{(missing == 1 ? "" : "s")}";
            warning.tooltip = "Missing packs are skipped. Reassign or remove them in GameManager > CodecraftSettings > Custom Block Packs.";
        }

        void Refresh()
        {
            if (list == null || !rootVisualElement.Contains(list)) return;
            manager = FindManager();
            UpdatePackWarning();
            theme = manager && manager.defaultTheme ? manager.defaultTheme :
                AssetDatabase.LoadAssetAtPath<BlockTheme>("Assets/CodeCraft/UI/Themes/ThemeSetting.asset");
            entries.Clear();
            loadError = null;
            var standard = manager && manager.standardBlockPack ? manager.standardBlockPack : BlockPackAsset.LoadStandardPack();
            foreach (var pack in BlockRegistryGenerator.FindPacks().Where(p => p).OrderByDescending(p => p.kind).ThenBy(p => p.name))
            {
                try
                {
                    if (pack.kind == BlockPackKind.Standard && pack != standard) continue;
                    foreach (var b in pack.Read())
                    {
                        if (b == null || string.IsNullOrWhiteSpace(b.type)) throw new Exception("Missing block ID.");
                        entries.Add((pack, b));
                    }
                }
                catch (Exception ex) { loadError = pack.name + " · " + ex.Message; }
            }
            if (dirty && draftJson != null)
            {
                original = entries.FirstOrDefault(e => e.pack == selected && e.block.type == selectedId).block;
                if (!creating && original == null)
                {
                    SetState(false, true);
                    Status("This block was removed. Copy the draft or revert.", true);
                    return;
                }
                draft = original ?? new BlockDefinition("", "", "Custom");
                Prepare();
                ReadJson(draftJson);
                Tab(showJson);
            }
            else
            {
                var entry = entries.FirstOrDefault(e => e.pack == selected && e.block.type == selectedId);
                if (!entry.pack) entry = entries.FirstOrDefault();
                if (entry.pack) Select(entry.pack, entry.block);
            }
            Filter();
            if (loadError != null) Status(loadError, true);
        }

        void Filter(bool chooseMatch = false)
        {
            list.Clear();
            var matches = entries.Where(e => (filter == "all" || (filter == "custom") == (e.pack.kind == BlockPackKind.Custom)) &&
                (e.block.type + " " + e.block.label + " " + e.block.category).IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (chooseMatch)
            {
                list.scrollOffset = Vector2.zero;
                if (!dirty && !creating && matches.Count > 0 && !matches.Any(e => e.pack == selected && e.block.type == selectedId))
                    Select(matches[0].pack, matches[0].block);
            }
            foreach (var key in new[] { "all", "standard", "custom" })
                Get<Button>(key).EnableInClassList("active", filter == key);
            Get<Button>("clear-search").style.visibility = search.Length == 0 ? Visibility.Hidden : Visibility.Visible;
            Get<Label>("count").text = $"{matches.Count} of {entries.Count} blocks";
            if (matches.Count == 0) list.Add(new Label("No matching blocks") { style = { marginLeft = 10, marginTop = 14 } });
            foreach (var group in matches.GroupBy(e => e.block.category ?? "Other"))
            {
                string category = group.Key;
                bool closed = collapsed.Contains(category) && string.IsNullOrWhiteSpace(search);
                var header = new Button { name = "category-" + category };
                header.AddToClassList("group");
                var icon = Regex.IsMatch(category, "^[a-zA-Z0-9_]+$") ? Icon("Categories/" + category) : null;
                header.Add(new Image { image = icon ? icon : Icon("Categories/Custom"), tintColor = theme.BlockColor(group.First().block) });
                header.Add(Title(category));
                header.Add(new Label(group.Count().ToString()) { style = { fontSize = 11 } });
                var arrow = new Image { image = Icon("Window/ChevronDown") };
                arrow.AddToClassList("arrow");
                header.Add(arrow);
                list.Add(header);
                var section = new VisualElement { style = { flexShrink = 0 } };
                list.Add(section);
                void Fold()
                {
                    section.style.display = closed ? DisplayStyle.None : DisplayStyle.Flex;
                    arrow.style.rotate = new Rotate(new Angle(closed ? -90 : 0));
                }
                Fold();
                header.clicked += () =>
                {
                    closed = !closed;
                    if (closed) collapsed.Add(category); else collapsed.Remove(category);
                    Fold();
                };
                foreach (var (pack, b) in group)
                {
                    bool active = pack == selected && b.type == selectedId && !creating;
                    var button = new Button { name = "block-" + b.type, tooltip = b.type };
                    button.AddToClassList("entry");
                    button.EnableInClassList("active", active);
                    button.Add(Title(b.label ?? b.type));
                    if (pack.kind == BlockPackKind.Custom && (!manager || !manager.customBlockPacks.Contains(pack)))
                    {
                        button.tooltip += " · Not registered in the active scene";
                        button.style.opacity = 0.62f;
                    }
                    if (entries.Count(e => e.block.type == b.type) > 1)
                    {
                        button.Add(new Label("!") { tooltip = "Duplicate block ID: " + b.type, style = { color = CodecraftBlockEditor.Hex("FFBD78") } });
                    }
                    button.clicked += () =>
                    {
                        if (pack == selected && selectedId == b.type && !creating) return;
                        if (MayLeave()) { Select(pack, b); Filter(); }
                    };
                    section.Add(button);
                }
            }
        }

        static Label Title(string text)
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList("grow");
            label.AddToClassList("truncate");
            return label;
        }

        bool MayLeave() => !dirty || EditorUtility.DisplayDialog("Unsaved block",
            "Discard the unsaved changes to this block?", "Discard", "Keep editing");

        void Select(BlockPackAsset pack, BlockDefinition block)
        {
            creating = false;
            selected = pack;
            selectedId = block.type;
            original = block;
            originalPack = pack.DefinitionJson;
            draft = JsonConvert.DeserializeObject<BlockDefinition>(Encode(block));
            if (block.type == "cube_color" && theme)
            {
                var catalog = new BlockCatalog();
                catalog.Register(draft);
                theme.ApplySetColorOptions(catalog);
            }
            Prepare();
            BuildForm();
            Changed();
            Tab(showJson);
            form.scrollOffset = Vector2.zero;
        }

        void NewBlock()
        {
            if (!MayLeave()) return;
            creating = true;
            original = null;
            draft = new BlockDefinition("", "", "Custom");
            Prepare();
            BuildForm();
            Changed();
            Tab(false);
            Filter();
            form.scrollOffset = Vector2.zero;
            form.Q<TextField>("label").Focus();
        }

        void Prepare()
        {
            json.isReadOnly = !Editable;
            Get<Button>("save").text = creating ? "Create block" : "Save changes";
            Get<Button>("revert").text = creating ? "Cancel" : "Revert";
            Get<Label>("badge").text = creating ? "NEW BLOCK" : Editable ? "CUSTOM" : "READ ONLY";
            Get<Label>("source").text = creating ? "New custom block" : System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(
                selected.definitionFile ? (UnityEngine.Object)selected.definitionFile : selected));
        }

        void BuildForm()
        {
            var cats = entries.Select(e => e.block.category).Where(c => !string.IsNullOrEmpty(c)).Append("Custom").Distinct().ToList();
            new BlockDefinitionEditor(form, draft, !Editable, Changed, () => { BuildForm(); Changed(); })
                .Build(creating, cats, creating && draft.type == BlockCreator.SuggestId(draft.label ?? ""));
        }

        void Tab(bool raw)
        {
            if (raw && valid && draft != null && !showJson)
            {
                draftJson = Encode(draft);
                json.SetValueWithoutNotify(draftJson);
            }
            showJson = raw;
            form.style.display = raw ? DisplayStyle.None : DisplayStyle.Flex;
            json.style.display = raw ? DisplayStyle.Flex : DisplayStyle.None;
            Get<Button>("definition-tab").EnableInClassList("active", !raw);
            Get<Button>("json-tab").EnableInClassList("active", raw);
        }

        static string Encode(BlockDefinition b) => JsonConvert.SerializeObject(b, Formatting.Indented);

        void Changed()
        {
            draftJson = Encode(draft);
            json.SetValueWithoutNotify(draftJson);
            UpdateDraft();
        }

        void ReadJson(string text)
        {
            draftJson = text;
            if (json.value != text) json.SetValueWithoutNotify(text);
            try
            {
                var parsed = JsonConvert.DeserializeObject<BlockDefinition>(text,
                    new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error, MaxDepth = 32 });
                CheckStructure(parsed);
                draft = parsed;
                BuildForm();
                UpdateDraft();
            }
            catch (Exception ex)
            {
                SetState(false, true);
                Get<Button>("definition-tab").SetEnabled(false);
                Status(ex.Message, true);
            }
        }

        void UpdateDraft()
        {
            Get<Button>("definition-tab").SetEnabled(true);
            Get<Label>("name").text = string.IsNullOrWhiteSpace(draft.label) ? "New block" : draft.label;
            Get<Label>("id").text = string.IsNullOrEmpty(draft.type) ? "Enter a name to generate the ID" : draft.type;
            if (creating)
                Get<Label>("generated-path").text = string.IsNullOrEmpty(draft.type) ?
                    "The ID determines the asset and C# file names." :
                    BlockCreator.AssetPath(draft.type) + "  +  " + BlockCreator.ClassName(draft.type) + ".cs";
            bool modified = Editable && (creating || Encode(draft) != Encode(original));
            try
            {
                CheckStructure(draft);
                if (Editable) ValidateDraft();
                preview.Show(draft, theme);
                SetState(true, modified);
                Status(creating ? manager ? "Creates the asset and script, then registers the pack in " + manager.gameObject.scene.name + "." :
                    "No GameManager in the active scene. The pack will be created without registration." :
                    !Editable ? "Read only · " + Get<Label>("source").text : modified ? "Unsaved changes" : "Ready");
            }
            catch (Exception ex)
            {
                SetState(false, modified);
                Status(ex.Message, true);
            }
        }

        static void CheckStructure(BlockDefinition b)
        {
            if (b == null || b.type == null || b.label == null || string.IsNullOrWhiteSpace(b.category))
                throw new Exception("A block requires type, label and category.");
            if (b.inputs == null || b.fields == null || b.inputs.Any(i => i == null || i.name == null || !Enum.IsDefined(typeof(SocketKind), i.kind)) ||
                b.fields.Any(f => f == null || f.name == null)) throw new Exception("Invalid inputs or fields.");
        }

        void ValidateDraft()
        {
            if (string.IsNullOrWhiteSpace(draft.label)) throw new Exception("Enter a block name.");
            if (!Regex.IsMatch(draft.type, "^[A-Za-z][A-Za-z0-9_]*$")) throw new Exception("Enter a block ID using English letters, numbers and underscores.");
            if (entries.Any(e => e.block.type == draft.type && (creating || e.block != original)))
                throw new Exception("This block ID is already in use.");
            if (creating)
            {
                BlockCreator.CheckName(draft.type);
                if (draft.IsValue && !new[] { "Number", "Boolean", "String" }.Contains(draft.output))
                    throw new Exception("New value blocks support Number, Boolean or String.");
            }
            else if (draft.type != original.type || draft.output != original.output)
                throw new Exception("Block ID and output are linked to the existing C# handler.");
            if (draft.IsValue && (draft.hat || draft.terminal)) throw new Exception("Value blocks cannot be hats or terminals.");
            if (draft.inputs.Any(i => i.kind == SocketKind.Value && string.IsNullOrWhiteSpace(i.check)))
                throw new Exception("Choose a type for each value socket.");
            if (draft.inputs.Any(i => i.kind == SocketKind.Statement && draft.fields.Any(f => f.name == i.name)))
                throw new Exception("A statement body cannot share a field name.");
            if (draft.missing) throw new Exception("Missing is reserved for unavailable blocks.");
            var inputs = draft.inputs.Select(i => i.name).ToList();
            var fields = draft.fields.Select(f => f.name).ToList();
            if (inputs.Distinct().Count() != inputs.Count || fields.Distinct().Count() != fields.Count)
                throw new Exception("Duplicate input or field name.");
            if (inputs.Concat(fields).Any(key => !Regex.IsMatch(key, "^[A-Za-z0-9_]+$")))
                throw new Exception("Input and field names must be valid message tokens.");
            foreach (Match match in Regex.Matches(draft.message ?? "", @"\{(\w+)\}"))
                if (!inputs.Contains(match.Groups[1].Value) && !fields.Contains(match.Groups[1].Value))
                    throw new Exception("Unknown message token " + match.Value);
            foreach (var field in draft.fields)
            {
                if (field.options?.Length > 0 && !field.options.Contains(field.initial))
                    throw new Exception(field.name + " needs a default from its options.");
                var input = draft.inputs.Find(i => i.name == field.name);
                if (input?.check == "Number" || input?.check == "Boolean")
                {
                    try { BlockValue.Literal(field.initial, input.check); }
                    catch (InvalidOperationException) { throw new Exception(field.name + " requires a " + input.check + " default."); }
                }
            }
        }

        void SetState(bool ok, bool modified)
        {
            valid = ok;
            bool empty = creating && string.IsNullOrWhiteSpace(draft?.label);
            Get<VisualElement>("block-shape").style.visibility = empty ? Visibility.Hidden : Visibility.Visible;
            Get<Label>("empty-preview").style.display = empty ? DisplayStyle.Flex : DisplayStyle.None;
            Get<Label>("preview-tag").text = ok || empty ? "PREVIEW" : "LAST VALID PREVIEW";
            hasUnsavedChanges = dirty = modified;
            Get<Button>("save").SetEnabled(ok && modified && Editable);
            Get<Button>("revert").SetEnabled(modified);
        }

        void Status(string message, bool warning = false)
        {
            var status = Get<Label>("status");
            status.enableRichText = false;
            status.text = status.tooltip = message;
            status.EnableInClassList("warning", warning);
        }

        public override void SaveChanges() => Commit();
        public override void DiscardChanges() { dirty = false; base.DiscardChanges(); }

        void Revert()
        {
            dirty = hasUnsavedChanges = false;
            creating = false;
            showJson = false;
            Refresh();
        }

        void Commit()
        {
            if (!valid || !dirty || !Editable) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Status("Exit Play mode before writing a block asset.", true);
                return;
            }
            try
            {
                ValidateDraft();
                bool isNew = creating;
                if (creating)
                {
                    manager = FindManager();
                    selected = BlockCreator.Create(draft, JsonConvert.SerializeObject(new[] {draft}, Formatting.Indented), manager);
                    selectedId = draft.type;
                    filter = "custom";
                    query.SetValueWithoutNotify(search = "");
                    collapsed.Remove(draft.category);
                }
                else
                {
                    if (selected.DefinitionJson != originalPack)
                        throw new Exception("The asset changed outside this window. Copy your JSON and revert before saving.");
                    var pack = JArray.Parse(originalPack);
                    var node = pack.Single(b => (string)b["type"] == selectedId);
                    node.Replace(JObject.FromObject(draft));
                    Undo.RecordObject(selected, "Edit block definition");
                    selected.definitions = pack.ToString(Formatting.Indented);
                    EditorUtility.SetDirty(selected);
                    AssetDatabase.SaveAssetIfDirty(selected);
                }
                creating = dirty = hasUnsavedChanges = false;
                base.SaveChanges();
                Refresh();
                Status(!isNew ? "Saved · changes apply on the next Play." : manager ? "Created. Save the scene to keep GameManager registration." : "Created without GameManager registration.");
            }
            catch (Exception ex) { Status(ex.Message, true); }
        }
    }
}
