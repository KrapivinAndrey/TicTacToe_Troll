using System.Runtime.InteropServices;
using UnityEngine;

namespace FiveInARow
{
    public sealed class YandexBridge : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void FiveInARowReady();
#endif
        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            FiveInARowReady();
#else
            Debug.Log("Yandex SDK: редакторская заглушка, готовность игры локальная");
#endif
        }
    }
}
