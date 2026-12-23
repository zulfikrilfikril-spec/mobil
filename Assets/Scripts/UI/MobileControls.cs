using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Tombol yang aktif selama ditahan (mendukung multi-touch).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action<bool> Changed;
        public void OnPointerDown(PointerEventData e) { if (Changed != null) Changed(true); }
        public void OnPointerUp(PointerEventData e) { if (Changed != null) Changed(false); }
        private void OnDisable() { if (Changed != null) Changed(false); }
    }

    /// <summary>Setir virtual yang diputar dengan jari.</summary>
    public class SteeringWheelUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float MaxAngle = 110f;
        private float angle, lastPointerAngle;
        private bool held;

        private float PointerAngle(PointerEventData e)
        {
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)transform).TransformPoint(((RectTransform)transform).rect.center));
            Vector2 d = e.position - center;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        public void OnPointerDown(PointerEventData e) { held = true; lastPointerAngle = PointerAngle(e); }

        public void OnDrag(PointerEventData e)
        {
            float a = PointerAngle(e);
            angle = Mathf.Clamp(angle + Mathf.DeltaAngle(lastPointerAngle, a), -MaxAngle, MaxAngle);
            lastPointerAngle = a;
        }

        public void OnPointerUp(PointerEventData e) { held = false; }

        private void Update()
        {
            if (!held) angle = Mathf.MoveTowards(angle, 0f, 300f * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            TouchInput.Wheel = -angle / MaxAngle;
        }
    }

    public static class MobileControls
    {
        public static void Create(Transform canvas)
        {
            ControlScheme scheme = SaveSystem.Data.settings.controlScheme;
            Vector2 left = Vector2.zero, right = new Vector2(1f, 0f);

            if (scheme == ControlScheme.Buttons)
            {
                Hold(canvas, "<", left, new Vector2(50f, 50f), 190f, v => TouchInput.Left = v);
                Hold(canvas, ">", left, new Vector2(270f, 50f), 190f, v => TouchInput.Right = v);
            }
            else if (scheme == ControlScheme.SteeringWheel)
            {
                Image wheel = UIFactory.Image(canvas, left, new Vector2(60f, 50f), new Vector2(330f, 330f), new Color(1f, 1f, 1f, 0.35f));
                wheel.sprite = UIFactory.Circle();
                wheel.raycastTarget = true;
                RectTransform r = wheel.rectTransform;
                r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2(225f, 215f);
                Vector2 c = new Vector2(0.5f, 0.5f);
                Image inner = UIFactory.Image(r, c, Vector2.zero, new Vector2(250f, 250f), new Color(0.03f, 0.04f, 0.07f, 0.8f));
                inner.sprite = UIFactory.Circle();
                UIFactory.Image(r, c, Vector2.zero, new Vector2(260f, 36f), new Color(1f, 1f, 1f, 0.5f));
                UIFactory.Image(r, c, new Vector2(0f, 135f), new Vector2(26f, 56f), UIFactory.Accent);
                wheel.gameObject.AddComponent<SteeringWheelUI>();
            }

            Hold(canvas, "GAS", right, new Vector2(-50f, 50f), 210f, v => TouchInput.Gas = v);
            Hold(canvas, "REM", right, new Vector2(-290f, 50f), 180f, v => TouchInput.Brake = v);
            Hold(canvas, "NITRO", right, new Vector2(-60f, 290f), 160f, v => TouchInput.Nitro = v);
            Hold(canvas, "DRIFT", right, new Vector2(-250f, 260f), 150f, v => TouchInput.Handbrake = v);
        }

        private static void Hold(Transform parent, string label, Vector2 anchor, Vector2 pos, float size, System.Action<bool> set)
        {
            Button b = UIFactory.Button(parent, label, anchor, pos, new Vector2(size, size), null, new Color(1f, 1f, 1f, 0.22f), 38f);
            b.GetComponent<Image>().sprite = UIFactory.Circle();
            b.gameObject.AddComponent<HoldButton>().Changed = set;
        }
    }
}
