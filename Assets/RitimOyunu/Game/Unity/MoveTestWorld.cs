using System;
using System.Collections.Generic;
using RitimOyunu.Client;
using RitimOyunu.Game.Sim;
using RitimOyunu.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Game.Client
{
    /// <summary>
    /// Deneme alanının görüntüsü: zemin, çizgiler, engeller, küp karakter ve kamera.
    /// Hücre (x, y) dünyada (x, 0, y) noktasındadır.
    /// </summary>
    [DefaultExecutionOrder(50)] // Simülasyon o karede ilerledikten sonra
    public sealed class MoveTestWorld : MonoBehaviour
    {
        [SerializeField] private BeatConductor conductor;
        [SerializeField] private MoveTestDriver driver;
        [SerializeField] private Camera viewCamera;
        [Tooltip("Derlenmiş oyunda gölgelendirici bulunamazsa kullanılır. Menü tarafından atanır.")]
        [SerializeField] private Material fallbackMaterial;

        [Header("Yalnız görünüm")]
        [SerializeField] private float cameraSize = 6.5f;
        [SerializeField] private float cameraTilt = 60f;
        [SerializeField] private float cameraSmoothTime = 0.25f;
        [SerializeField] private float turnSpeed = 1440f; // derece/saniye
        [SerializeField] private float beatSquash = 0.06f;

        private static readonly Color GroundColor = new Color(0.33f, 0.33f, 0.31f);
        private static readonly Color LineColor = new Color(0.24f, 0.24f, 0.23f);
        private static readonly Color BlockColor = new Color(0.45f, 0.36f, 0.29f);
        private static readonly Color BodyColor = new Color(0.72f, 0.68f, 0.56f);
        private static readonly Color FaceColor = new Color(0.22f, 0.27f, 0.31f);

        private Transform _character, _body;
        private Vector3 _cameraFocus, _cameraVelocity;
        private Mesh _lineMesh;
        private readonly List<Material> _materials = new List<Material>();

        public void SetReferences(BeatConductor beatConductor, MoveTestDriver testDriver, Camera camera, Material material)
        {
            conductor = beatConductor;
            driver = testDriver;
            viewCamera = camera;
            fallbackMaterial = material;
        }

        private void Start()
        {
            World map = driver.World;
            var middle = new Vector3((map.Width - 1) * 0.5f, -0.1f, (map.Height - 1) * 0.5f);
            Box("Zemin", transform, middle, new Vector3(map.Width, 0.2f, map.Height), NewMaterial(GroundColor));
            CreateLines(map);

            Material blockMaterial = NewMaterial(BlockColor);
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
                if (map.IsObstacle(new Cell(x, y)))
                    Box("Engel", transform, new Vector3(x, 0.35f, y), new Vector3(0.94f, 0.7f, 0.94f), blockMaterial);

            _character = new GameObject("Karakter").transform;
            _character.SetParent(transform, false);
            _body = new GameObject("Govde").transform; // Ölçeği vuruşla değişir; tabanı zeminde kalır
            _body.SetParent(_character, false);
            Box("Kup", _body, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.6f, 0.6f), NewMaterial(BodyColor));
            // Koyu burun ve üst şerit öne bakar: yön, tepeden de okunur.
            Material faceMaterial = NewMaterial(FaceColor);
            Box("Burun", _body, new Vector3(0f, 0.3f, 0.38f), new Vector3(0.24f, 0.24f, 0.2f), faceMaterial);
            Box("Serit", _body, new Vector3(0f, 0.61f, 0.16f), new Vector3(0.24f, 0.04f, 0.28f), faceMaterial);

            _character.SetPositionAndRotation(CharacterPosition(), FacingRotation());
            _cameraFocus = _character.position;
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = cameraSize;
            viewCamera.nearClipPlane = 0.1f;
            viewCamera.farClipPlane = 100f;
            viewCamera.clearFlags = CameraClearFlags.SolidColor;
            viewCamera.backgroundColor = new Color(0.16f, 0.16f, 0.16f);
            PlaceCamera();
        }

        private void OnDestroy()
        {
            if (_lineMesh != null) Destroy(_lineMesh);
            foreach (Material material in _materials) Destroy(material);
        }

        private void Update()
        {
            _character.position = CharacterPosition();
            _character.rotation = Quaternion.RotateTowards(_character.rotation, FacingRotation(), turnSpeed * Time.deltaTime);

            double visualTime = conductor.Latency.VisualTime(conductor.SongTime);
            float pulse = (float)Math.Exp(-6.0 * conductor.Clock.PhaseAt(visualTime));
            _body.localScale = new Vector3(1f + beatSquash * pulse, 1f - beatSquash * pulse, 1f + beatSquash * pulse);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            _cameraFocus = Vector3.SmoothDamp(_cameraFocus, _character.position, ref _cameraVelocity, cameraSmoothTime);
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            Quaternion rotation = Quaternion.Euler(cameraTilt, 0f, 0f);
            viewCamera.transform.SetPositionAndRotation(_cameraFocus - rotation * Vector3.forward * 30f, rotation);
        }

        private Vector3 CharacterPosition()
        {
            GridPoint point = driver.View.PositionAt(driver.Now);
            return new Vector3((float)point.X, 0f, (float)point.Y);
        }

        private Quaternion FacingRotation() => Quaternion.Euler(0f, 90f * (int)driver.View.Facing, 0f);

        /// <summary>Hücre sınırları, tek ağ halinde ince dörtgenler. Dokuya gerek kalmaz.</summary>
        private void CreateLines(World map)
        {
            const float half = 0.02f;
            const float height = 0.005f;
            int count = map.Width + 1 + map.Height + 1;
            var vertices = new Vector3[count * 4];
            var normals = new Vector3[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                bool vertical = i <= map.Width;
                float at = (vertical ? i : i - map.Width - 1) - 0.5f;
                float x0 = vertical ? at - half : -0.5f, x1 = vertical ? at + half : map.Width - 0.5f;
                float z0 = vertical ? -0.5f : at - half, z1 = vertical ? map.Height - 0.5f : at + half;
                int v = i * 4, t = i * 6;
                vertices[v] = new Vector3(x0, height, z0);
                vertices[v + 1] = new Vector3(x0, height, z1);
                vertices[v + 2] = new Vector3(x1, height, z1);
                vertices[v + 3] = new Vector3(x1, height, z0);
                for (int n = 0; n < 4; n++) normals[v + n] = Vector3.up;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            _lineMesh = new Mesh { name = "IzgaraCizgileri", vertices = vertices, normals = normals, triangles = triangles };
            _lineMesh.RecalculateBounds();

            var lines = new GameObject("IzgaraCizgileri");
            lines.transform.SetParent(transform, false);
            lines.AddComponent<MeshFilter>().sharedMesh = _lineMesh;
            lines.AddComponent<MeshRenderer>().sharedMaterial = NewMaterial(LineColor);
        }

        private static void Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            // Malzeme hiç bulunamadıysa küpün kendi malzemesi kalır.
            if (material != null) box.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Material NewMaterial(Color color)
        {
            Material material = CreateMaterial(color, fallbackMaterial);
            if (material != null) _materials.Add(material);
            return material;
        }

        /// <summary>Etkin çizim hattına uygun düz renkli malzeme; hiç bulunamazsa null. Silmek çağıranın işidir.</summary>
        public static Material CreateMaterial(Color color, Material fallbackMaterial)
        {
            Shader shader = FindShader();
            Material material = shader != null ? new Material(shader)
                : fallbackMaterial != null ? new Material(fallbackMaterial) : null;
            if (material == null)
            {
                Debug.LogWarning("Uygun gölgelendirici bulunamadı; nesneler varsayılan malzemeyle çizilecek.");
                return null;
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color); // URP
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);         // Yerleşik
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.1f);
            return material;
        }

        /// <summary>Etkin çizim hattına uygun gölgelendirici; hiçbiri yoksa null.</summary>
        public static Shader FindShader()
        {
            string[] names = GraphicsSettings.currentRenderPipeline != null
                ? new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit" }
                : new[] { "Standard", "Unlit/Color" };
            foreach (string name in names)
            {
                Shader shader = Shader.Find(name);
                if (shader != null && shader.isSupported) return shader;
            }
            return null;
        }
    }
}
