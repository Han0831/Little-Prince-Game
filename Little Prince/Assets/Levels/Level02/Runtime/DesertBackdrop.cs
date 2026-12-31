using UnityEngine;
using UnityEngine.Video;

namespace LittlePrince.Level02
{
    /// <summary>A camera-filling, silent video background with a still image while loading or on error.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DesertBackdrop : MonoBehaviour
    {
        public Camera view;
        public VideoClip clip;
        public Texture fallback;
        // Assign an included unlit texture shader if the player strips shaders found by name.
        public Shader backdropShader;
        public float distance = 15f;
        public int sortingOrder = -1000;

        private Mesh quad;
        private MeshRenderer meshRenderer;
        private Material material;
        private RenderTexture videoTexture;
        private VideoPlayer player;
        private Texture shownTexture;
        private bool started;

        private void Start()
        {
            started = true;
            Initialize();
        }

        private void OnEnable()
        {
            if (started) Initialize();
        }

        private void Initialize()
        {
            if (view == null) view = Camera.main;
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sortingOrder = sortingOrder;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            quad = new Mesh { name = "Desert backdrop quad" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = quad;

            Shader shader = backdropShader != null ? backdropShader : Shader.Find("Unlit/Texture");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogError("DesertBackdrop: no unlit texture shader is available.", this);
                meshRenderer.enabled = false;
                return;
            }
            material = new Material(shader) { name = "Desert backdrop (runtime)" };
            meshRenderer.sharedMaterial = material;
            meshRenderer.enabled = true;
            Show(fallback != null ? fallback : Texture2D.blackTexture);

            if (clip == null) return;
            int width = Mathf.Clamp((int)clip.width, 1, 2048);
            int height = Mathf.Clamp((int)clip.height, 1, 2048);
            if (width == 1 || height == 1) { width = 1280; height = 720; }
            videoTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "Desert video (runtime)" };
            videoTexture.Create();
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = videoTexture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.isLooping = true;
            player.sendFrameReadyEvents = true;
            player.prepareCompleted += OnPrepared;
            player.frameReady += OnFrameReady;
            player.errorReceived += OnVideoError;
            player.Prepare();
        }

        private void OnPrepared(VideoPlayer source) => source.Play();

        private void OnFrameReady(VideoPlayer source, long frame)
        {
            if (source != player || videoTexture == null) return;
            Show(videoTexture);
            source.sendFrameReadyEvents = false;
        }

        private void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning("DesertBackdrop video failed; using still image: " + message, this);
            Show(fallback != null ? fallback : Texture2D.blackTexture);
        }

        private void Show(Texture texture)
        {
            shownTexture = texture;
            if (material != null) material.mainTexture = texture;
        }

        private void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view == null || !view.orthographic || material == null) return;
            float depth = Mathf.Clamp(distance, view.nearClipPlane + .1f, view.farClipPlane - .1f);
            transform.SetPositionAndRotation(view.transform.position + view.transform.forward * depth, view.transform.rotation);
            float height = view.orthographicSize * 2f;
            float width = height * view.aspect;
            transform.localScale = new Vector3(width, height, 1f);

            // Crop the image to fill rather than stretch at different window aspect ratios.
            if (shownTexture != null && shownTexture.height > 0)
            {
                float imageAspect = (float)shownTexture.width / shownTexture.height;
                float screenAspect = Mathf.Max(.001f, view.aspect);
                Vector2 scale = imageAspect > screenAspect
                    ? new Vector2(screenAspect / imageAspect, 1f)
                    : new Vector2(1f, imageAspect / screenAspect);
                material.mainTextureScale = scale;
                material.mainTextureOffset = (Vector2.one - scale) * .5f;
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.prepareCompleted -= OnPrepared;
                player.frameReady -= OnFrameReady;
                player.errorReceived -= OnVideoError;
                player.Stop();
                player.targetTexture = null;
                Destroy(player);
                player = null;
            }
            if (meshRenderer != null) meshRenderer.sharedMaterial = null;
            var filter = GetComponent<MeshFilter>();
            if (filter != null) filter.sharedMesh = null;
            if (videoTexture != null) { videoTexture.Release(); Destroy(videoTexture); videoTexture = null; }
            if (material != null) { Destroy(material); material = null; }
            if (quad != null) { Destroy(quad); quad = null; }
            shownTexture = null;
        }
    }
}
