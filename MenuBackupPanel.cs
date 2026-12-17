using MSCLoader;
using UnityEngine;

namespace BackupSave
{
    public partial class SaveManager
    {
        private partial class MenuBackupPanel : MonoBehaviour
        {
            private SaveManager owner;
            private bool isVisible;
            private bool showImportSave;
            private bool showExternalImport;
            private int selectedIndex;
            private string restorePointName = "";
            private Vector2 listScroll = Vector2.zero;
            private Vector2 detailScroll = Vector2.zero;
            private string detailTitle = "";
            private string detailText = "";
            private Texture2D overlayTexture;
            private Texture2D selectedTexture;
            private Texture2D listTexture;
            private Texture2D whiteTexture;
            private Texture2D rowTexture;
            private Texture2D rowHoverTexture;
            private Color themeColor;
            private Color themeDarkColor;
            private GUIStyle titleStyle;
            private GUIStyle labelStyle;
            private GUIStyle noteStyle;
            private GUIStyle sectionHeaderStyle;
            private GUIStyle buttonStyle;
            private GUIStyle deleteButtonStyle;
            private GUIStyle itemStyle;
            private GUIStyle selectedItemStyle;
            private GUIStyle fieldStyle;
            private GUIStyle listBoxStyle;
            private GUIStyle stepperButtonStyle;
            private GUIStyle stepperValueStyle;
            private GUIStyle detailTextStyle;
            private GUIStyle titleShadowStyle;
            private GUIStyle placeholderFieldStyle;

            private void Toggle()
            {
                isVisible = !isVisible;
                if (isVisible)
                {
                    notice = null;
                    RefreshData();
                    Reposition();
                }
            }

            private void RefreshData()
            {
                if (owner == null)
                    return;

                LocalizationManager.Refresh();
                owner.RefreshBackupLists();
                RefreshImportVisibility();
                ClampSelectedIndex();
            }

            private void RefreshImportVisibility()
            {
                showImportSave = ModLoader.CurrentGame == Game.MyWinterCar && owner.saveImportManager.HasMSCSave();
                showExternalImport = owner.saveImportManager.HasExternalBackups();
            }

            private void OnGUI()
            {
                if (!isVisible || owner == null) return;
                if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
                {
                    if (detailText.Length > 0) detailText = "";
                    else isVisible = false;
                    Event.current.Use();
                    return;
                }
                InitStyles();
                DrawPanel();
            }

            private void DrawPanel()
            {
                Rect screenRect = new Rect(0f, 0f, Screen.width, Screen.height);
                Color oldColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.38f);
                GUI.DrawTexture(screenRect, overlayTexture);
                GUI.color = oldColor;

                float width = Mathf.Min(1120f, Screen.width - 10f);
                float height = GetPanelHeight();
                float panelY = Mathf.Max(8f, (Screen.height - height) * 0.5f - 150f);
                Rect panelRect = new Rect((Screen.width - width) * 0.5f, panelY, width, height);

                if (Event.current != null && Event.current.type == EventType.MouseDown && !panelRect.Contains(Event.current.mousePosition))
                {
                    isVisible = false;
                    Event.current.Use();
                    return;
                }

                DrawBorderedPanel(panelRect, themeColor, 3f);

                DrawGameTitle(panelRect);

                Rect contentRect = new Rect(panelRect.x + 12f, panelRect.y + 62f, panelRect.width - 24f, panelRect.height - 72f);
                GUI.Box(contentRect, GUIContent.none, listBoxStyle);

                Rect innerContentRect = new Rect(contentRect.x + 6f, contentRect.y + 6f, contentRect.width - 12f, contentRect.height - 12f);
                float sideWidth = Mathf.Min(390f, Mathf.Max(350f, innerContentRect.width * 0.38f));
                Rect mainRect = new Rect(innerContentRect.x, innerContentRect.y, innerContentRect.width - sideWidth - 10f, innerContentRect.height);
                Rect sideRect = new Rect(mainRect.xMax + 10f, innerContentRect.y, sideWidth, innerContentRect.height);

                bool enabled = GUI.enabled;
                GUI.enabled = enabled && detailText.Length == 0;
                GUILayout.BeginArea(mainRect);
                DrawBackupSection(mainRect.width, mainRect.height);
                GUILayout.EndArea();

                GUILayout.BeginArea(sideRect);
                Rect sideTopRect = new Rect(0f, 0f, sideRect.width, Mathf.Max(0f, sideRect.height - 105f));
                GUILayout.BeginArea(sideTopRect);
                GUILayout.BeginVertical(GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                DrawSaveSettingsSection();
                GUILayout.Space(4f);
                DrawMeshsaveSection();
                GUILayout.Space(4f);
                DrawImportSection();
                GUILayout.EndVertical();
                GUILayout.EndArea();
                DrawFooterActions(new Rect(0f, sideRect.height - 97f, sideRect.width, 97f));
                GUILayout.EndArea();

                GUI.enabled = enabled;
                DrawDetailOverlay(panelRect);
            }

            private float GetPanelHeight()
            {
                float desiredHeight = 630f;
                if (showImportSave)
                    desiredHeight += 56f;
                if (showExternalImport)
                    desiredHeight += 56f;

                return Mathf.Clamp(desiredHeight, 600f, Screen.height - 8f);
            }

            private void DrawGameTitle(Rect panelRect)
            {
                Rect titleRect = new Rect(panelRect.x + 12f, panelRect.y + 8f, panelRect.width - 24f, 50f);
                DrawBorderedPanel(titleRect, themeColor, 2f);
                GUI.Label(new Rect(titleRect.x + 3f, titleRect.y + 3f, titleRect.width, titleRect.height), LocalizationManager.Text("BACKUP MANAGER", "GERENCIADOR DE BACKUPS"), titleShadowStyle);
                GUI.Label(titleRect, LocalizationManager.Text("BACKUP MANAGER", "GERENCIADOR DE BACKUPS"), titleStyle);
            }

            private void DrawSaveSettingsSection()
            {
                DrawSectionHeader(LocalizationManager.Text("SAVE SETTINGS", "CONFIGURAÇÕES DE SAVE"));
                GUILayout.Label(LocalizationManager.Text("Automatic Restore Mode", "Modo de Restauração Automática"), labelStyle);

                int mode = owner.autoRestoreModeValue;
                string[] modes = owner.localizationManager.GetAutoRestoreModeValues();
                int newMode = DrawStepper(mode, 0, modes.Length - 1, modes[Mathf.Clamp(mode, 0, modes.Length - 1)], true);
                if (newMode != mode)
                    owner.SetAutoRestoreMode(newMode);

                GUILayout.Space(8f);
                int limit = owner.backupLimitValue;
                GUILayout.Label(LocalizationManager.Text("Backup Limit", "Limite de Backups"), labelStyle);
                int newLimit = DrawStepper(limit, 0, 100, limit == 0 ? LocalizationManager.Text("Unlimited", "Ilimitado") : limit.ToString(), false);
                if (newLimit != limit)
                    owner.SetBackupLimit(newLimit);

                GUILayout.Space(8f);
                bool prefixEnabled = owner.prefixCharacterNameValue;
                bool newPrefixEnabled = DrawLargeToggle(prefixEnabled, LocalizationManager.Text("Prefix backup with character name", "Prefixar backups com o nome do personagem"));
                if (newPrefixEnabled != prefixEnabled)
                    owner.SetPrefixCharacterName(newPrefixEnabled);
            }

            private void DrawBackupSection(float availableWidth, float availableHeight)
            {
                const float footerHeight = 97f;
                const float footerGap = 8f;
                Rect topRect = new Rect(0f, 0f, availableWidth, Mathf.Max(0f, availableHeight - footerHeight - footerGap));
                Rect footerRect = new Rect(0f, availableHeight - footerHeight, availableWidth, footerHeight);

                GUILayout.BeginArea(topRect);
                GUILayout.BeginVertical(GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                DrawSectionHeader(LocalizationManager.Text("BACKUPS AND RESTORE POINTS", "BACKUPS E PONTOS DE RESTAURAÇÃO"));
                DrawBackupList(GetBackupListHeight(topRect.height));
                GUILayout.Space(6f);
                DrawRestorePointNameField();
                GUILayout.EndVertical();
                GUILayout.EndArea();

                DrawBackupActions(footerRect);
            }

            private float GetBackupListHeight(float availableHeight)
            {
                return Mathf.Max(120f, availableHeight - 76f);
            }

            private void DrawBackupList(float listHeight)
            {
                const float row = 32f;
                Rect viewport = GUILayoutUtility.GetRect(0f, listHeight, GUILayout.ExpandWidth(true));
                DrawNotice(ref viewport);
                int count = owner.items.Count;
                if (count == 0)
                {
                    GUI.Label(viewport, LocalizationManager.Text("No backups available", "Nenhum backup disponível"), itemStyle);
                    return;
                }

                float width = Mathf.Max(1f, viewport.width - 20f);
                listScroll = GUI.BeginScrollView(viewport, listScroll, new Rect(0, 0, width, count * row));
                int start = Mathf.Max(0, Mathf.FloorToInt(listScroll.y / row));
                int end = Mathf.Min(count, start + Mathf.CeilToInt(viewport.height / row) + 1);
                for (int i = start; i < end; i++)
                {
                    GUIStyle style = i == selectedIndex ? selectedItemStyle : itemStyle;
                    if (GUI.Button(new Rect(0, i * row, width, row - 2f), owner.items[i].Label, style))
                        selectedIndex = i;
                }
                GUI.EndScrollView();
            }

            private void DrawBackupActions(Rect footerRect)
            {
                ClampSelectedIndex();
                BackupItem selected = owner.items.Count == 0 ? null : owner.items[selectedIndex];
                bool enabled = GUI.enabled;
                Rect primaryRow = new Rect(footerRect.x, footerRect.y, footerRect.width, 54f);
                GUI.enabled = enabled && selected != null;
                if (DrawColoredButtonInRow(primaryRow, 0, 3, LocalizationManager.Text("RESTORE", "RESTAURAR"), new Color(0f, 0.55f, 0.24f, 1f)))
                    RestoreSelected(selected);
                if (DrawColoredButtonInRow(primaryRow, 1, 3, LocalizationManager.Text("DELETE", "DELETAR"), new Color(0.72f, 0.03f, 0.03f, 1f)))
                    DeleteSelected(selected);
                GUI.enabled = enabled;
                if (DrawColoredButtonInRow(primaryRow, 2, 3, LocalizationManager.Text("CREATE POINT", "CRIAR PONTO"), new Color(0.85f, 0.62f, 0.02f, 1f)))
                    CreatePoint();

                Rect secondaryRow = new Rect(footerRect.x, footerRect.y + 61f, footerRect.width, 36f);
                if (DrawColoredButtonInRow(secondaryRow, 0, 3, LocalizationManager.Text("RESTART MENU", "REINICIAR MENU"), new Color(0.08f, 0.35f, 0.65f, 1f)))
                    RestartMenu();
                if (DrawColoredButtonInRow(secondaryRow, 1, 3, LocalizationManager.Text("OPEN SAVE", "ABRIR SAVE"), new Color(0.08f, 0.35f, 0.65f, 1f)))
                    owner.OpenFolder(System.IO.Path.Combine(owner.saveRoot, owner.gameFolder));
                if (DrawColoredButtonInRow(secondaryRow, 2, 3, LocalizationManager.Text("OPEN BACKUP", "ABRIR BACKUP"), new Color(0.08f, 0.35f, 0.65f, 1f)))
                    owner.OpenFolder(owner.backupManager.GetBackupRootPath(owner.gameFolder));
            }

            private void DrawRestorePointNameField()
            {
                string placeholder = LocalizationManager.Text("Restore Point Name (optional)", "Nome do ponto de restauração (opcional)");
                Rect fieldRect = GUILayoutUtility.GetRect(0f, 32f, GUILayout.ExpandWidth(true));
                GUI.SetNextControlName("BackupSaveRestorePointName");
                restorePointName = GUI.TextField(fieldRect, restorePointName, 30, fieldStyle);
                bool fieldFocused = GUI.GetNameOfFocusedControl() == "BackupSaveRestorePointName";
                if (string.IsNullOrEmpty(restorePointName) && !fieldFocused)
                    GUI.Label(fieldRect, placeholder, placeholderFieldStyle);
            }

            private void DrawMeshsaveSection()
            {
                DrawSectionHeader(LocalizationManager.Text("DELETE MESHSAVE FILE", "DELETAR ARQUIVO MESHSAVE"));
                GUILayout.Label(LocalizationManager.Text("Delete the meshsave.txt file to restore the vehicle format.", "Delete o arquivo meshsave.txt para restaurar o formato do veículo."), noteStyle);
                Rect deleteMeshsaveRect = GUILayoutUtility.GetRect(0f, 36f, GUILayout.ExpandWidth(true));
                if (DrawOutlinedButton(deleteMeshsaveRect, LocalizationManager.Text("DELETE MESHSAVE.TXT", "DELETAR MESHSAVE.TXT"), deleteButtonStyle, themeColor))
                    DeleteMeshSave();

                bool autoDelete = owner.autoDeleteMeshsaveValue;
                bool newAutoDelete = DrawLargeToggle(autoDelete, LocalizationManager.Text("Delete meshsave automatically", "Deletar meshsave automaticamente"));
                if (newAutoDelete != autoDelete)
                    owner.SetAutoDeleteMeshsave(newAutoDelete);
            }

            private void DrawImportSection()
            {
                if (!showImportSave && !showExternalImport)
                    return;

                DrawSectionHeader(LocalizationManager.Text("IMPORT SAVE", "IMPORTAR SAVE"));
                if (showImportSave)
                {
                    GUILayout.Label(LocalizationManager.Text("Import your save from My Summer Car to My Winter Car with backup.", "Importe seu save de My Summer Car para My Winter Car com backup."), noteStyle);
                    Rect importSaveRect = GUILayoutUtility.GetRect(0f, 34f, GUILayout.ExpandWidth(true));
                    if (DrawOutlinedButton(importSaveRect, LocalizationManager.Text("IMPORT SAVE FROM MY SUMMER CAR", "IMPORTAR SAVE DO MY SUMMER CAR"), buttonStyle, themeColor))
                        ImportSummerSave();
                }

                if (showExternalImport)
                {
                    GUILayout.Label(LocalizationManager.Text("Only import trusted backups. They may include mod DLLs.", "Importe só backups confiáveis. Podem conter DLLs de mods."), noteStyle);
                    Rect importAllRect = GUILayoutUtility.GetRect(0f, 34f, GUILayout.ExpandWidth(true));
                    if (DrawOutlinedButton(importAllRect, LocalizationManager.Text("IMPORT RESTORE POINTS", "IMPORTAR PONTOS DE RESTAURAÇÃO"), buttonStyle, themeColor))
                        ImportPoints();
                }
            }

            private void DrawFooterActions(Rect footerRect)
            {
                Rect infoRect = new Rect(footerRect.x, footerRect.y, footerRect.width, 54f);
                Rect closeRect = new Rect(footerRect.x, footerRect.y + 61f, footerRect.width, 36f);

                if (DrawOutlinedButton(infoRect, LocalizationManager.Text("INFORMATION", "INFORMAÇÕES"), buttonStyle, themeColor))
                    ShowDetail(GetInfoTitle(), BuildInfoText());
                if (DrawOutlinedButton(closeRect, LocalizationManager.Text("CLOSE", "FECHAR"), buttonStyle, themeColor))
                    isVisible = false;
            }

            private void ShowDetail(string title, string text)
            {
                detailTitle = title;
                detailText = text;
                detailScroll = Vector2.zero;
            }

            private void DrawDetailOverlay(Rect panelRect)
            {
                if (string.IsNullOrEmpty(detailText))
                    return;

                float detailWidth = Mathf.Min(980f, panelRect.width - 80f);
                float detailHeight = Mathf.Min(360f, panelRect.height - 70f);
                Rect detailRect = new Rect(panelRect.x + (panelRect.width - detailWidth) * 0.5f, panelRect.y + (panelRect.height - detailHeight) * 0.5f, detailWidth, detailHeight);
                DrawBorderedPanel(detailRect, themeColor, 3f);
                GUILayout.BeginArea(new Rect(detailRect.x + 18f, detailRect.y + 14f, detailRect.width - 36f, detailRect.height - 28f));
                GUILayout.BeginHorizontal();
                GUILayout.Label(detailTitle, titleStyle, GUILayout.Height(50f), GUILayout.ExpandWidth(true));
                if (GUILayout.Button("X", buttonStyle, GUILayout.Width(42f), GUILayout.Height(38f)))
                    detailText = "";
                GUILayout.EndHorizontal();
                detailScroll = GUILayout.BeginScrollView(detailScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                GUILayout.Label(detailText, detailTextStyle, GUILayout.ExpandWidth(true));
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }

            private string GetInfoTitle()
            {
                return LocalizationManager.Text("MOD INFORMATION", "INFORMAÇÕES DO MOD");
            }

            private string BuildInfoText()
            {
                string text = LocalizationManager.Text("<b>BackupSave - Backup System</b>", "<b>BackupSave - Sistema de Backup</b>") + "\n\n";
                text += LocalizationManager.Text(
                    "Creates compressed backups of your save and keeps restore tools available directly from the main menu.",
                    "Cria backups compactados do seu save e deixa as ferramentas de restauração direto no menu principal.") + "\n\n";

                text += LocalizationManager.Text(
                    "- Automatic backup: created when the save is loaded, preserving the current game state before you continue.",
                    "- Backup automático: criado quando o save é carregado, guardando o estado atual antes de continuar.") + "\n";
                text += LocalizationManager.Text(
                    "- Automatic restore monitors mortal saves only. Selecting Disabled stops monitoring even on mortal saves.",
                    "- A restauração automática monitora apenas saves mortais. A opção Desligada impede o monitoramento mesmo nesses saves.") + "\n";
                text += LocalizationManager.Text(
                    "- Restore points: permanent saves for important moments. They are not removed by the backup limit.",
                    "- Pontos de restauração: saves permanentes para momentos importantes. Eles não entram no limite de backups.") + "\n";
                text += LocalizationManager.Text(
                    "- Backup limit: removes older automatic backups when the selected limit is exceeded. Use 0 for unlimited.",
                    "- Limite de backups: remove backups automáticos antigos quando passa do limite. Use 0 para ilimitado.") + "\n";
                text += LocalizationManager.Text(
                    "- Name prefix: adds the character first name to new backups, useful when testing different saves.",
                    "- Prefixo de nome: adiciona o primeiro nome do personagem aos backups, útil para separar saves diferentes.") + "\n";
                text += LocalizationManager.Text(
                    "- Meshsave tool: deletes meshsave.txt so the game can rebuild the vehicle format when needed.",
                    "- Ferramenta meshsave: deleta meshsave.txt para o jogo recriar o formato do veículo quando precisar.") + "\n";
                text += LocalizationManager.Text(
                    "- External import: imports backups from SaveBackuper, MSC AutoBackup and MSC/MWC Save Backup Manager as restore points.",
                    "- Importação externa: importa backups do SaveBackuper, MSC AutoBackup e MSC/MWC Save Backup Manager como pontos de restauração.") + "\n";
                if (ModLoader.CurrentGame == Game.MyWinterCar)
                    text += LocalizationManager.Text(
                        "- MSC to MWC import: copies the My Summer Car save to My Winter Car and creates a safety backup first if a previous save exists.",
                        "- Importação MSC para MWC: copia o save do My Summer Car para My Winter Car e cria backup de segurança se houver um save anterior.") + "\n";
                text += "\n" + LocalizationManager.Text(
                    "Use OPEN SAVE for the original game save folder and OPEN BACKUP for BackupSave backups.",
                    "Use ABRIR SAVE para a pasta original do jogo e ABRIR BACKUP para os backups do BackupSave.");
                return text;
            }

            private bool DrawColoredButtonInRow(Rect rowRect, int index, int count, string text, Color color)
            {
                const float gap = 4f;
                float width = (rowRect.width - gap * (count - 1)) / count;
                Rect buttonRect = new Rect(rowRect.x + index * (width + gap), rowRect.y, width, rowRect.height);

                return DrawOutlinedButton(buttonRect, text, buttonStyle, color);
            }

            private bool DrawOutlinedButton(Rect rect, string text, GUIStyle style, Color fillColor)
            {
                GUI.DrawTexture(rect, whiteTexture);
                Rect innerRect = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
                bool isPressed = Event.current != null && rect.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
                Rect drawRect = isPressed
                    ? new Rect(innerRect.x, innerRect.y + 2f, innerRect.width, innerRect.height - 2f)
                    : innerRect;

                Color oldBackground = GUI.backgroundColor;
                GUI.backgroundColor = fillColor;
                bool clicked = GUI.Button(drawRect, text, style);
                GUI.backgroundColor = oldBackground;
                return clicked;
            }

            private int DrawStepper(int value, int minValue, int maxValue, string displayText, bool wrap)
            {
                int result = value;

                Rect stepperRect = GUILayoutUtility.GetRect(0f, 38f, GUILayout.ExpandWidth(true));
                Rect leftRect = new Rect(stepperRect.x, stepperRect.y + 1f, 48f, 36f);
                Rect rightRect = new Rect(stepperRect.xMax - 48f, stepperRect.y + 1f, 48f, 36f);
                Rect valueRect = new Rect(leftRect.xMax + 4f, stepperRect.y + 1f, stepperRect.width - 104f, 36f);

                if (DrawOutlinedButton(leftRect, "<", stepperButtonStyle, themeColor))
                    result--;

                DrawBorderedPanel(valueRect, themeColor, 2f);
                GUI.Label(valueRect, displayText, stepperValueStyle);

                if (DrawOutlinedButton(rightRect, ">", stepperButtonStyle, themeColor))
                    result++;

                if (result < minValue)
                    return wrap ? maxValue : minValue;
                if (result > maxValue)
                    return wrap ? minValue : maxValue;
                return result;
            }

            private bool DrawLargeToggle(bool value, string text)
            {
                Rect rect = GUILayoutUtility.GetRect(0f, 34f, GUILayout.ExpandWidth(true));
                Rect boxRect = new Rect(rect.x, rect.y + 5f, 24f, 24f);
                Rect labelRect = new Rect(rect.x + 34f, rect.y, rect.width - 34f, rect.height);

                DrawBorderedPanel(boxRect, themeDarkColor, 2f);
                if (value)
                {
                    Color oldColor = GUI.color;
                    GUI.color = Color.yellow;
                    GUI.DrawTexture(new Rect(boxRect.x + 5f, boxRect.y + 5f, boxRect.width - 10f, boxRect.height - 10f), whiteTexture);
                    GUI.color = oldColor;
                }
                GUI.Label(labelRect, text, noteStyle);

                return GUI.Button(rect, GUIContent.none, GUIStyle.none) ? !value : value;
            }

            private void DrawBorderedPanel(Rect rect, Color fill, float border)
            {
                GUI.DrawTexture(rect, whiteTexture);
                Color oldColor = GUI.color;
                GUI.color = fill;
                GUI.DrawTexture(new Rect(rect.x + border, rect.y + border, rect.width - border * 2f, rect.height - border * 2f), whiteTexture);
                GUI.color = oldColor;
            }

            private void DrawSectionHeader(string text)
            {
                GUILayout.Label(text, sectionHeaderStyle, GUILayout.Height(30f), GUILayout.ExpandWidth(true));
            }

            private void ClampSelectedIndex()
            {
                selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, owner.items.Count - 1));
            }

        }
    }
}
