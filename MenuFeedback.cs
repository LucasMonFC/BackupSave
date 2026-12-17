using UnityEngine;

namespace BackupSave
{
    public partial class SaveManager
    {
        private partial class MenuBackupPanel
        {
            private PanelNotice notice;
            private GUIStyle noticeTitleStyle;
            private GUIStyle noticeDetailStyle;

            public void Notify(string title, string detail = "", NoticeKind kind = NoticeKind.Success)
            {
                notice = new PanelNotice(Time.realtimeSinceStartup, title, detail, kind);
            }

            // Use the bottom of the scroll area without shifting the name field or action buttons.
            private void DrawNotice(ref Rect viewport)
            {
                if (notice == null) return;
                float opacity = notice.Opacity(Time.realtimeSinceStartup);
                if (opacity <= 0f)
                {
                    notice = null;
                    return;
                }

                bool hasDetail = notice.Detail.Length != 0;
                float height = hasDetail ? 54f : 36f;
                Rect box = new Rect(viewport.x, viewport.yMax - height, viewport.width, height);
                viewport.height = Mathf.Max(1f, viewport.height - height - 6f);
                if (Event.current.type != EventType.Repaint) return;

                Color accent;
                switch (notice.Kind)
                {
                    case NoticeKind.Error: accent = new Color(1f, 0.52f, 0.48f); break;
                    case NoticeKind.Warning: accent = new Color(1f, 0.8f, 0.34f); break;
                    case NoticeKind.Info: accent = new Color(0.52f, 0.86f, 1f); break;
                    default: accent = new Color(0.46f, 1f, 0.64f); break;
                }
                Color previous = GUI.color;
                GUI.color = new Color(0.04f, 0.08f, 0.11f, opacity);
                GUI.DrawTexture(box, whiteTexture);
                GUI.color = new Color(accent.r, accent.g, accent.b, opacity);
                GUI.DrawTexture(new Rect(box.x, box.y, 4f, box.height), whiteTexture);
                GUI.Label(new Rect(box.x + 13f, box.y + (hasDetail ? 5f : 7f), box.width - 22f, 22f),
                    notice.Title, noticeTitleStyle);
                if (hasDetail)
                {
                    GUI.color = new Color(1f, 1f, 1f, opacity);
                    GUI.Label(new Rect(box.x + 13f, box.y + 27f, box.width - 22f, 21f),
                        notice.Detail, noticeDetailStyle);
                }
                GUI.color = previous;
            }

            private void RestoreSelected(BackupItem item)
            {
                if (item == null) return;
                bool success = owner.backupManager.Restore(owner.gameFolder, item.Name, item.Point, false);
                notice = PanelNotice.Restore(Time.realtimeSinceStartup, success, item.Point, item.Name);
                if (success) RefreshSaveMenu(importedFromSummer: false);
            }

            private void DeleteSelected(BackupItem item)
            {
                if (item == null) return;
                bool deleted = item.Point ? owner.backupManager.DeleteRestorePointByName(owner.gameFolder, item.Name)
                                          : owner.backupManager.DeleteBackupByName(owner.gameFolder, item.Name);
                if (!deleted)
                {
                    Notify(LocalizationManager.Text("Could not delete item", "Falha ao excluir"), item.Name, NoticeKind.Error);
                    return;
                }
                Notify(item.Point ? LocalizationManager.Text("Restore point deleted", "Ponto de restauração excluído")
                                  : LocalizationManager.Text("Backup deleted", "Backup excluído"), item.Name);
                owner.RefreshBackupLists();
                ClampSelectedIndex();
            }

            private void CreatePoint()
            {
                string created = owner.backupManager.CreateRestorePoint(owner.gameFolder, restorePointName);
                if (created == null)
                {
                    string reason = !owner.backupManager.ValidateSaveFiles(owner.gameFolder)
                        ? LocalizationManager.Text("No valid save found.", "Nenhum save válido encontrado.")
                        : LocalizationManager.Text("Check the point name and available space.", "Confira o nome do ponto e o espaço disponível.");
                    Notify(LocalizationManager.Text("Could not create restore point", "Falha ao criar ponto"), reason, NoticeKind.Error);
                    return;
                }
                Notify(LocalizationManager.Text("Restore point created", "Ponto de restauração criado"), created);
                restorePointName = "";
                owner.RefreshBackupLists();
                ClampSelectedIndex();
            }

            private void DeleteMeshSave()
            {
                if (owner.backupManager.DeleteMeshSaveFile(owner.gameFolder, out bool missing))
                    Notify(LocalizationManager.Text("meshsave.txt deleted", "meshsave.txt excluído"));
                else if (missing)
                    Notify(LocalizationManager.Text("meshsave.txt not found", "meshsave.txt não encontrado"), "", NoticeKind.Info);
                else
                    Notify(LocalizationManager.Text("Could not delete meshsave.txt", "Falha ao excluir meshsave.txt"), "", NoticeKind.Error);
            }

            private void ImportSummerSave()
            {
                if (owner.saveImportManager.TryImportSummerSave("MWC-Backup", owner.backupLimitValue, out string reason))
                {
                    RefreshSaveMenu(importedFromSummer: true);
                    Notify(LocalizationManager.Text("MSC save imported into MWC", "Save do MSC importado para o MWC"),
                        LocalizationManager.Text("Select NEW GAME to start your MWC save.", "Escolha NOVO JOGO para iniciar a partida no MWC."));
                }
                else
                    Notify(LocalizationManager.Text("MSC import failed", "Falha ao importar o save do MSC"), reason, NoticeKind.Error);
                RefreshData();
            }

            private void ImportPoints()
            {
                int imported = owner.saveImportManager.ImportAllExternalBackups(owner.backupLimitValue,
                    out int duplicates, out int failures);
                notice = PanelNotice.Import(Time.realtimeSinceStartup, imported, duplicates, failures);
                RefreshData();
            }
        }
    }
}
