using MSCLoader;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace BackupSave
{
    public partial class SaveManager : Mod
    {
        public override string ID => "BackupSave";
        public override string Name => "BackupSave";
        public override string Author => "LucasMonOficial";
        public override string Version => "2.1.0";
        public override string Description => LocalizationManager.Text(
            "Advanced automatic backup system with easy restore and backup limit control.",
            "Sistema avançado de backup automático com restauração fácil, controle de limite de backups.");
        public override Game SupportedGames => Game.MySummerCar | Game.MyWinterCar;

        private BackupManager backupManager;
        private SaveImportManager saveImportManager;
        private AutoRestoreManager autoRestoreManager;
        private LocalizationManager localizationManager;
        private string gameFolder;
        private string saveRoot;
        private MenuBackupPanel menuBackupPanel;

        public override void ModSetup()
        {
            gameFolder = GameIntegration.CurrentFolder;
            saveRoot = GameIntegration.SaveRoot();
            localizationManager = new LocalizationManager();
            backupManager = new BackupManager(saveRoot);
            saveImportManager = new SaveImportManager(saveRoot, backupManager);
            autoRestoreManager = new AutoRestoreManager(backupManager, saveRoot, localizationManager);
            LoadUiSettings();
            SetupFunction(Setup.OnLoad, OnLoad);
            SetupFunction(Setup.OnMenuLoad, OnMenuLoad);
        }

        private void OnLoad()
        {
            LocalizationManager.Refresh();
            autoRestoreManager.SetAutoRestoreMode(autoRestoreModeValue);
            autoRestoreManager.SetCharacterFirstName(prefixCharacterNameValue ? backupManager.GetCharacterFirstName(gameFolder) : "");
            autoRestoreManager.InitializeAutoRestore(gameFolder, "", backupLimitValue);
            if (autoRestoreManager.IsMonitoring)
                new GameObject("BackupSaveDeathMonitor").AddComponent<DeathMonitor>().Owner = this;
        }

        // Only a mortal session with a successful backup needs an Update callback.
        // Unity removes this object when the gameplay scene unloads.
        private sealed class DeathMonitor : MonoBehaviour
        {
            internal SaveManager Owner;

            private void Update()
            {
                if (Owner == null || Owner.isDisabled || !Owner.autoRestoreManager.IsMonitoring)
                {
                    Destroy(gameObject);
                    return;
                }
                Owner.autoRestoreManager.MonitorPlayerDeath(Owner.gameFolder);
            }
        }

        private void OnMenuLoad()
        {
            LocalizationManager.Refresh();
            backupManager.EnsureRestorePointFolder(gameFolder);
            autoRestoreManager.SetAutoRestoreMode(autoRestoreModeValue);
            autoRestoreManager.CompleteAutoRestore(gameFolder);
            if (autoDeleteMeshsaveValue) backupManager.DeleteMeshSaveFile(gameFolder);
            if (menuBackupPanel != null) return;
            GameObject panel = new GameObject("BackupSaveMenuPanel");
            menuBackupPanel = panel.AddComponent<MenuBackupPanel>();
            menuBackupPanel.Initialize(this);
            UnityEngine.Object.DontDestroyOnLoad(panel);
        }

        private int backupLimitValue = 50;
        private int autoRestoreModeValue = 1;
        private bool autoDeleteMeshsaveValue;
        private bool prefixCharacterNameValue;

        private void SetBackupLimit(int value)
        {
            backupLimitValue = Mathf.Clamp(value, 0, 100);
            SaveUiSettings();
        }

        private void SetAutoRestoreMode(int value)
        {
            autoRestoreModeValue = Mathf.Clamp(value, 0, 2);
            SaveUiSettings();
        }

        private void SetAutoDeleteMeshsave(bool value)
        {
            autoDeleteMeshsaveValue = value;
            SaveUiSettings();
        }

        private void SetPrefixCharacterName(bool value)
        {
            prefixCharacterNameValue = value;
            SaveUiSettings();
        }

        private string GetSettingsKey(string settingName)
        {
            return "BackupSave_" + gameFolder.Replace(" ", "") + "_" + settingName;
        }

        private void LoadUiSettings()
        {
            autoRestoreModeValue = Mathf.Clamp(PlayerPrefs.GetInt(GetSettingsKey("AutoRestoreMode"), 1), 0, 2);
            backupLimitValue = Mathf.Clamp(PlayerPrefs.GetInt(GetSettingsKey("BackupLimit"), 50), 0, 100);
            autoDeleteMeshsaveValue = PlayerPrefs.GetInt(GetSettingsKey("AutoDeleteMeshsave"), 0) == 1;
            prefixCharacterNameValue = PlayerPrefs.GetInt(GetSettingsKey("PrefixCharacterName"), 0) == 1;
        }

        private void SaveUiSettings()
        {
            try
            {
                PlayerPrefs.SetInt(GetSettingsKey("AutoRestoreMode"), autoRestoreModeValue);
                PlayerPrefs.SetInt(GetSettingsKey("BackupLimit"), backupLimitValue);
                PlayerPrefs.SetInt(GetSettingsKey("AutoDeleteMeshsave"), autoDeleteMeshsaveValue ? 1 : 0);
                PlayerPrefs.SetInt(GetSettingsKey("PrefixCharacterName"), prefixCharacterNameValue ? 1 : 0);
                PlayerPrefs.Save();
                menuBackupPanel.Notify(LocalizationManager.Text("Settings saved", "Configurações salvas"), "", NoticeKind.Info);
            }
            catch (Exception ex)
            {
                menuBackupPanel.Notify(LocalizationManager.Text("Could not save settings", "Falha ao salvar configurações"), "", NoticeKind.Error);
                GameIntegration.Error("Settings error", "Erro nas configurações", ex);
            }
        }

        private sealed class BackupItem
        {
            public readonly string Name, Label;
            public readonly bool Point;

            public BackupItem(string name, bool point)
            {
                Name = name;
                Point = point;
                Label = (point ? "<color=#ff9900>" + LocalizationManager.Text("RP: ", "PR: ")
                               : "<color=#21ff13>") + name + "</color>";
            }
        }

        private readonly List<BackupItem> items = new List<BackupItem>();

        private void RefreshBackupLists()
        {
            items.Clear();
            foreach (string name in backupManager.GetBackupList(gameFolder)) items.Add(new BackupItem(name, false));
            foreach (string name in backupManager.GetRestorePointList(gameFolder)) items.Add(new BackupItem(name, true));
        }

        private void OpenFolder(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
                menuBackupPanel.Notify(LocalizationManager.Text("Opening folder", "Abrindo pasta"), Path.GetFileName(folder), NoticeKind.Info);
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not open folder", "Falha ao abrir pasta", ex);
                menuBackupPanel.Notify(LocalizationManager.Text("Could not open folder", "Falha ao abrir pasta"), Path.GetFileName(folder), NoticeKind.Error);
            }
        }
    }
}
