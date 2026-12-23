using UnityEngine;
using UnityEngine.EventSystems;

namespace USR
{
    /// <summary>Animasi tombol membesar saat disorot/ditekan.</summary>
    public class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private float target = 1f;
        public void OnPointerEnter(PointerEventData e) { target = 1.06f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        public void OnPointerDown(PointerEventData e) { target = 0.95f; }
        public void OnPointerUp(PointerEventData e) { target = 1f; }

        private void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, 14f * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Panel meluncur masuk dari offset tertentu setiap kali diaktifkan.</summary>
    public class UISlideIn : MonoBehaviour
    {
        public Vector2 offset = new Vector2(-600f, 0f);
        public float duration = 0.4f;
        private RectTransform rect;
        private Vector2 home;
        private float time;

        private void Awake()
        {
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
        }

        private void OnEnable() { time = 0f; Apply(0f); }

        private void Update()
        {
            if (time >= duration) return;
            time += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(time / duration));
        }

        private void Apply(float t)
        {
            if (rect == null) return;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            rect.anchoredPosition = home + offset * (1f - eased);
        }
    }
}
