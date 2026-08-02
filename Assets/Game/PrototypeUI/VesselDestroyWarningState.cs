using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class VesselDestroyWarningState
    {
        public const string PlayerPrefsKey =
            "Canel.PrototypeUI.VesselDestroyWarningAcknowledged";

        public static bool IsAcknowledged =>
            PlayerPrefs.GetInt(PlayerPrefsKey, 0) == 1;

        public static void Acknowledge()
        {
            PlayerPrefs.SetInt(PlayerPrefsKey, 1);
            PlayerPrefs.Save();
        }
    }
}
