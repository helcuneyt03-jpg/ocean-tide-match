#if TIDE_IAP
using System;

namespace Tide.View
{
    /// <summary>
    /// Store bridge, compiled only with the TIDE_IAP define. Connect it to Unity IAP once the package is installed
    /// and the Play Console product IDs exist (see TideMonetization Sku* constants). Until then it reports not ready,
    /// so nothing can be bought and nothing is given away.
    /// </summary>
    public static class TideIapBridge
    {
        public static bool Ready => false;

        public static void Buy(string sku, Action onPaid)
        {
            UnityEngine.Debug.LogWarning("[TideIap] store bridge not connected yet: " + sku);
        }

        public static void Restore(Action<string> onOwned, Action onDone) => onDone?.Invoke();
    }
}
#endif
