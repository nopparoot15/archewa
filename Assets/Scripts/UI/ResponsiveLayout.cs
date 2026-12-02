using UnityEngine;
using UnityEngine.UI;

namespace MyArcade
{
	/// <summary>
	/// The UI in Main.unity was authored for a 1920x1080 canvas with everything pinned to the
	/// top-left corner. On any other aspect ratio the HUD and menus would float away from the
	/// screen edges. This re-anchors each element to the nearest screen edge (or the centre) at
	/// startup, keeping the 16:9 layout pixel-identical while letting other ratios adapt.
	/// </summary>
	public static class ResponsiveLayout
	{
		private static readonly Vector2 Reference = new Vector2(1920f, 1080f);

		public static void Apply(RectTransform canvasRect)
		{
			if (canvasRect == null)
			{
				return;
			}

			// Keep the whole 1920x1080 design visible on every aspect ratio.
			CanvasScaler scaler = canvasRect.GetComponent<CanvasScaler>();
			if (scaler != null)
			{
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = Reference;
				scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
			}

			foreach (Transform layer in canvasRect)
			{
				RectTransform layerRect = layer as RectTransform;
				if (layerRect == null || !IsFullStretch(layerRect))
				{
					continue;
				}
				foreach (Transform child in layerRect)
				{
					RectTransform rect = child as RectTransform;
					if (rect != null && IsTopLeftPinned(rect))
					{
						Anchor(rect);
					}
				}
			}
		}

		private static bool IsFullStretch(RectTransform rect)
		{
			return rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one;
		}

		private static bool IsTopLeftPinned(RectTransform rect)
		{
			Vector2 topLeft = new Vector2(0f, 1f);
			return rect.anchorMin == topLeft && rect.anchorMax == topLeft;
		}

		private static void Anchor(RectTransform rect)
		{
			Vector2 size = rect.sizeDelta;
			Vector2 pivot = rect.pivot;
			Vector2 pos = rect.anchoredPosition;

			// element box in reference space, origin top-left, y pointing down
			float left = pos.x - pivot.x * size.x;
			float top = -pos.y - (1f - pivot.y) * size.y;
			float boxLeft = left;
			float boxTop = top;
			float boxRight = left + size.x;
			float boxBottom = top + size.y;

			// a full-screen container (menu panel) is placed by where its children sit
			bool container = size.x >= Reference.x * 0.8f && size.y >= Reference.y * 0.8f && rect.childCount > 0;
			if (container && TryChildBounds(rect, left, top, out Vector4 bounds))
			{
				boxLeft = bounds.x;
				boxTop = bounds.y;
				boxRight = bounds.z;
				boxBottom = bounds.w;
			}

			float ax = Pick((boxLeft + boxRight) * 0.5f / Reference.x, 0f, 0.5f, 1f);
			bool tallBackdrop = !container && size.y >= Reference.y * 0.95f;
			float ay = tallBackdrop ? 0.5f : Pick((boxTop + boxBottom) * 0.5f / Reference.y, 1f, 0.5f, 0f);

			float pivotX = left + pivot.x * size.x;
			float pivotY = top + (1f - pivot.y) * size.y;
			float anchorX = ax * Reference.x;
			float anchorY = (1f - ay) * Reference.y;

			if (tallBackdrop)
			{
				// full-height side panel: stretch it vertically with the screen
				rect.anchorMin = new Vector2(ax, 0f);
				rect.anchorMax = new Vector2(ax, 1f);
				rect.sizeDelta = new Vector2(size.x, 0f);
				rect.anchoredPosition = new Vector2(pivotX - anchorX, 0f);
				return;
			}

			rect.anchorMin = new Vector2(ax, ay);
			rect.anchorMax = new Vector2(ax, ay);
			rect.anchoredPosition = new Vector2(pivotX - anchorX, anchorY - pivotY);
		}

		private static bool TryChildBounds(RectTransform parent, float parentLeft, float parentTop, out Vector4 bounds)
		{
			bounds = Vector4.zero;
			bool any = false;
			float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
			foreach (Transform t in parent)
			{
				RectTransform child = t as RectTransform;
				if (child == null || !IsTopLeftPinned(child))
				{
					continue;
				}
				float l = parentLeft + child.anchoredPosition.x - child.pivot.x * child.sizeDelta.x;
				float tp = parentTop - child.anchoredPosition.y - (1f - child.pivot.y) * child.sizeDelta.y;
				minX = Mathf.Min(minX, l);
				minY = Mathf.Min(minY, tp);
				maxX = Mathf.Max(maxX, l + child.sizeDelta.x);
				maxY = Mathf.Max(maxY, tp + child.sizeDelta.y);
				any = true;
			}
			if (any)
			{
				bounds = new Vector4(minX, minY, maxX, maxY);
			}
			return any;
		}

		// first third -> near, middle third -> mid, last third -> far
		private static float Pick(float normalized, float near, float mid, float far)
		{
			if (normalized < 1f / 3f)
			{
				return near;
			}
			return normalized > 2f / 3f ? far : mid;
		}
	}
}
