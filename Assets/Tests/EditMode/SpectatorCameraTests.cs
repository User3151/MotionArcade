using System.Linq;
using MotionArcade.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MotionArcade.Tests
{
    // מצלמת הצילום לסרטונים ב-GitHub (גיא, 2026-11-24)
    public class SpectatorCameraTests
    {
        [Test]
        public void Level_RemovesTheHeadTilt_ButKeepsWhereItLooks()
        {
            Quaternion tilted = Quaternion.Euler(-15f, 40f, 25f);   // מסתכל קצת למעלה וימינה, הראש מוטה לצד
            Quaternion level = SpectatorCamera.Level(tilted);
            Assert.That(Vector3.Angle(level * Vector3.forward, tilted * Vector3.forward), Is.LessThan(0.01f), "same view direction");
            Assert.That(Vector3.Dot(level * Vector3.right, Vector3.up), Is.EqualTo(0f).Within(1e-4f), "no roll");
            Quaternion down = Quaternion.Euler(89.9f, 0f, 30f);
            Assert.That(SpectatorCamera.Level(down), Is.EqualTo(down), "straight down: nothing to level");
        }

        [Test]
        public void Follow_IsTheSameAtAnyFrameRate()
        {
            // שני פריימים של 90Hz = פריים אחד של 45Hz
            float at90 = SpectatorCamera.Follow(7f, 1f / 90f);
            float twice = 1f - (1f - at90) * (1f - at90);
            Assert.That(SpectatorCamera.Follow(7f, 2f / 90f), Is.EqualTo(twice).Within(1e-5f));
            Assert.That(SpectatorCamera.Follow(7f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void TheHub_HasASpectatorCamera_ThatOnlyDrawsTheWindow()
        {
            var hub = SceneManager.GetSceneByPath("Assets/Scenes/Hub.unity");
            bool opened = !hub.isLoaded;
            if (opened) hub = EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                var all = hub.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpectatorCamera>(true)).ToArray();
                Assert.That(all.Length, Is.EqualTo(1));
                var spec = all[0];
                var cam = spec.GetComponent<Camera>();
                var head = (Transform)new SerializedObject(spec).FindProperty("head").objectReferenceValue;
                Assert.That(head, Is.Not.Null);
                var main = head.GetComponent<Camera>();
                Assert.That(main, Is.Not.Null); Assert.That(main.CompareTag("MainCamera"), Is.True, "follows the headset camera");
                Assert.That(spec.CompareTag("MainCamera"), Is.False, "Camera.main stays the headset (panels face the head)");
                Assert.That(cam.stereoTargetEye, Is.EqualTo(StereoTargetEyeMask.None), "not drawn into the headset");
                // גיא קיבל סחרחורת: ב-URP רק allowXRRendering מונע מהמצלמה להצטייר לתוך הקסדה
                var data = spec.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                Assert.That(data, Is.Not.Null);
                Assert.That(data.allowXRRendering, Is.False, "the smoothed camera must never draw into the headset");
                Assert.That(cam.depth, Is.GreaterThan(main.depth), "drawn after the headset mirror, so the window shows it");
                Assert.That(spec.GetComponent<AudioListener>(), Is.Null, "sound stays with the head");
                Assert.That(cam.nearClipPlane, Is.LessThanOrEqualTo(0.05f), "sees the black fade sphere and the hands");
            }
            finally { if (opened) EditorSceneManager.CloseScene(hub, true); }
        }
    }
}
