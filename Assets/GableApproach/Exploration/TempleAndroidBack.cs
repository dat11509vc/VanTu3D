using UnityEngine;

namespace VanTu.MP1
{
    internal sealed class TempleAndroidBack
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // The dispatcher invokes this on Android's UI thread. Unity objects
        // are accessed only when UXApp consumes the event in Update.
        [UnityEngine.Scripting.Preserve]
        private sealed class Callback : AndroidJavaProxy
        {
            internal int pending;

            internal Callback() : base("android.window.OnBackInvokedCallback") { }

            [UnityEngine.Scripting.Preserve]
            public void onBackInvoked() => System.Threading.Interlocked.Exchange(ref pending, 1);
        }

        private AndroidJavaObject activity;
        private Callback callback;
#endif

        public void Enable()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < 33 || callback != null) return;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null) return;
            var owner = activity;
            var listener = callback = new Callback();
            owner.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using var dispatcher = owner.Call<AndroidJavaObject>("getOnBackInvokedDispatcher");
                dispatcher.Call("registerOnBackInvokedCallback", 0, listener);
            }));
#endif
        }

        public bool Consume()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return callback != null && System.Threading.Interlocked.Exchange(ref callback.pending, 0) != 0;
#else
            return false;
#endif
        }

        public void Disable()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (callback == null) return;
            var owner = activity;
            var listener = callback;
            callback = null;
            activity = null;
            owner.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using (owner)
                using (var dispatcher = owner.Call<AndroidJavaObject>("getOnBackInvokedDispatcher"))
                    dispatcher.Call("unregisterOnBackInvokedCallback", listener);
            }));
#endif
        }
    }
}
