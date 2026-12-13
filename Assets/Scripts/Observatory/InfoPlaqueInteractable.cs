using UnityEngine;

namespace SkywardObservatory
{
    /// <summary>Interaction type 2: read an information plaque (opens a UI panel, closes with E / Esc).
    /// Also used for the Flora Nusantara labels: the small sign next to each plant and the plant itself.</summary>
    [RequireComponent(typeof(Collider))]
    public class InfoPlaqueInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string title = "Papan Info";
        [SerializeField, TextArea(4, 12)] private string body = "";
        [SerializeField] private Light focusLight;
        [SerializeField] private string prompt = "";   // kosong = "[E] Baca: <judul>"

        public string PromptMessage => string.IsNullOrEmpty(prompt) ? "[E] Baca: " + title : prompt;

        public void Interact()
        {
            if (Hud.Instance == null) return;
            if (focusLight) focusLight.intensity *= 1.6f;
            Hud.Instance.ShowInfo(title, body, () => { if (focusLight) focusLight.intensity /= 1.6f; });
        }

        public void Setup(string t, string b, Light l) { title = t; body = b; focusLight = l; }
        public void SetupWithPrompt(string t, string b, string p) { title = t; body = b; prompt = p; }
    }
}
