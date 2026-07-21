using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Google.Play.Review;
#endif

namespace MathSafari {
    /// <summary>
    /// Native store-rating popup (SKStoreReviewController on iOS, Google Play
    /// In-App Review on Android). Requested on every app launch from the second
    /// one onwards (once per session), shortly after the main menu appears.
    /// Both stores throttle these OS-side, so the request is a hint — the popup
    /// may not always appear.
    /// </summary>
    public static class RatingPrompt {
        private const string LaunchCountKey = "ms_launch_count";

        private static bool _countedThisSession;
        private static bool _requestedThisSession;

        /// <summary>Call once at startup (GameManager.Awake).</summary>
        public static void CountLaunch() {
            if (_countedThisSession) return;
            _countedThisSession = true;
            PlayerPrefs.SetInt(LaunchCountKey, PlayerPrefs.GetInt(LaunchCountKey, 0) + 1);
            PlayerPrefs.Save();
        }

        /// <summary>Requests the native review popup on every launch from the
        /// second one onwards — at most once per session, so returning to the
        /// main menu mid-session doesn't re-trigger it.</summary>
        public static void MaybeRequest(MonoBehaviour host) {
            if (_requestedThisSession) return;
            if (PlayerPrefs.GetInt(LaunchCountKey, 0) < 2) return;

            _requestedThisSession = true;

#if UNITY_EDITOR
            Debug.Log("[RatingPrompt] Second launch — native review popup would show here on device.");
#elif UNITY_IOS
            UnityEngine.iOS.Device.RequestStoreReview();
#elif UNITY_ANDROID
            if (host != null) host.StartCoroutine(AndroidReviewFlow());
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static IEnumerator AndroidReviewFlow() {
            var reviewManager = new ReviewManager();
            var requestOp = reviewManager.RequestReviewFlow();
            yield return requestOp;
            if (requestOp.Error != ReviewErrorCode.NoError) {
                Debug.LogWarning($"[RatingPrompt] Review flow request failed: {requestOp.Error}");
                yield break;
            }
            yield return reviewManager.LaunchReviewFlow(requestOp.GetResult());
        }
#endif
    }
}
