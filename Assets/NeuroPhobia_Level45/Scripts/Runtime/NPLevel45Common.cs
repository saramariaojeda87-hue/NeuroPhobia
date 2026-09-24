using System.Linq;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine;

namespace NeuroPhobia.Level45
{
    public static class NPLevel45Camera
    {
        private static Camera[] cameras;
        private static readonly Dictionary<Transform, Renderer[]> renderersByTarget = new Dictionary<Transform, Renderer[]>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            cameras = null;
            renderersByTarget.Clear();
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
        }
        private static void SceneLoaded(Scene scene, LoadSceneMode mode) { cameras = null; renderersByTarget.Clear(); }
        private static void SceneUnloaded(Scene scene) { cameras = null; renderersByTarget.Clear(); }
        public static Camera Find()
        {
            Camera tagged = Camera.main;
            if (tagged != null && tagged.enabled && tagged.gameObject.activeInHierarchy)
            {
                return tagged;
            }

            if (cameras == null) cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var camera in cameras) if (camera && camera.isActiveAndEnabled) return camera;
            return null;
        }

        public static Vector3 TargetCenter(Transform target)
        {
            if (target == null)
            {
                return Vector3.zero;
            }

            if (!renderersByTarget.TryGetValue(target, out var renderers))
            {
                renderers = target.GetComponentsInChildren<Renderer>(true);
                renderersByTarget.Add(target, renderers);
            }
            if (renderers.Length == 0)
            {
                return target.position;
            }

            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
            {
                bounds.Encapsulate(renderers[index].bounds);
            }

            return bounds.center;
        }

        public static bool IsLookingAt(
            Camera cameraComponent,
            Transform target,
            float viewportRadius)
        {
            if (cameraComponent == null || target == null)
            {
                return false;
            }

            Vector3 viewportPoint = cameraComponent.WorldToViewportPoint(
                TargetCenter(target));

            if (viewportPoint.z <= 0f)
            {
                return false;
            }

            Vector2 offset = new Vector2(
                viewportPoint.x - 0.5f,
                viewportPoint.y - 0.5f);

            return offset.magnitude <= viewportRadius;
        }
    }

    [RequireComponent(typeof(Canvas))]
    public sealed class NPFixedCanvasCameraBinder : MonoBehaviour
    {
        private Canvas targetCanvas;

        private void Awake()
        {
            targetCanvas = GetComponent<Canvas>();
            Bind();
        }

        private void LateUpdate()
        {
            Bind();
        }

        private void Bind()
        {
            if (targetCanvas == null)
            {
                return;
            }

            if (targetCanvas.renderMode != RenderMode.ScreenSpaceCamera)
            {
                return;
            }

            if (targetCanvas.worldCamera == null ||
                !targetCanvas.worldCamera.gameObject.activeInHierarchy)
            {
                targetCanvas.worldCamera = NPLevel45Camera.Find();
            }
        }
    }

    public static class NPLevel45Text
    {
        public static void Configure(TMP_Text textComponent)
        {
            if (textComponent == null)
            {
                return;
            }

            textComponent.textWrappingMode = TextWrappingModes.Normal;
            textComponent.raycastTarget = false;
        }
    }
}
