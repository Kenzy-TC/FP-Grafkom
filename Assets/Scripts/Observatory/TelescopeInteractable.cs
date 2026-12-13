using UnityEngine;
using UnityEngine.Rendering;

namespace SkywardObservatory
{
    /// <summary>Interaction type 4: look through the brass telescope on the observation balcony.
    /// The player camera moves to the eyepiece, FOV narrows (zoom), mouse aims the tube,
    /// a "scope" Volume (vignette + DOF) fades in. E / Esc / right mouse button exits.
    /// The telescope's own renderers are hidden while looking through it: the camera sits behind the tube,
    /// so otherwise the tube itself fills the narrow zoomed view.</summary>
    [RequireComponent(typeof(Collider))]
    public class TelescopeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform tube;               // pivot of the tube (points +Z)
        [SerializeField] private Transform eyepiece;           // camera anchor at the back of the tube
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Volume scopeVolume;
        [SerializeField] private float zoomFov = 14f;
        [SerializeField] private float sensitivity = 0.6f;
        [SerializeField] private Renderer[] hideWhileViewing = new Renderer[0];   // tabung + tripod teleskop
        [SerializeField] private Transform aimTarget;                             // bidikan awal: pulau melayang di kejauhan

        public static bool Active { get; private set; }
        public string PromptMessage => "[E] Lihat melalui teleskop";

        private Transform _camParent; private Vector3 _camLocalPos; private Quaternion _camLocalRot;
        private float _fov, _yaw, _pitch, _enterFrame, _volW;
        private Quaternion _tubeRest;

        private void Awake() { if (tube) _tubeRest = tube.localRotation; }

        public void Interact()
        {
            if (Active || playerCamera == null) return;
            Active = true; _enterFrame = Time.frameCount;
            player.inputLocked = true; PlayerInteraction.Locked = true;
            _camParent = playerCamera.transform.parent; _camLocalPos = playerCamera.transform.localPosition; _camLocalRot = playerCamera.transform.localRotation;
            _fov = playerCamera.fieldOfView;
            playerCamera.transform.SetParent(eyepiece, false);
            playerCamera.transform.localPosition = Vector3.zero; playerCamera.transform.localRotation = Quaternion.identity;
            _yaw = 0f; _pitch = 2f;
            if (aimTarget && tube)
            {
                // arah ke target dalam ruang lokal tabung (posisi diam) -> yaw / pitch awal
                var d = Quaternion.Inverse(tube.parent.rotation * _tubeRest) * (aimTarget.position - eyepiece.position);
                _yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -70f, 70f);
                _pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -35f, 30f);
            }
            SetHidden(true);
            Hud.Instance?.ShowScope(true);
            Hud.Instance?.Toast("Teleskop: gerakkan mouse untuk membidik, [E] / [Esc] keluar");
        }

        private void Exit()
        {
            Active = false;
            SetHidden(false);
            playerCamera.transform.SetParent(_camParent, false);
            playerCamera.transform.localPosition = _camLocalPos; playerCamera.transform.localRotation = _camLocalRot;
            playerCamera.fieldOfView = _fov;
            player.inputLocked = false; PlayerInteraction.Locked = false;
            Hud.Instance?.ShowScope(false);
        }

        private void Update()
        {
            _volW = Mathf.MoveTowards(_volW, Active ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (scopeVolume) scopeVolume.weight = _volW;
            if (!Active)
            {
                if (tube) tube.localRotation = Quaternion.Slerp(tube.localRotation, _tubeRest, Time.deltaTime * 2f);
                return;
            }
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, zoomFov, Time.deltaTime * 4f);
            _yaw = Mathf.Clamp(_yaw + Input.GetAxisRaw("Mouse X") * sensitivity, -70f, 70f);
            _pitch = Mathf.Clamp(_pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -35f, 30f);
            if (tube) tube.localRotation = _tubeRest * Quaternion.Euler(_pitch, _yaw, 0f);
            if (Time.frameCount > _enterFrame + 1 &&
                (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
            {
                if (Input.GetKeyDown(KeyCode.Escape)) GameManager.EscConsumedFrame = Time.frameCount;
                Exit();
            }
        }

        private void SetHidden(bool hidden)
        {
            foreach (var r in hideWhileViewing) if (r) r.enabled = !hidden;
        }

        public void Setup(Transform t, Transform eye, FirstPersonController p, Camera c, Volume v, Renderer[] hide, Transform target)
        { tube = t; eyepiece = eye; player = p; playerCamera = c; scopeVolume = v; hideWhileViewing = hide; aimTarget = target; }
    }
}
