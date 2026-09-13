using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Unity.Notifications.Android;
using UnityEngine.Android;
#elif UNITY_IOS && !UNITY_EDITOR
using System.Collections;
using Unity.Notifications.iOS;
#endif

namespace MathSafari {
    /// <summary>
    /// Offline come-back reminder: one local notification scheduled 24 hours
    /// after the last time the app was used. Every open/resume cancels the
    /// pending one and schedules a fresh one (the timer resets), so it only
    /// ever fires when the child has actually been away a full day.
    /// Notification imagery is the app icon (iOS always shows it; Android
    /// falls back to it when no dedicated notification icon is configured).
    /// </summary>
    public class NotificationReminder : MonoBehaviour {
        // TESTING: 10 minutes. Restore to 1440 (24 h) before release!
        private const int    ReminderMinutes = 1440;
        private const string ChannelId     = "comeback_reminders";
        private const int    AndroidId     = 4201;
        private const string IosId         = "comeback_reminder";

        // Rotating reminder texts — one is picked at random each schedule.
        private static readonly (string title, string body)[] Messages = {
            ("Your safari friends miss you!",  "The monkeys are waiting to be counted. Come play!"),
            ("Time for a math adventure!",     "The jungle is calling — let's explore numbers together!"),
            ("Let's earn more stars!",         "A quick math game earns shiny new stars. Ready?"),
            ("The elephants need your help!",  "Can you count them all? Come back to Math Safari!"),
            ("Ready for number fun?",          "New adventures with 1, 2, 3 are waiting for you!"),
            ("Your math streak misses you!",   "Play today and keep your safari skills sharp!"),
        };

        private void Start() {
#if !TRAILER_CAPTURE
            // Skipped in trailer-capture builds so the iOS permission prompt
            // never appears over the recorded footage.
            RequestPermission();
#endif
            Reschedule();
        }

        // Resumed = the app was opened again → reset the 24 h timer.
        // Paused = heading to background → also refresh, so the countdown runs
        // from the last moment the app was actually in hand.
        private void OnApplicationPause(bool paused) => Reschedule();

        private (string title, string body) PickMessage() =>
            Messages[Random.Range(0, Messages.Length)];

#if UNITY_ANDROID && !UNITY_EDITOR
        private void RequestPermission() {
            var channel = new AndroidNotificationChannel {
                Id          = ChannelId,
                Name        = "Come-back reminders",
                Importance  = Importance.Default,
                Description = "Reminds you to keep up your math practice.",
            };
            AndroidNotificationCenter.RegisterNotificationChannel(channel);

            // Android 13+ needs the runtime permission for notifications to show.
            if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
                Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
        }

        private void Reschedule() {
            AndroidNotificationCenter.CancelScheduledNotification(AndroidId);
            var (title, body) = PickMessage();
            var notification = new AndroidNotification {
                Title    = title,
                Text     = body,
                FireTime = DateTime.Now.AddMinutes(ReminderMinutes),
            };
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, AndroidId);
        }

#elif UNITY_IOS && !UNITY_EDITOR
        private void RequestPermission() => StartCoroutine(RequestAuthorization());

        private IEnumerator RequestAuthorization() {
            using var req = new AuthorizationRequest(
                AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound, false);
            while (!req.IsFinished) yield return null;
        }

        private void Reschedule() {
            iOSNotificationCenter.RemoveScheduledNotification(IosId);
            var (title, body) = PickMessage();
            var notification = new iOSNotification {
                Identifier = IosId,
                Title      = title,
                Body       = body,
                ShowInForeground = false,
                Trigger    = new iOSNotificationTimeIntervalTrigger {
                    TimeInterval = System.TimeSpan.FromMinutes(ReminderMinutes),
                    Repeats      = false,
                },
            };
            iOSNotificationCenter.ScheduleNotification(notification);
        }

#else
        private void RequestPermission() { }

        private void Reschedule() {
            var (title, body) = PickMessage();
            Debug.Log($"[NotificationReminder] Would schedule in {ReminderMinutes}m: \"{title} — {body}\"");
        }
#endif
    }
}
