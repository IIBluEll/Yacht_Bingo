using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DiceBingo.Prototype
{
    internal sealed class DiceBingoRoller : IDisposable
    {
        private const float DIE_SIZE = 0.80f;
        private const float TRAY_WIDTH = 12.8f;
        private const float TRAY_DEPTH = 5.6f;
        private const float MAX_ATTEMPT_SECONDS = 4f;
        private const int MAX_RETHROWS = 2;

        // Low-resolution Point-filtered RenderTexture for authentic 3D Pixel Art rendering!
        private const int PIXEL_RT_WIDTH = 320;
        private const int PIXEL_RT_HEIGHT = 138;

        private static readonly Vector3 CUP_POSITION = new(-4.65f, 0.48f, 0f);
        private static readonly Vector3[] FACE_DIRECTIONS =
        {
            Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back, Vector3.down
        };
        private static readonly int[][] PIP_CELLS =
        {
            Array.Empty<int>(),
            new[] { 4 },
            new[] { 0, 8 },
            new[] { 0, 4, 8 },
            new[] { 0, 2, 6, 8 },
            new[] { 0, 2, 4, 6, 8 },
            new[] { 0, 2, 3, 5, 6, 8 }
        };

        private readonly Rigidbody[] _bodies = new Rigidbody[DiceBingoGame.DICE_COUNT];
        private readonly float[] _elapsed = new float[DiceBingoGame.DICE_COUNT];
        private readonly float[] _still = new float[DiceBingoGame.DICE_COUNT];
        private readonly int[] _rethrows = new int[DiceBingoGame.DICE_COUNT];
        private readonly Material[] _materials;
        private readonly Material _dieMat;
        private readonly Material _pipMat;
        private readonly Material _cupMat;
        private readonly PhysicsMaterial _contact;
        private readonly Mesh _cupMesh;
        private readonly Mesh _pipMesh;
        private readonly Camera _camera;
        private readonly GameObject _rootObj;
        private readonly Transform _cupTrans;
        private int _pending;

        public RenderTexture Texture { get; }
        public int[] Results { get; } = new int[DiceBingoGame.DICE_COUNT];
        public int FallbackCount { get; private set; }
        public Vector3 CupViewportPosition => _camera.WorldToViewportPoint(_cupTrans.TransformPoint(Vector3.up * 0.68f));
        public static bool IsPip(int value, int cell) => value is >= 1 and <= 6 && Array.IndexOf(PIP_CELLS[value], cell) >= 0;

        public DiceBingoRoller(Transform parentTrans, Shader surfaceShader, Texture2D feltPatternTex = null)
        {
            Shader shader = surfaceShader != null
                ? surfaceShader
                : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

            _rootObj = new GameObject("Midnight Pixel Dice Table");
            _rootObj.transform.SetParent(parentTrans, false);
            // Offset far down so it never interferes with anything else in world space
            _rootObj.transform.localPosition = new Vector3(0f, -50f, 0f);

            Material felt = MakeMaterial(shader, new Color32(25, 34, 86, 255), 0f, 0.12f);
            if (feltPatternTex != null)
            {
                if (felt.HasProperty("_BaseMap"))
                {
                    felt.SetTexture("_BaseMap", feltPatternTex);
                    felt.SetTextureScale("_BaseMap", new Vector2(8f, 4f));
                }
                else
                {
                    felt.mainTexture = feltPatternTex;
                    felt.mainTextureScale = new Vector2(8f, 4f);
                }
                SetMatColor(felt, Color.white);
            }

            Material rail = MakeMaterial(shader, new Color32(34, 28, 72, 255), 0.05f, 0.25f);
            _dieMat = MakeMaterial(shader, MidnightPalette.INK, 0f, 0.30f);
            _pipMat = MakeMaterial(shader, MidnightPalette.GOLD_INK, 0f, 0.22f);
            _cupMat = MakeMaterial(shader, new Color32(52, 64, 138, 255), 0.08f, 0.32f);
            Material brass = MakeMaterial(shader, MidnightPalette.GOLD, 0.35f, 0.52f);

            _materials = new[] { felt, rail, _dieMat, _pipMat, _cupMat, brass };
            _contact = new PhysicsMaterial("Dice Contact")
            {
                staticFriction = 0.54f,
                dynamicFriction = 0.44f,
                bounciness = 0.28f
            };

            Transform tableTrans = _rootObj.transform;
            MakeBox("Indigo Felt", new Vector3(0f, -0.18f, 0f), new Vector3(TRAY_WIDTH, 0.36f, TRAY_DEPTH), tableTrans, felt, _contact);
            for (int side = -1; side <= 1; side += 2)
            {
                MakeBox("Long Rail", new Vector3(0f, 0.19f, side * TRAY_DEPTH * 0.5f), new Vector3(TRAY_WIDTH + 0.7f, 0.76f, 0.38f), tableTrans, rail, _contact);
                MakeBox("End Rail", new Vector3(side * TRAY_WIDTH * 0.5f, 0.19f, 0f), new Vector3(0.38f, 0.76f, TRAY_DEPTH), tableTrans, rail, _contact);
                MakeBox("Gold Inlay", new Vector3(0f, 0.576f, side * TRAY_DEPTH * 0.5f), new Vector3(TRAY_WIDTH + 0.68f, 0.02f, 0.065f), tableTrans, brass, null);
            }

            _cupMesh = MakePixelCupMesh();
            _cupTrans = MakeMesh("Pixel Cup", _cupMesh, _cupMat, tableTrans).transform;
            _cupTrans.localPosition = CUP_POSITION;

            // Gold rim band on cup for crisp pixel silhouette
            Transform rimTrans = MakeBox("Cup Rim", new Vector3(0f, 1.32f, 0f), new Vector3(1.48f, 0.09f, 1.48f), _cupTrans, brass, null).transform;
            rimTrans.localRotation = Quaternion.Euler(0f, 45f, 0f);

            _pipMesh = MakeSquarePipMesh();
            for (int index = 0; index < _bodies.Length; index++)
            {
                GameObject dieObj = MakeBox($"Die {index + 1}", Vector3.zero, Vector3.one * DIE_SIZE, tableTrans, _dieMat, _contact);
                for (int face = 0; face < FACE_DIRECTIONS.Length; face++)
                {
                    Quaternion rotation = Quaternion.FromToRotation(Vector3.up, FACE_DIRECTIONS[face]);
                    foreach (int pip in PIP_CELLS[face + 1])
                    {
                        Transform pipTrans = MakeMesh("Pip", _pipMesh, _pipMat, dieObj.transform).transform;
                        pipTrans.localPosition = rotation * new Vector3((pip % 3 - 1) * 0.245f, 0.503f, (pip / 3 - 1) * 0.245f);
                        pipTrans.localRotation = rotation;
                    }
                }
                Rigidbody body = dieObj.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.linearDamping = 0.45f;
                body.angularDamping = 0.75f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.maxAngularVelocity = 28f;
                _bodies[index] = body;
                dieObj.SetActive(false);
            }

            var cameraObj = new GameObject("Pixel Table Camera", typeof(Camera));
            cameraObj.transform.SetParent(tableTrans, false);
            cameraObj.transform.localPosition = new Vector3(0f, 9.2f, -6.0f);
            cameraObj.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -9.2f, 6.0f));
            _camera = cameraObj.GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 3.35f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(9, 12, 31, 255);
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 30f;
            _camera.allowMSAA = false;

            Texture = new RenderTexture(PIXEL_RT_WIDTH, PIXEL_RT_HEIGHT, 24)
            {
                name = "Pixel Dice Table RT",
                antiAliasing = 1,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _camera.targetTexture = Texture;
            _camera.aspect = (float)Texture.width / Texture.height;

            var lightObj = new GameObject("Table Key Light", typeof(Light));
            lightObj.transform.SetParent(tableTrans, false);
            lightObj.transform.localRotation = Quaternion.Euler(58f, -28f, 0f);
            Light key = lightObj.GetComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color32(255, 243, 222, 255);
            key.intensity = 1.55f;
            key.shadows = LightShadows.Hard;

            var fillObj = new GameObject("Table Cyan Fill Light", typeof(Light));
            fillObj.transform.SetParent(tableTrans, false);
            fillObj.transform.localRotation = Quaternion.Euler(48f, 148f, 0f);
            Light fill = fillObj.GetComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color32(120, 210, 255, 255);
            fill.intensity = 0.68f;

            Hide();
        }

        public void ApplySetTheme(DiceSetDef setDef)
        {
            if (setDef == null) return;
            SetMatColor(_dieMat, setDef.DieColor);
            SetMatColor(_pipMat, setDef.PipColor);
            SetMatColor(_cupMat, setDef.CupColor);
        }

        public void Show(bool renderTable)
        {
            _camera.enabled = renderTable;
            _cupTrans.localPosition = CUP_POSITION;
            _cupTrans.localRotation = Quaternion.identity;
            _rootObj.SetActive(true);
        }

        public void Shake(float time, float strength)
        {
            // Stepped time quantization gives authentic pixel-art jitter!
            float stepped = Mathf.Floor(time * 24f) / 24f;
            _cupTrans.localPosition = CUP_POSITION + Vector3.right * (Mathf.Sin(stepped * 38f) * 0.25f * strength);
            _cupTrans.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stepped * 33f) * 20f * strength);
        }

        public void Tip(float progress)
        {
            float stepped = Mathf.Floor(progress * 8f) / 8f;
            _cupTrans.localPosition = CUP_POSITION + new Vector3(0.22f, 0.82f, 0f) * stepped;
            _cupTrans.localRotation = Quaternion.Euler(0f, 0f, -104f * stepped);
        }

        public void Throw(int diceMask)
        {
            _pending = diceMask;
            FallbackCount = 0;
            Array.Clear(Results, 0, Results.Length);
            Array.Clear(_rethrows, 0, _rethrows.Length);
            for (int index = 0; index < _bodies.Length; index++)
            {
                if (DiceBingoGame.Contains(diceMask, index))
                {
                    int order = DiceBingoGame.CountBits(diceMask & ((1 << index) - 1));
                    float offset = order - (DiceBingoGame.CountBits(diceMask) - 1) * 0.5f;
                    Vector3 position = _rootObj.transform.TransformPoint(new Vector3(-3.42f + Random.Range(-0.10f, 0.10f), 1.48f + (order % 2) * 0.48f, offset * 0.83f));
                    Vector3 velocity = new(Random.Range(2.5f, 5.1f), Random.Range(0.35f, 1.45f), Random.Range(-1.1f, 1.1f));
                    Launch(index, position, velocity);
                }
                else
                {
                    _bodies[index].gameObject.SetActive(false);
                }
            }
        }

        public bool Step(float deltaTime)
        {
            for (int index = 0; index < _bodies.Length; index++)
            {
                if (!DiceBingoGame.Contains(_pending, index))
                {
                    continue;
                }
                Rigidbody body = _bodies[index];
                Vector3 localPos = _rootObj.transform.InverseTransformPoint(body.position);
                _elapsed[index] += deltaTime;
                bool outside = Mathf.Abs(localPos.x) > TRAY_WIDTH * 0.5f || Mathf.Abs(localPos.z) > TRAY_DEPTH * 0.5f || localPos.y < -0.35f;
                bool slow = body.linearVelocity.sqrMagnitude < 0.015f && body.angularVelocity.sqrMagnitude < 0.12f;
                _still[index] = slow ? _still[index] + deltaTime : 0f;
                if (!outside && _still[index] >= 0.22f && localPos.y < 0.60f && TryReadTopFace(body.rotation, out int face))
                {
                    SetResult(index, face);
                }
                else if (outside || _still[index] >= 0.22f || _elapsed[index] >= MAX_ATTEMPT_SECONDS)
                {
                    Recover(index);
                }
            }
            return _pending == 0;
        }

        public void Hide()
        {
            _rootObj.SetActive(false);
            foreach (Rigidbody body in _bodies)
            {
                if (body != null) body.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            if (_camera != null)
            {
                _camera.targetTexture = null;
            }
            if (Texture != null)
            {
                Texture.Release();
                UnityEngine.Object.Destroy(Texture);
            }
            UnityEngine.Object.Destroy(_cupMesh);
            UnityEngine.Object.Destroy(_pipMesh);
            UnityEngine.Object.Destroy(_contact);
            foreach (Material material in _materials)
            {
                UnityEngine.Object.Destroy(material);
            }
            UnityEngine.Object.Destroy(_rootObj);
        }

        private void Launch(int index, Vector3 worldPos, Vector3 velocity)
        {
            Rigidbody body = _bodies[index];
            Quaternion rotation = Random.rotationUniform;
            if (!body.gameObject.activeSelf)
            {
                body.transform.SetPositionAndRotation(worldPos, rotation);
                body.gameObject.SetActive(true);
            }
            body.position = worldPos;
            body.rotation = rotation;
            body.isKinematic = false;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.onUnitSphere * Random.Range(9f, 19f);
            body.WakeUp();
            _elapsed[index] = 0f;
            _still[index] = 0f;
        }

        private void Recover(int index)
        {
            Vector3 localSpot = FindClearLocalSpot(index);
            Vector3 worldSpot = _rootObj.transform.TransformPoint(localSpot);
            if (_rethrows[index] < MAX_RETHROWS)
            {
                _rethrows[index]++;
                Launch(index, worldSpot + Vector3.up * 1.2f, new Vector3(Random.Range(-0.55f, 0.55f), 0.2f, Random.Range(-0.55f, 0.55f)));
                return;
            }

            int face = Random.Range(1, 7);
            SetResult(index, face);
            _bodies[index].position = worldSpot + Vector3.up * (DIE_SIZE * 0.5f);
            _bodies[index].rotation = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Quaternion.FromToRotation(FACE_DIRECTIONS[face - 1], Vector3.up);
            FallbackCount++;
        }

        private Vector3 FindClearLocalSpot(int index)
        {
            const int spots = 15;
            int start = Random.Range(0, spots);
            for (int offset = 0; offset < spots; offset++)
            {
                int slot = (start + offset) % spots;
                Vector3 spot = new((slot % 5 - 2) * 2.06f, 0f, (slot / 5 - 1) * 1.62f);
                bool occupied = false;
                for (int other = 0; other < _bodies.Length; other++)
                {
                    if (other == index || !_bodies[other].gameObject.activeSelf)
                    {
                        continue;
                    }
                    Vector3 otherLocal = _rootObj.transform.InverseTransformPoint(_bodies[other].position);
                    Vector3 separation = otherLocal - spot;
                    separation.y = 0f;
                    occupied |= separation.sqrMagnitude < 1.4f;
                }
                if (!occupied)
                {
                    return spot;
                }
            }
            return Vector3.zero;
        }

        private void SetResult(int index, int face)
        {
            Results[index] = face;
            _bodies[index].isKinematic = true;
            _pending &= ~(1 << index);
        }

        private static bool TryReadTopFace(Quaternion rotation, out int face)
        {
            face = 0;
            for (int index = 0; index < FACE_DIRECTIONS.Length; index++)
            {
                if (Vector3.Dot(rotation * FACE_DIRECTIONS[index], Vector3.up) >= 0.965f)
                {
                    face = index + 1;
                    return true;
                }
            }
            return false;
        }

        private static void SetMatColor(Material mat, Color col)
        {
            if (mat == null) return;
            mat.color = col;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", col);
            }
        }

        private static Material MakeMaterial(Shader shader, Color color, float metallic, float smoothness)
        {
            var material = new Material(shader);
            SetMatColor(material, color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private static GameObject MakeBox(string name, Vector3 position, Vector3 size, Transform parentTrans, Material material, PhysicsMaterial contact)
        {
            GameObject boxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boxObj.name = name;
            boxObj.transform.SetParent(parentTrans, false);
            boxObj.transform.localPosition = position;
            boxObj.transform.localScale = size;
            boxObj.GetComponent<MeshRenderer>().sharedMaterial = material;
            BoxCollider collider = boxObj.GetComponent<BoxCollider>();
            collider.enabled = contact != null;
            collider.sharedMaterial = contact;
            return boxObj;
        }

        private static GameObject MakeMesh(string name, Mesh mesh, Material material, Transform parentTrans)
        {
            var meshObj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            meshObj.transform.SetParent(parentTrans, false);
            meshObj.GetComponent<MeshFilter>().sharedMesh = mesh;
            meshObj.GetComponent<MeshRenderer>().sharedMaterial = material;
            return meshObj;
        }

        // Low-poly octagonal cup mesh so facets look crisp and retro in the 320x138 Point RT!
        private static Mesh MakePixelCupMesh()
        {
            const int segments = 12;
            Vector2[] rings = { new(0.60f, 0f), new(0.78f, 1.28f), new(0.72f, 1.38f), new(0.65f, 1.32f), new(0.50f, 0.09f) };
            var vertices = new Vector3[rings.Length * segments];
            var triangles = new int[(rings.Length - 1) * segments * 6];
            for (int ring = 0; ring < rings.Length; ring++)
            {
                for (int segment = 0; segment < segments; segment++)
                {
                    float radians = segment * Mathf.PI * 2f / segments;
                    int first = ring * segments + segment;
                    vertices[first] = new Vector3(Mathf.Cos(radians) * rings[ring].x, rings[ring].y, Mathf.Sin(radians) * rings[ring].x);
                    if (ring + 1 == rings.Length) continue;

                    int next = ring * segments + (segment + 1) % segments;
                    int triangle = first * 6;
                    triangles[triangle] = first;
                    triangles[triangle + 1] = first + segments;
                    triangles[triangle + 2] = next;
                    triangles[triangle + 3] = next;
                    triangles[triangle + 4] = first + segments;
                    triangles[triangle + 5] = next + segments;
                }
            }
            var mesh = new Mesh { name = "Octagonal Pixel Cup", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh MakeSquarePipMesh()
        {
            const float half = 0.068f;
            Vector3[] vertices =
            {
                new(-half, 0f, -half),
                new(-half, 0f, half),
                new(half, 0f, half),
                new(half, 0f, -half)
            };
            int[] triangles = { 0, 1, 2, 0, 2, 3 };
            var mesh = new Mesh { name = "Square Pixel Pip", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
