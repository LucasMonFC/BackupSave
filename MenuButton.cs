using System;
using System.Reflection;
using MSCLoader;
using UnityEngine;
using PlaySound = HutongGames.PlayMaker.Actions.PlaySound;

namespace BackupSave
{
    public partial class SaveManager
    {
        private partial class MenuBackupPanel
        {
            private GameObject menuButton;
            private bool restartRequested;
            private bool summerImportPending;

            public void Initialize(SaveManager modOwner)
            {
                owner = modOwner;
                InvokeRepeating("EnsureMenuButton", 0.1f, 0.5f);
            }

            private void RestartMenu()
            {
                restartRequested = true;
                Application.LoadLevel("MainMenu");
            }

            private void OnLevelWasLoaded(int level)
            {
                if (Application.loadedLevelName != "MainMenu")
                {
                    Destroy(gameObject);
                    return;
                }
                isVisible = false;
                summerImportPending = false;
                detailText = "";
                CancelInvoke();
                InvokeRepeating("EnsureMenuButton", 0.1f, 0.5f);
            }

            private void EnsureMenuButton()
            {
                if (owner == null) return;
                if (restartRequested)
                {
                    restartRequested = false;
                    ReapplyLocalization();
                }
                Transform root = FindButtonsRoot();
                if (root == null) return;
                Transform reference = GetMenuButtonReference(root);
                if (reference == null) return;

                Transform existing = root.Find("ButtonManageBackups");
                menuButton = existing == null ? Instantiate(reference.gameObject) as GameObject : existing.gameObject;
                if (menuButton == null) return;

                menuButton.name = "ButtonManageBackups";
                menuButton.transform.SetParent(root, false);
                menuButton.transform.localScale = reference.localScale;
                menuButton.transform.localRotation = reference.localRotation;
                FinalizeMenuButton(menuButton);
                menuButton.SetActive(true);
                CancelInvoke("EnsureMenuButton");
                RefreshMenuPosition();
            }

            private void RefreshSaveMenu(bool importedFromSummer)
            {
                summerImportPending = importedFromSummer;
                Transform root = menuButton != null ? menuButton.transform.parent : FindButtonsRoot();
                if (root != null)
                    MenuSaveCheck.Refresh(root, FindContinue(root), importedFromSummer);
                RefreshMenuPosition();
            }

            // A save operation can finish before Unity updates the native menu.
            // Check now and once after the transition, without polling every frame.
            private void RefreshMenuPosition()
            {
                CancelInvoke("Reposition");
                Reposition();
                Invoke("Reposition", 0.6f);
            }

            private void Reposition()
            {
                if (menuButton != null) PositionMenuButton(menuButton.transform.parent, menuButton);
            }

            private void ReapplyLocalization()
            {
                try
                {
                    Mod mod = GameIntegration.FindMod(LocalizationManager.GetBrazilianLocalizationModId());
                    if (mod == null) return;
                    if (!TryInvokeModCallback(mod, "A_OnMenuLoad"))
                        TryInvokeNoArgsMethod(mod, "Mod_OnMenuLoad");
                    TryInvokeNoArgsMethod(mod, "ReloadTranslations");
                }
                catch (Exception ex)
                {
                    GameIntegration.Error("Translation reload failed", "Falha ao recarregar tradução", ex);
                }
            }

            private bool TryInvokeModCallback(Mod mod, string callbackFieldName)
            {
                FieldInfo callbackField = typeof(Mod).GetField(callbackFieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Action callback = callbackField != null ? callbackField.GetValue(mod) as Action : null;
                if (callback == null)
                    return false;

                callback();
                return true;
            }

            private bool TryInvokeNoArgsMethod(Mod mod, string methodName)
            {
                MethodInfo method = mod.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (method == null || method.GetParameters().Length != 0)
                    return false;

                method.Invoke(mod, null);
                return true;
            }

            private Transform GetMenuButtonReference(Transform buttonsRoot)
            {
                Transform continueButton = FindContinue(buttonsRoot);
                if (IsVisible(continueButton))
                    return continueButton;

                Transform newButton = FindMenuTransform(buttonsRoot, "ButtonNewgame", "ButtonNew", "ButtonNewGame");
                if (newButton != null)
                    return newButton;

                Transform newButtonByText = FindMenuTransformByText(buttonsRoot, "NEW GAME", "NOVO JOGO");
                if (newButtonByText != null)
                    return newButtonByText;

                Transform creditsButton = FindMenuTransform(buttonsRoot, "ButtonCredits", "ButtonQuit");
                if (creditsButton != null)
                    return creditsButton;

                return FindMenuTransformByText(buttonsRoot, "CREDITS", "CRÉDITOS", "CREDITOS", "QUIT", "SAIR");
            }

            private void PositionMenuButton(Transform buttonsRoot, GameObject button)
            {
                if (buttonsRoot == null || button == null) return;
                Transform continueButton = FindContinue(buttonsRoot);
                if (summerImportPending) MenuSaveCheck.DisableContinue(continueButton);
                if (IsVisible(continueButton))
                {
                    button.transform.localPosition = continueButton.localPosition + new Vector3(0.018f, 0.095f, 0f);
                    return;
                }

                Transform reference = FindMenuTransform(buttonsRoot, "ButtonNewgame", "ButtonNew", "ButtonNewGame");
                if (reference == null)
                    reference = FindMenuTransformByText(buttonsRoot, "NEW GAME", "NOVO JOGO");
                if (reference == null) return;

                Transform creditsButton = FindMenuTransform(buttonsRoot, "ButtonCredits");
                if (creditsButton == null)
                    creditsButton = FindMenuTransformByText(buttonsRoot, "CREDITS", "CRÉDITOS", "CREDITOS");

                Vector3 noSaveOffset = new Vector3(0f, 0.105f, 0f);
                if (creditsButton != null && creditsButton.parent == reference.parent)
                {
                    Vector3 menuStep = reference.localPosition - creditsButton.localPosition;
                    if (menuStep.sqrMagnitude > 0.0001f)
                        noSaveOffset = menuStep * 0.92f;
                }

                button.transform.localPosition = reference.localPosition + noSaveOffset;
            }

            private Transform FindButtonsRoot()
            {
                GameObject root = GameObject.Find("Interface/Buttons");
                if (root != null) return root.transform;
                GameObject button = GameObject.Find("ButtonNewgame") ?? GameObject.Find("ButtonCredits");
                return button != null ? button.transform.parent : null;
            }

            private Transform FindMenuTransform(Transform root, params string[] names)
            {
                foreach (string name in names)
                {
                    Transform child = root.Find(name);
                    if (child != null) return child;
                }
                return null;
            }

            private Transform FindMenuTransformByText(Transform root, params string[] texts)
            {
                if (texts == null || texts.Length == 0)
                    return null;

                TextMesh[] textMeshes = root.GetComponentsInChildren<TextMesh>(true);
                for (int i = 0; i < textMeshes.Length; i++)
                {
                    TextMesh textMesh = textMeshes[i];
                    if (textMesh == null || string.IsNullOrEmpty(textMesh.text))
                        continue;

                    Transform candidate = textMesh.transform;
                    if (root != null && !candidate.IsChildOf(root))
                        continue;

                    string buttonText = textMesh.text.ToUpperInvariant();
                    for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                    {
                        if (buttonText.IndexOf(texts[textIndex].ToUpperInvariant()) >= 0)
                            return GetButtonRoot(candidate, root);
                    }
                }

                return null;
            }

            private Transform GetButtonRoot(Transform candidate, Transform buttonsRoot)
            {
                if (candidate == null || buttonsRoot == null)
                    return candidate;

                Transform current = candidate;
                while (current.parent != null && current.parent != buttonsRoot)
                    current = current.parent;

                return current;
            }

            private Transform FindContinue(Transform root)
            {
                Transform button = FindMenuTransform(root, "ButtonContinue");
                return button ?? FindMenuTransformByText(root, "CONTINUE", "CONTINUAR");
            }

            private bool IsVisible(Transform button)
            {
                if (button == null || !button.gameObject.activeInHierarchy) return false;
                Renderer[] renderers = button.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    return true;

                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && renderers[i].enabled && renderers[i].gameObject.activeInHierarchy)
                        return true;
                }
                return false;
            }

            private void FinalizeMenuButton(GameObject button)
            {
                foreach (TextMesh mesh in button.GetComponentsInChildren<TextMesh>(true)) mesh.text = "BACKUPS";

                BoxCollider collider = button.GetComponent<BoxCollider>();
                if (collider == null)
                    collider = button.AddComponent<BoxCollider>();
                if (button.GetComponent<MenuButtonClickHandler>() == null)
                {
                    Vector3 size = collider.size;
                    if (size == Vector3.zero)
                        size = new Vector3(2.8f, 0.45f, 0.35f);
                    else
                        size.x += 2f;
                    collider.size = size;
                }

                foreach (PlayMakerFSM fsm in button.GetComponents<PlayMakerFSM>())
                {
                    fsm.enabled = false;
                    Destroy(fsm);
                }

                MenuButtonClickHandler handler = button.GetComponent<MenuButtonClickHandler>();
                if (handler == null)
                    handler = button.AddComponent<MenuButtonClickHandler>();
                handler.Initialize(Toggle, button.transform.parent.Find("ButtonNewgame"));
            }

            private class MenuButtonClickHandler : MonoBehaviour
            {
                private Action callback;
                private Vector3 originalScale;
                private MenuSound clickSound;
                private MenuSound hoverSound;

                public void Initialize(Action clickCallback, Transform newGame)
                {
                    callback = clickCallback;
                    originalScale = transform.localScale;
                    var machines = newGame == null ? null : newGame.GetComponents<PlayMakerFSM>();
                    // New Game uses State 1 for DOWN and Action for OVER in both games.
                    clickSound = MenuSound.Read(machines, "State 1");
                    hoverSound = MenuSound.Read(machines, "Action");
                }

                private struct MenuSound
                {
                    private AudioClip clip;
                    private float volume;
                    private Vector3? position;

                    // Read each sound independently without running the native button's actions.
                    public static MenuSound Read(PlayMakerFSM[] machines, string stateName)
                    {
                        if (machines == null) return default(MenuSound);
                        try
                        {
                            foreach (PlayMakerFSM fsm in machines)
                            {
                                var state = fsm.Fsm.GetState(stateName);
                                if (state == null || state.Actions == null) continue;
                                foreach (var action in state.Actions)
                                {
                                    PlaySound sound = action as PlaySound;
                                    if (sound == null || !sound.Enabled || sound.clip == null) continue;
                                    AudioClip audio = sound.clip.Value as AudioClip;
                                    if (audio == null) continue;
                                    return new MenuSound
                                    {
                                        clip = audio,
                                        volume = sound.volume != null ? sound.volume.Value : 1f,
                                        position = sound.position == null || sound.position.IsNone
                                            ? (Vector3?)null : sound.position.Value
                                    };
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            GameIntegration.Error("Menu sound unavailable", "Som do menu indisponível", ex);
                        }
                        return default(MenuSound);
                    }

                    public void Play(Transform button)
                    {
                        if (clip != null)
                            AudioSource.PlayClipAtPoint(clip, position ?? button.position, volume);
                    }
                }

                private void Start()
                {
                    originalScale = transform.localScale;
                }

                private void OnMouseEnter()
                {
                    if (callback == null || IsMSCLoaderMenuOpen()) return;
                    if (originalScale == Vector3.zero)
                        originalScale = transform.localScale;
                    transform.localScale = originalScale * 0.95f;
                    hoverSound.Play(transform);
                }

                private void OnMouseExit()
                {
                    if (originalScale != Vector3.zero)
                        transform.localScale = originalScale;
                }

                private void OnMouseDown()
                {
                    if (callback == null || IsMSCLoaderMenuOpen()) return;
                    clickSound.Play(transform);
                    callback();
                }

                // The loader's menu class is internal in both supported builds.
                private static readonly Type MenuType = typeof(Mod).Assembly.GetType("MSCLoader.ModMenuButton");
                private static readonly FieldInfo Opened = MenuType == null ? null :
                    MenuType.GetField("opened", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                private bool IsMSCLoaderMenuOpen()
                {
                    if (Opened == null || Opened.FieldType != typeof(bool)) return false;
                    foreach (UnityEngine.Object menu in Resources.FindObjectsOfTypeAll(MenuType))
                        if (menu != null && (bool)Opened.GetValue(menu)) return true;
                    return false;
                }
            }
        }
    }
}
