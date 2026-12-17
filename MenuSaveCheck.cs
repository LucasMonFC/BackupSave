using System;
using UnityEngine;

namespace BackupSave
{
    internal static class MenuSaveCheck
    {
        public static void Refresh(Transform root, Transform button, bool importedFromSummer)
        {
            // Both games run Check Save on Interface/Buttons once when the menu loads.
            // Restart just that check so the game reads the new save's tags again.
            try
            {
                foreach (PlayMakerFSM check in root.GetComponents<PlayMakerFSM>())
                {
                    if (check.FsmName != "Check Save" || !check.enabled) continue;
                    bool restart = check.Fsm.RestartOnEnable;
                    try
                    {
                        check.Fsm.RestartOnEnable = true;
                        check.enabled = false;
                        check.enabled = true;
                    }
                    finally
                    {
                        check.Fsm.RestartOnEnable = restart;
                    }
                    break;
                }
            }
            catch (Exception ex)
            {
                GameIntegration.Error("Could not refresh Continue", "Falha ao atualizar Continuar", ex);
            }

            // An MSC import never supplies a playable MWC save. Disable the collider
            // and click FSM as well, even if the native check is missing or delayed.
            if (importedFromSummer) DisableContinue(button);
        }

        public static void DisableContinue(Transform button)
        {
            if (button != null && button.gameObject.activeSelf)
                button.gameObject.SetActive(false);
        }
    }
}
