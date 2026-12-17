using System;

namespace BackupSave
{
    internal enum NoticeKind { Success, Info, Warning, Error }

    // One notice at a time. A newer action replaces the previous message immediately.
    internal sealed class PanelNotice
    {
        public readonly string Title;
        public readonly string Detail;
        public readonly NoticeKind Kind;
        private readonly float expiresAt;

        public PanelNotice(float now, string title, string detail = "", NoticeKind kind = NoticeKind.Success)
        {
            Title = title;
            Detail = detail;
            Kind = kind;
            float seconds = kind == NoticeKind.Error || kind == NoticeKind.Warning ? 7f : 4f;
            expiresAt = now + seconds;
        }

        public float Opacity(float now) => Math.Max(0f, Math.Min(1f, (expiresAt - now) / 0.4f));

        public static PanelNotice Restore(float now, bool success, bool point, string name)
        {
            if (!success)
                return new PanelNotice(now, LocalizationManager.Text("Restore failed", "Falha ao restaurar"), name, NoticeKind.Error);
            string title = point
                ? LocalizationManager.Text("Restore point applied", "Ponto de restauração aplicado")
                : LocalizationManager.Text("Backup restored", "Backup restaurado");
            return new PanelNotice(now, title, name);
        }

        public static PanelNotice Import(float now, int imported, int duplicates, int failures)
        {
            if (imported == 0 && failures == 0)
                return new PanelNotice(now, duplicates > 0
                    ? LocalizationManager.Text("All backups were already imported", "Todos os backups já foram importados")
                    : LocalizationManager.Text("No backups found to import", "Nenhum backup encontrado para importar"),
                    "", NoticeKind.Info);

            NoticeKind kind = failures == 0 ? NoticeKind.Success : imported == 0 ? NoticeKind.Error : NoticeKind.Warning;
            string title = kind == NoticeKind.Error ? LocalizationManager.Text("Import failed", "Falha na importação")
                : kind == NoticeKind.Warning ? LocalizationManager.Text("Some backups could not be imported", "Alguns backups não foram importados")
                : LocalizationManager.Text("Import complete", "Importação concluída");
            string detail = LocalizationManager.Text("Imported ", "Importados ") + imported
                + LocalizationManager.Text("   |   Duplicates ", "   |   Duplicados ") + duplicates
                + LocalizationManager.Text("   |   Failed ", "   |   Falhas ") + failures;
            return new PanelNotice(now, title, detail, kind);
        }
    }
}
