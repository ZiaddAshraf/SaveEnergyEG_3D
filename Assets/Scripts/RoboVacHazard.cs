using UnityEngine;

namespace SaveEnergyEG
{
    /// <summary>
    /// 3D autonomous smart vacuum cleaner hazard roaming between XZ waypoints in gameplay rooms.
    /// Colliding with the player causes a brief 0.55s stun delay, camera shake, and bump SFX.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class RoboVacHazard : MonoBehaviour
    {
        [Header("Waypoints & Patrol")]
        [SerializeField] private Vector3 pointA = new Vector3(-3.5f, 0f, 0.5f);
        [SerializeField] private Vector3 pointB = new Vector3(3.5f, 0f, 0.5f);
        [SerializeField] private float speed = 3.8f;
        [SerializeField] private float bumpCooldown = 0.85f;

        private SphereCollider col;
        private Vector3 currentTarget;
        private float nextBumpTime;
        private Transform bodyTransform;

        public void Configure(Vector2 start, Vector2 end, float patrolSpeed = 2.4f)
        {
            Configure(new Vector3(start.x, 0f, start.y), new Vector3(end.x, 0f, end.y), patrolSpeed);
        }

        public void Configure(Vector3 start, Vector3 end, float patrolSpeed = 2.4f)
        {
            pointA = new Vector3(start.x, 0f, start.z);
            pointB = new Vector3(end.x, 0f, end.z);
            speed = patrolSpeed;
            transform.position = pointA;
            currentTarget = pointB;
        }

        private void Awake()
        {
            col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.48f;
            col.center = new Vector3(0f, 0.16f, 0f);

            if (transform.Find("Body") == null)
            {
                Build3DMesh();
            }
            else
            {
                bodyTransform = transform.Find("Body");
            }

            currentTarget = pointB;
        }

        private void Build3DMesh()
        {
            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            bodyTransform = body.transform;

            var darkMat = CreateLitMaterial(new Color(0.11f, 0.16f, 0.19f), 0.25f, 0.5f, Color.black);
            var ringMat = CreateLitMaterial(new Color(0.16f, 0.85f, 0.72f), 0.1f, 0.6f, new Color(0.12f, 0.78f, 0.65f) * 1.1f);
            var sensorMat = CreateLitMaterial(new Color(0.95f, 0.45f, 0.25f), 0.1f, 0.7f, new Color(0.9f, 0.35f, 0.18f) * 0.8f);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Disc";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(body.transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            disc.transform.localScale = new Vector3(0.76f, 0.09f, 0.76f);
            disc.GetComponent<Renderer>().sharedMaterial = darkMat;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "LedRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(body.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.17f, 0f);
            ring.transform.localScale = new Vector3(0.56f, 0.045f, 0.56f);
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;

            var dome = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dome.name = "SensorTurret";
            Destroy(dome.GetComponent<Collider>());
            dome.transform.SetParent(body.transform, false);
            dome.transform.localPosition = new Vector3(0f, 0.23f, 0.08f);
            dome.transform.localScale = new Vector3(0.24f, 0.05f, 0.24f);
            dome.GetComponent<Renderer>().sharedMaterial = sensorMat;
        }

        private static Material CreateLitMaterial(Color baseColor, float metallic, float smoothness, Color emission)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0.01f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return mat;
        }

        private void Update()
        {
            Vector3 currentPos = transform.position;
            Vector3 flatCurrent = new Vector3(currentPos.x, 0f, currentPos.z);
            Vector3 flatTarget = new Vector3(currentTarget.x, 0f, currentTarget.z);
            Vector3 toTarget = flatTarget - flatCurrent;
            float dist = toTarget.magnitude;

            if (dist <= 0.15f)
            {
                currentTarget = (currentTarget - pointA).sqrMagnitude < 0.01f ? pointB : pointA;
            }
            else
            {
                Vector3 moveDir = toTarget / dist;
                transform.position = flatCurrent + moveDir * (speed * Time.deltaTime);

                if (bodyTransform != null)
                {
                    Quaternion look = Quaternion.LookRotation(moveDir, Vector3.up);
                    float wobble = Mathf.Sin(Time.time * 8f) * 4f;
                    bodyTransform.rotation = Quaternion.Slerp(bodyTransform.rotation, look, Time.deltaTime * 10f) * Quaternion.Euler(0f, 0f, wobble);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < nextBumpTime) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                nextBumpTime = Time.time + bumpCooldown;
                player.Stun(0.85f);

                currentTarget = (currentTarget - pointA).sqrMagnitude < 0.01f ? pointB : pointA;
                Debug.Log("[Save Energy EG] Robo-Vac bumped into player!");
            }
        }
    }
}
