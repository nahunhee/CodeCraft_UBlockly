# Languages and translation

Use the globe menu on the title bar to switch between English and Korean. All open panels follow Unity's `LocalizationSettings.SelectedLocale`. The project starts in English regardless of the operating system language.

Open **Window → Asset Management → Localization Tables** and edit the **NativeBlocks** String Table Collection. The game and the Block Catalog preview use the same tables. To support another language, add a Locale and a corresponding table to the collection.

| Key | What to translate |
| --- | --- |
| `block.<type>` | The full block sentence. For example, `block.repeat` reads `repeat {COUNT} times`. |
| `category.<name>` | Library category names |
| `option.<value>` | Dropdown labels. Stored IDs such as `true`, `violet` and `ascending` stay the same. |
| `ui.<English source>` | Controls and editor messages |
| `body.else`, `body.else_if`, `body.branch` | Captions for dynamic branches |
| `label.<type>` | Optional short name for collapsed blocks. Defaults to the definition's `label`. |

Keep input names such as `{COUNT}` and `{TEST}` intact. Move the placeholders to fit the target language and leave Unity's **Smart** option off. CodeCraft uses these placeholders to place editable fields.

[BlockLocalization](../Assets/CodeCraft/Localization/BlockLocalization.cs) waits for the initial table request before the first block draw. If the table or an entry is missing, a block uses its definition's `message` or its `label` and inputs. UI controls fall back to their source text. Add `block.<custom type>` to translate a custom block.

Changing the language recalculates block sizes and field positions without editing the program or its Undo/Redo history. Variable names, function names, comments and speech written by the player stay unchanged.

The [localization setup utility](../Tools/Development/Authoring/SetupNativeBlockLocalization.cs) prepares locales and tables and preserves existing translations.

## Korean text in WebGL

The repository includes Korean translations. It does not include a Hangul font. The Windows editor can use Malgun Gothic from the operating system, so a successful Play mode check can hide missing characters in the browser.

1. Import a Hangul font that you can distribute with your game. Keep the source font in the project.
2. Select the font in the Project window and choose **Create → TextMeshPro → Font Asset → SDF**. Set **Atlas Population Mode** to **Dynamic** and enable **Multi Atlas Textures** so player-entered names and speech can use characters outside the translation tables.
3. Open **Assets → TextMesh Pro → Resources → TMP Settings**. Add the new font asset to **Fallback Font Assets**. This keeps the current Latin font and covers blocks, menus and speech bubbles.
4. [Build and run the Web demo](../DEVELOPMENT.md#run-in-a-browser). Select Korean in the title bar and check the library, a block with editable fields and a speech bubble containing `안녕하세요`. Check the browser console for missing Unicode characters.
