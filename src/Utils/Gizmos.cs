using BepInEx.Logging;
using EFT;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace RealismCommonLib.Utils
{
    //thanks to Solarint for this stuff
    public class DebugGizmos
    {
        public static bool DrawGizmos = PluginConfig.EnableGeneralLogging.Value;

        public class SingleObjects
        {
            public static GameObject Sphere(Vector3 position, float size, Color color, bool temporary = false, float expiretime = 1f)
            {
                if (!DrawGizmos)
                {
                    return null;
                }

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.GetComponent<Renderer>().material.color = color;
                sphere.GetComponent<Collider>().enabled = false;
                sphere.transform.position = position;
                sphere.transform.localScale = new Vector3(size, size, size);

                if (temporary)
                {
                    TempCoroutine.DestroyAfterDelay(sphere, expiretime);
                }

                return sphere;
            }

            public static GameObject Line(Vector3 startPoint, Vector3 endPoint, Color color, float lineWidth = 0.1f, bool temporary = false, float expiretime = 1f, bool taperLine = false)
            {
                if (!DrawGizmos)
                {
                    return null;
                }

                var lineObject = new GameObject();
                var lineRenderer = lineObject.AddComponent<LineRenderer>();

                lineRenderer.material.color = color;
                lineRenderer.startWidth = lineWidth;
                lineRenderer.endWidth = taperLine ? lineWidth / 4f : lineWidth;

                lineRenderer.SetPosition(0, startPoint);
                lineRenderer.SetPosition(1, endPoint);

                if (temporary)
                {
                    TempCoroutine.DestroyAfterDelay(lineObject, expiretime);
                }

                return lineObject;
            }

            public static GameObject Ray(Vector3 startPoint, Vector3 direction, Color color, float length = 0.35f, float lineWidth = 0.1f, bool temporary = false, float expiretime = 1f, bool taperLine = false)
            {
                if (!DrawGizmos)
                {
                    return null;
                }

                var rayObject = new GameObject();
                var lineRenderer = rayObject.AddComponent<LineRenderer>();

                lineRenderer.material.color = color;
                lineRenderer.startWidth = lineWidth;
                lineRenderer.endWidth = taperLine ? lineWidth / 4f : lineWidth;

                lineRenderer.SetPosition(0, startPoint);
                lineRenderer.SetPosition(1, startPoint + direction.normalized * length);

                if (temporary)
                {
                    TempCoroutine.DestroyAfterDelay(rayObject, expiretime);
                }

                return rayObject;
            }

           private static UnityEngine.Color GetColor(string colliderName)
            {
                float opacity = 0.6f;
                if (colliderName.Contains("_chest") || colliderName.Contains("_back") || colliderName.Contains("_side") || colliderName.ToLower() == "left" || colliderName.ToLower() == "right" || colliderName.ToLower() == "top") return Color.magenta;
                if (colliderName.Contains("SpineTopChest") || colliderName.Contains("SAPI_back")) return new UnityEngine.Color(1, 0, 0, opacity);
                if (colliderName.Contains("SpineLowerChest")) return new UnityEngine.Color(0, 1, 0, opacity);
                if (colliderName.Contains("PelvisBack")) return new UnityEngine.Color(0, 0, 1, opacity);
                if (colliderName.Contains("SideChestDown")) return new UnityEngine.Color(0.5f, 1f, 0, opacity);
                if (colliderName.Contains("SideChestUp")) return new UnityEngine.Color(0, 0.5f, 1f, opacity);
                if (colliderName.Contains("HumanSpine2")) return new UnityEngine.Color(1f, 0f, 0.5f, opacity);
                if (colliderName.Contains("HumanSpine3")) return new UnityEngine.Color(1f, 1f, 1f, opacity);
                if (colliderName.Contains("HumanPelvis")) return new UnityEngine.Color(0.5f, 1f, 0.5f, opacity);
                if (colliderName.ToLower().Contains("leg")) return new UnityEngine.Color(0f, 0f, 1f, opacity);
                if (colliderName.ToLower().Contains("arm")) return new UnityEngine.Color(1f, 0f, 0f, opacity);
                if (colliderName.ToLower().Contains("eye")) return new UnityEngine.Color(0f, 1f, 0f, opacity);
                if (colliderName.ToLower().Contains("jaw")) return new UnityEngine.Color(0f, 1f, 0f, opacity);
                if (colliderName.ToLower().Contains("ear")) return new UnityEngine.Color(1f, 1f, 1f, opacity);
                if (colliderName.ToLower().Contains("head")) return new UnityEngine.Color(1f, 0f, 0f, opacity);
                return new UnityEngine.Color(0, 0, 1, opacity);
            }

            // All three visualisers parent the gizmo to the collider's transform, so it follows the bone and gets
            // hidden/destroyed with it. Returned so the caller can remove it.
            public static GameObject VisualizeSphereCollider(SphereCollider sphereCollider, string colliderName, Color? color = null)
            {
                GameObject sphere = CreateGizmoPrimitive(PrimitiveType.Sphere, colliderName, color);

                Transform colliderTransform = sphereCollider.transform;
                sphere.transform.position = colliderTransform.TransformPoint(sphereCollider.center);
                sphere.transform.rotation = colliderTransform.rotation;
                // The primitive has radius 0.5; a sphere collider scales with the largest axis.
                sphere.transform.localScale = Vector3.one * (sphereCollider.radius * 2f * MaxAxis(colliderTransform.lossyScale));

                sphere.transform.SetParent(colliderTransform, true);
                return sphere;
            }

            public static GameObject VisualizeBoxCollider(BoxCollider boxCollider, string colliderName, Color? color = null)
            {
                GameObject cube = CreateGizmoPrimitive(PrimitiveType.Cube, colliderName, color);

                Transform colliderTransform = boxCollider.transform;
                cube.transform.position = colliderTransform.TransformPoint(boxCollider.center);
                cube.transform.rotation = colliderTransform.rotation;
                cube.transform.localScale = Vector3.Scale(colliderTransform.lossyScale, boxCollider.size);

                cube.transform.SetParent(colliderTransform, true);
                return cube;
            }

            public static GameObject VisualizeCapsuleCollider(CapsuleCollider capsuleCollider, string colliderName, Color? color = null)
            {
                GameObject capsule = CreateGizmoPrimitive(PrimitiveType.Capsule, colliderName, color);

                Transform colliderTransform = capsuleCollider.transform;
                capsule.transform.position = colliderTransform.TransformPoint(capsuleCollider.center);

                // The primitive runs along its y axis; turn it onto the collider's axis.
                Quaternion axis = capsuleCollider.direction == 0 ? Quaternion.Euler(0f, 0f, 90f)
                    : capsuleCollider.direction == 2 ? Quaternion.Euler(90f, 0f, 0f)
                    : Quaternion.identity;
                capsule.transform.rotation = colliderTransform.rotation * axis;

                // The primitive is 1 wide and 2 tall. Non-uniform scale squashes the end caps a little, fine for a gizmo.
                float diameter = capsuleCollider.radius * 2f;
                float height = Mathf.Max(capsuleCollider.height, diameter);
                capsule.transform.localScale = new Vector3(diameter, height / 2f, diameter) * MaxAxis(colliderTransform.lossyScale);

                capsule.transform.SetParent(colliderTransform, true);
                return capsule;
            }

            private static GameObject CreateGizmoPrimitive(PrimitiveType type, string colliderName, Color? color)
            {
                GameObject gizmo = GameObject.CreatePrimitive(type);
                gizmo.name = "Gizmo_" + colliderName;

                // Has to go now, not at end of frame. Under a hit collider (e.g. a plate) it would still register hits.
                UnityEngine.Object.DestroyImmediate(gizmo.GetComponent<Collider>());

                // Transparent/Diffuse isn't always in the build, so fall back to Standard (opaque)
                Renderer renderer = gizmo.GetComponent<Renderer>();
                Shader shader = Shader.Find("Transparent/Diffuse") ?? Shader.Find("Standard");
                if (shader != null) renderer.material = new Material(shader);
                renderer.material.color = color ?? GetColor(colliderName);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return gizmo;
            }

            private static float MaxAxis(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }


        public class DrawLists
        {
            private static ManualLogSource Logger;
            private Color ColorA;
            private Color ColorB;

            public DrawLists(Color colorA, Color colorB, string LogName = "", bool randomColor = false)
            {
                LogName += "[Drawer]";

                if (randomColor)
                {
                    ColorA = new Color(Random.value, Random.value, Random.value);
                    ColorB = new Color(Random.value, Random.value, Random.value);
                }
                else
                {
                    ColorA = colorA;
                    ColorB = colorB;
                }

                Logger = BepInEx.Logging.Logger.CreateLogSource(LogName);
            }

            /*                public void DrawTempPath(NavMeshPath Path, bool active, Color colorActive, Color colorInActive, float lineSize = 0.05f, float expireTime = 0.5f, bool useDrawerSetColors = false)
                            {
                                if (!DrawGizmos)
                                {
                                    return;
                                }

                                for (int i = 0; i < Path.corners.Length - 1; i++)
                                {
                                    Vector3 corner1 = Path.corners[i];
                                    Vector3 corner2 = Path.corners[i + 1];

                                    Color color;
                                    if (useDrawerSetColors)
                                    {
                                        color = active ? ColorA : ColorB;
                                    }
                                    else
                                    {
                                        color = active ? colorActive : colorInActive;
                                    }

                                    SingleObjects.Line(corner1, corner2, color, lineSize, true, expireTime);
                                }
                            }*/

            public void Draw(List<Vector3> list, bool destroy, float size = 0.1f, bool rays = false, float rayLength = 0.35f)
            {
                if (!DrawGizmos)
                {
                    DestroyDebug();
                    return;
                }
                if (destroy)
                {
                    DestroyDebug();
                }
                else if (list.Count > 0 && DebugObjects == null)
                {
                    Logger.LogWarning($"Drawing {list.Count} Vector3s");

                    DebugObjects = Create(list, size, rays, rayLength);
                }
            }

            public void Draw(Vector3[] array, bool destroy, float size = 0.1f, bool rays = false, float rayLength = 0.35f)
            {
                if (!DrawGizmos)
                {
                    DestroyDebug();
                    return;
                }
                if (destroy)
                {
                    DestroyDebug();
                }
                else if (array.Length > 0 && DebugObjects == null)
                {
                    Logger.LogWarning($"Drawing {array.Length} Vector3s");

                    DebugObjects = Create(array, size, rays, rayLength);
                }
            }

            private GameObject[] Create(List<Vector3> list, float size = 0.1f, bool rays = false, float rayLength = 0.35f)
            {
                List<GameObject> debugObjects = new List<GameObject>();
                foreach (var point in list)
                {
                    if (rays)
                    {
                        size *= Random.Range(0.5f, 1.5f);
                        rayLength *= Random.Range(0.5f, 1.5f);
                        var ray = SingleObjects.Ray(point, Vector3.up, ColorA, rayLength, size);
                        debugObjects.Add(ray);
                    }
                    else
                    {
                        var sphere = SingleObjects.Sphere(point, size, ColorA);
                        debugObjects.Add(sphere);
                    }
                }

                return debugObjects.ToArray();
            }

            private GameObject[] Create(Vector3[] array, float size = 0.1f, bool rays = false, float rayLength = 0.35f)
            {
                List<GameObject> debugObjects = new List<GameObject>();
                foreach (var point in array)
                {
                    if (rays)
                    {
                        size *= Random.Range(0.5f, 1.5f);
                        rayLength *= Random.Range(0.5f, 1.5f);
                        var ray = SingleObjects.Ray(point, Vector3.up, ColorA, rayLength, size);
                        debugObjects.Add(ray);
                    }
                    else
                    {
                        var sphere = SingleObjects.Sphere(point, size, ColorA);
                        debugObjects.Add(sphere);
                    }
                }

                return debugObjects.ToArray();
            }

            private void DestroyDebug()
            {
                if (DebugObjects != null)
                {
                    foreach (var point in DebugObjects)
                    {
                        Object.Destroy(point);
                    }

                    DebugObjects = null;
                }
            }

            private GameObject[] DebugObjects;
        }

        public class Components
        {
            /// <summary>
            /// Line between two objects that keeps following them every frame.
            /// </summary>
            public static GameObject FollowLine(GameObject startObject, GameObject endObject, float lineWidth, Color color)
            {
                var lineObject = new GameObject();
                var lineRenderer = lineObject.AddComponent<LineRenderer>();

                lineRenderer.material.color = color;
                lineRenderer.startWidth = lineWidth;
                lineRenderer.endWidth = lineWidth;

                lineRenderer.SetPosition(0, startObject.transform.position);
                lineRenderer.SetPosition(1, endObject.transform.position);

                var followLineScript = lineObject.AddComponent<FollowLineScript>();
                followLineScript.startObject = startObject;
                followLineScript.endObject = endObject;
                followLineScript.lineRenderer = lineRenderer;

                return lineObject;
            }

            public class FollowLineScript : MonoBehaviour
            {
                public FollowLineScript(System.IntPtr pointer) : base(pointer)
                {
                }

                public GameObject startObject;
                public GameObject endObject;
                public LineRenderer lineRenderer;
                public float yOffset = 1f;

                private void Update()
                {
                    lineRenderer.SetPosition(0, startObject.transform.position + new Vector3(0, yOffset, 0));
                    lineRenderer.SetPosition(1, endObject.transform.position + new Vector3(0, yOffset, 0));
                }

                public void SetColor(Color color)
                {
                    lineRenderer.material.color = color;
                }
            }
        }

        internal class TempCoroutine : MonoBehaviour
        {
            public TempCoroutine(System.IntPtr pointer) : base(pointer)
            {
            }

            // throwaway host for the destroy coroutine, a static method can't start one itself
            internal class TempCoroutineRunner : MonoBehaviour
            {
                public TempCoroutineRunner(System.IntPtr pointer) : base(pointer)
                {
                }
            }

            public static void DestroyAfterDelay(GameObject obj, float delay)
            {
                if (obj != null)
                {
                    var runner = new GameObject("TempCoroutineRunner").AddComponent<TempCoroutineRunner>();
                    runner.StartCoroutine(RunDestroyAfterDelay(obj, delay));
                }
            }

            private static IEnumerator RunDestroyAfterDelay(GameObject obj, float delay)
            {
                yield return new WaitForSeconds(delay);
                if (obj != null)
                {
                    Destroy(obj);
                }
                TempCoroutineRunner runner = obj?.GetComponentInParent<TempCoroutineRunner>();
                if (runner != null)
                {
                    Destroy(runner.gameObject);
                }
            }
        }
    }
}

