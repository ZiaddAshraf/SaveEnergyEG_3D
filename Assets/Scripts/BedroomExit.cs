using TMPro;
using UnityEngine;

namespace SaveEnergyEG
{
    public sealed class BedroomExit : MonoBehaviour
    {
        private Transform doorPivot;
        private BoxCollider barrier;
        private Renderer lightStripRenderer;
        private Material lightStripMat;
        private TextMeshPro sign;
        private bool isOpen;

        private void Awake()
        {
            var frameMat = CreateLitMat(new Color32(152, 116, 77, 255), 0.05f, 0.35f);
            var doorMat = CreateLitMat(new Color32(132, 77, 47, 255), 0.05f, 0.3f);
            var brassMat = CreateLitMat(new Color32(255, 219, 146, 255), 0.7f, 0.7f);
            lightStripMat = CreateLitMat(Color.white, 0.1f, 0.5f);

            // Door frame jambs + lintel
            Block("FrameLeft", -0.82f, 1.05f, 0f, 0.18f, 2.1f, 0.42f, frameMat);
            Block("FrameRight", 0.82f, 1.05f, 0f, 0.18f, 2.1f, 0.42f, frameMat);
            Block("FrameTop", 0f, 2.15f, 0f, 1.82f, 0.18f, 0.44f, frameMat);

            // Hinged door pivot on left jamb
            var pivotGo = new GameObject("DoorPivot");
            pivotGo.transform.SetParent(transform, false);
            pivotGo.transform.localPosition = new Vector3(-0.72f, 0f, 0f);
            doorPivot = pivotGo.transform;

            var door = Block("Door", 0.72f, 1.0f, 0f, 1.44f, 2.0f, 0.12f, doorMat, doorPivot);
            var handle = Block("Handle", 0.55f, 0f, 0.1f, 0.14f, 0.08f, 0.12f, brassMat, door.transform);
            handle.transform.localScale = new Vector3(0.10f, 0.06f, 0.10f);

            // Solid barrier when locked
            var barrierGo = new GameObject("ExitBarrier");
            barrierGo.transform.SetParent(transform, false);
            barrierGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            barrier = barrierGo.AddComponent<BoxCollider>();
            barrier.size = new Vector3(1.5f, 2.0f, 0.5f);

            // Glowing threshold strip
            var strip = Block("Threshold", 0f, 2.28f, 0f, 1.6f, 0.12f, 0.46f, lightStripMat);
            lightStripRenderer = strip.GetComponent<Renderer>();

            // Floating world sign
            var signGo = new GameObject("Exit sign");
            signGo.transform.SetParent(transform, false);
            signGo.transform.localPosition = new Vector3(0f, 2.37f, 0f);
            sign = signGo.AddComponent<TextMeshPro>();
            sign.rectTransform.sizeDelta = new Vector2(2.6f, 0.6f);
            sign.alignment = TextAlignmentOptions.Center;
            sign.fontSize = 3.2f;
            sign.fontStyle = FontStyles.Bold;

            SetOpen(false);
        }

        private void LateUpdate()
        {
            if (sign != null && Camera.main != null)
            {
                sign.transform.rotation = Camera.main.transform.rotation;
            }
            if (doorPivot != null)
            {
                Quaternion target = Quaternion.Euler(0f, isOpen ? -85f : 0f, 0f);
                doorPivot.localRotation = Quaternion.Slerp(doorPivot.localRotation, target, Time.deltaTime * 8f);
            }
        }

        public void SetOpen(bool open)
        {
            isOpen = open;
            if (barrier != null) barrier.enabled = !open;
            Color col = open ? new Color32(150, 248, 153, 255) : new Color32(255, 170, 89, 255);
            if (lightStripMat != null)
            {
                if (lightStripMat.HasProperty("_BaseColor")) lightStripMat.SetColor("_BaseColor", col);
                if (lightStripMat.HasProperty("_Color")) lightStripMat.SetColor("_Color", col);
                if (lightStripMat.HasProperty("_EmissionColor"))
                {
                    lightStripMat.EnableKeyword("_EMISSION");
                    lightStripMat.SetColor("_EmissionColor", col * 1.2f);
                }
            }
            if (sign != null)
            {
                sign.text = open ? "EXIT - OPEN" : "LOCKED";
                sign.color = col;
            }
        }

        public bool Contains(Vector3 position)
        {
            var local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= 0.85f && Mathf.Abs(local.z) <= 0.95f;
        }

        private static GameObject Block(string label, float x, float y, float z, float w, float h, float d, Material mat, Transform customParent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = label;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(customParent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, h, d);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private GameObject Block(string label, float x, float y, float z, float w, float h, float d, Material mat)
            => Block(label, x, y, z, w, h, d, mat, transform);

        private static Material CreateLitMat(Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }
    }
}
