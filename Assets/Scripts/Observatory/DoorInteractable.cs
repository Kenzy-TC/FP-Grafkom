using UnityEngine;

namespace SkywardObservatory
{
    /// <summary>[Tambahan] Pintu ganda kubah (depan = sisi jembatan, belakang = sisi balkon).
    /// Collider trigger di ambang pintu (layer Interactable) menerima raycast PlayerInteraction; E / klik membuka
    /// atau menutup. Kedua daun pintu berputar pada engselnya (sumbu Y lokal) dengan easing smoothstep.
    /// Setiap daun punya BoxCollider + Rigidbody kinematic, jadi pintu yang tertutup benar-benar menghalangi pemain.</summary>
    [RequireComponent(typeof(Collider))]
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string doorName = "Pintu";
        [SerializeField] private Transform[] leaves = new Transform[0];
        [SerializeField] private float[] openAngles = new float[0];   // sudut Y saat terbuka penuh, per daun (bertanda)
        [SerializeField] private float openSeconds = 0.9f;

        private Quaternion[] _rest;
        private bool _open;
        private float _t;           // 0 = tertutup, 1 = terbuka

        public bool IsOpen => _open;
        public string PromptMessage => (_open ? "[E] Tutup " : "[E] Buka ") + doorName;

        private void Awake()
        {
            _rest = new Quaternion[leaves.Length];
            for (int i = 0; i < leaves.Length; i++) _rest[i] = leaves[i].localRotation;
        }

        public void Interact()
        {
            _open = !_open;
            Hud.Instance?.Toast(doorName + (_open ? " dibuka" : " ditutup"), 1.5f);
        }

        private void Update()
        {
            float target = _open ? 1f : 0f;
            if (Mathf.Approximately(_t, target)) return;
            _t = Mathf.MoveTowards(_t, target, Time.deltaTime / Mathf.Max(0.05f, openSeconds));
            float e = _t * _t * (3f - 2f * _t);   // smoothstep: pelan di awal & akhir
            for (int i = 0; i < leaves.Length; i++)
                leaves[i].localRotation = _rest[i] * Quaternion.Euler(0f, openAngles[i] * e, 0f);
        }

        public void Setup(string name, Transform[] l, float[] angles)
        { doorName = name; leaves = l; openAngles = angles; }
    }
}
