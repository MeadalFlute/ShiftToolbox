#if MONO
using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftToolbox
{
    internal static class NativeWindowGestures
    {
        private sealed class PinnedWindow
        {
            internal PixelWindow Window;
            internal GameObject Panel;
            internal TextMeshProUGUI Title;
            internal TextOverflowModes Overflow;
            internal TextMeshProUGUI Badge;
            internal Transform Home;
            internal int HomeIndex;
            internal bool TitleReserved;
            internal Vector2 RawTitleSize, RawTitlePosition, TitleSize, TitlePosition;
            internal TMP_FontAsset BadgeFont;
            internal Material BadgeMaterial;
            internal FontStyles BadgeStyle;
            internal float BadgeSize;
            internal string BadgeText;
            internal Rect BadgeTitleRect;
            internal Vector3 BadgeScale;
            internal RectTransform Rect => Window != null ? Window.rectTransform : Panel != null ? Panel.transform as RectTransform : null;
            internal bool Visible => Window != null ? Window.IsVisible() : Panel != null && Panel.activeInHierarchy;
        }
        // UI-only state: never add callbacks, tags or decorated titles to the captured game graph.
        private static readonly List<PinnedWindow> Pinned = new();
        private static readonly List<PinControl> Controls = new();
        private static readonly List<RectTransform> KeptPinRoots = new();
        private static string _error;
        private static bool _pinPressAllowed;
        private static int _pinPointerId;
        private static PixelWindow _pendingSnap;
        private static Vector2 _pendingSnapSize;
        private static RectTransform _pinRoot;
        private static GameObject _tabletPinPress;
        private static Vector2 _tabletPinPosition;
        internal static bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        private static bool Available => !ToolboxIntegration.Busy;
        private static bool InputAvailable => Application.isFocused && Available && !ToolboxPanel.SuppressHotkeys && !ToolboxIntegration.PeerCapturing;
        private static bool PinBusy => WindowGestureRules.PinInteractionBusy(Input.GetMouseButton(0),
            ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem,
            ItemMultiSelectHandler.current != null && ItemMultiSelectHandler.current.IsGroupDragging,
            UIDragHandler.isDraggingAnyUI);

        internal static void PointerPressed(PointerEventData pointer) => Guard(() =>
        {
            if (pointer == null) return;
            if (pointer.button == PointerEventData.InputButton.Left) _pinPressAllowed = false;
            if (pointer.button != PointerEventData.InputButton.Middle) return;
            _pinPointerId = pointer.pointerId;
            _pinPressAllowed = InputAvailable && Shift && !PinBusy && !pointer.dragging;
        });

        internal static bool ConsumePinClick(PointerEventData pointer)
        {
            try
            {
                if (pointer == null || pointer.button != PointerEventData.InputButton.Middle) return false;
                bool allowed = _pinPressAllowed && _pinPointerId == pointer.pointerId;
                _pinPressAllowed = false;
                return allowed && InputAvailable
                    && WindowGestureRules.PinClick(Shift, true, pointer.clickCount, PinBusy || pointer.dragging, true);
            }
            catch (Exception e) { _pinPressAllowed = false; Report(e); return false; }
        }

        internal static void Opened(PixelWindow window, bool added)
        {
            Front(window);
        }

        internal static void Clicked(TreeNodeRender node, PointerEventData pointer) => Guard(() =>
        {
            if (!InputAvailable || Plugin.CfgWindowPin?.Value != true || pointer == null) return;
            var window = node?.FindParentWindow();
            if (window == null || !window.canMove || !window.IsVisible()) return;
            // Only native title/background surfaces, never item, control or resize nodes.
            bool surface = node.parent == window.handler && node.element == null
                && (node.text != null || node.eventHandler?.mouseBeginDragFunc?.Count > 0)
                && WindowTitleHit(window, pointer);
            if (!surface) return;
            if (!WindowGestureRules.PinClick(Shift, pointer.button == PointerEventData.InputButton.Middle,
                pointer.clickCount, PinBusy || pointer.dragging, true)) return;
            Toggle(window);
        });

        private static bool WindowTitleHit(PixelWindow window, PointerEventData pointer)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(window.rectTransform, pointer.position,
                pointer.pressEventCamera, out var point)
                && WindowGestureRules.TitleHit(point.x, point.y, window.widthPixels,
                    window.titleHeight + window.yPadding + 2);
        }

        private static void Toggle(PixelWindow window)
        {
            var entry = Find(window);
            entry ??= new PinnedWindow { Window = window };
            if (!WindowGestureRules.TogglePin(Pinned, entry)) { Restore(entry); Raise(window); return; }
            Decorate(entry);
            Raise(window);
        }

        internal static void Front(PixelWindow window) => Guard(() => Raise(window));

        private static void Raise(PixelWindow focused)
        {
            if (!Available || Plugin.CfgWindowPin?.Value != true || focused?.rectTransform == null) return;
            Raise(focused.rectTransform);
        }

        private static void Raise(RectTransform focused)
        {
            if (!Available || Plugin.CfgWindowPin?.Value != true || focused == null) return;
            if (Pinned.Count == 0) return;
            if (UIFamilyLayer.RaisedCanvas == null) UIFamilyLayer.BringWindowsToFront(null);
            var canvas = UIFamilyLayer.RaisedCanvas;
            if (canvas == null) return;
            UIFamilyLayer.SyncScale();
            if (_pinRoot != null)
            {
                for (int i = 0; i < _pinRoot.childCount; i++)
                    if (!Pinned.Exists(p => p.Rect == _pinRoot.GetChild(i)))
                    {
                        KeepPinRoot();
                        break;
                    }
            }
            if (_pinRoot == null)
            {
                _pinRoot = (RectTransform)new GameObject("shift.toolbox.pinned-windows", typeof(RectTransform)).transform;
                _pinRoot.SetParent(canvas.transform, false);
                _pinRoot.anchorMin = Vector2.zero; _pinRoot.anchorMax = Vector2.one;
                _pinRoot.offsetMin = Vector2.zero; _pinRoot.offsetMax = Vector2.zero;
                _pinRoot.pivot = new Vector2(0, 1);
            }
            if (_pinRoot.GetSiblingIndex() != _pinRoot.parent.childCount - 1) _pinRoot.SetAsLastSibling();
            int index = 0;
            foreach (var entry in Pinned)
            {
                var rect = entry.Rect;
                if (!entry.Visible || rect == null) continue;
                // Release native adoption before temporary UI-only parenting, so native
                // family focus changes cannot discard a pinned window's home record.
                if (rect.parent != _pinRoot)
                {
                    var position = rect.position;
                    if (entry.Window != null) UIFamilyLayer.ReleaseWindow(entry.Window);
                    // A prior native adoption may release straight back into the pin root.
                    // Never record a mod-owned parent as the window's home.
                    if (rect.parent != null && !IsPinLayer(rect.parent))
                    {
                        entry.Home = rect.parent;
                        entry.HomeIndex = rect.GetSiblingIndex();
                    }
                    if (rect.parent != _pinRoot) Reparent(entry, _pinRoot);
                    rect.position = position;
                }
                if (rect.GetSiblingIndex() != index) rect.SetSiblingIndex(index);
                index++;
            }
        }

        internal static void Validated(PixelWindow window) => Guard(() =>
        {
            var entry = Find(window);
            if (entry != null) Decorate(entry);
            var control = Controls.Find(p => ReferenceEquals(p.Window, window));
            control?.Refresh();
        });

        private static PinnedWindow Find(PixelWindow window) => Pinned.Find(p => ReferenceEquals(p.Window, window));

        internal static bool OwnsParent(RectTransform rect)
            => rect != null && _pinRoot != null && rect.parent == _pinRoot;

        private static void Reparent(PinnedWindow entry, Transform parent)
        {
            entry.Rect.SetParent(parent, true);
            if (entry.Panel != null) TabletDragCanvas.Refresh(entry.Panel);
        }

        private static void Decorate(PinnedWindow entry)
        {
            if (entry.Panel != null) { DecorateTablet(entry); return; }
            var window = entry.Window;
            if (!window.hasTitle || window.rectTransform == null) return;
            if (entry.Title == null)
            {
                for (int i = 0; i < window.rectTransform.childCount; i++)
                {
                    var title = window.rectTransform.GetChild(i).GetComponent<TextMeshProUGUI>();
                    if (title == null) continue;
                    entry.Title = title;
                    entry.Overflow = title.overflowMode;
                    break;
                }
            }
            if (entry.Title == null) return;
            string color = ColorUtility.ToHtmlStringRGB(RenderHandler.GetColorFromPalette(RenderHandler.ColorPalette.DarkOrange));
            string text = "<color=#" + color + ">" + WindowGestureRules.PinLabel(InspectionLocale.Code)
                + "</color> " + (window.titleString ?? "");
            if (entry.Title.text != text) entry.Title.text = text;
            entry.Title.overflowMode = TextOverflowModes.Ellipsis;
            var titleRect = entry.Title.rectTransform;
            var size = titleRect.sizeDelta;
            if (!entry.TitleReserved || size != entry.TitleSize) entry.RawTitleSize = size;
            entry.RawTitlePosition = entry.TitlePosition = titleRect.anchoredPosition;
            float available = Math.Max(0, window.widthPixels - 36);
            size.x = Math.Min(available, Math.Max(size.x, entry.Title.GetPreferredValues(text).x));
            titleRect.sizeDelta = entry.TitleSize = size;
            entry.TitleReserved = true;
        }

        internal static void Closed(PixelWindow window) => Guard(() =>
        {
            for (int i = Controls.Count - 1; i >= 0; i--)
                if (ReferenceEquals(Controls[i].Window, window)) { Controls[i].Remove(); Controls.RemoveAt(i); }
            var entry = Find(window);
            if (entry == null) return;
            Pinned.Remove(entry);
            Restore(entry);
        });

        private static void Restore(PinnedWindow entry)
        {
            if (entry.Window != null) UIFamilyLayer.ReleaseWindow(entry.Window);
            var rect = entry.Rect;
            if (OwnsParent(rect))
            {
                var home = entry.Home;
                bool original = home != null && !IsPinLayer(home);
                if (!original && entry.Window != null)
                    home = LetterboxManager.DockRoot != null ? LetterboxManager.DockRoot : RenderHandler.current?.windowUICanvas?.transform;
                if (home != null && !IsPinLayer(home))
                {
                    Reparent(entry, home);
                    if (original) rect.SetSiblingIndex(entry.HomeIndex);
                }
            }
            if (entry.TitleReserved && entry.Title != null)
            {
                var title = entry.Title.rectTransform;
                if (title.sizeDelta == entry.TitleSize) title.sizeDelta = entry.RawTitleSize;
                if (title.anchoredPosition == entry.TitlePosition) title.anchoredPosition = entry.RawTitlePosition;
                entry.TitleReserved = false;
            }
            if (entry.Badge != null)
            {
                entry.Badge.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(entry.Badge.gameObject);
                entry.Badge = null;
            }
            // Tablet names belong to the game and faction mods, never rewrite them.
            if (entry.Panel != null) return;
            if (entry.Title != null)
            {
                entry.Title.overflowMode = entry.Overflow;
                if (entry.Window != null) entry.Title.text = entry.Window.titleString ?? "";
            }
        }

        private static void DecorateTablet(PinnedWindow entry)
        {
            if (entry.Title == null) return;
            var title = entry.Title.rectTransform;
            string text = WindowGestureRules.PinLabel(InspectionLocale.Code);
            if (entry.Badge != null && entry.TitleReserved && title.sizeDelta == entry.TitleSize
                && title.anchoredPosition == entry.TitlePosition && title.rect == entry.BadgeTitleRect
                && title.localScale == entry.BadgeScale && entry.BadgeFont == entry.Title.font
                && entry.BadgeMaterial == entry.Title.fontSharedMaterial && entry.BadgeSize == entry.Title.fontSize
                && entry.BadgeStyle == entry.Title.fontStyle && entry.BadgeText == text) return;
            if (entry.Badge == null)
            {
                var root = new GameObject("shift.toolbox.tablet-pin", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
                root.transform.SetParent(entry.Title.transform.parent, false);
                root.GetComponent<LayoutElement>().ignoreLayout = true;
                entry.Badge = root.GetComponent<TextMeshProUGUI>();
                entry.Badge.raycastTarget = false;
                entry.Badge.enableWordWrapping = false;
                entry.Badge.alignment = TextAlignmentOptions.MidlineLeft;
            }
            var badge = entry.Badge;
            badge.font = entry.Title.font;
            badge.fontSharedMaterial = entry.Title.fontSharedMaterial;
            badge.fontSize = entry.Title.fontSize;
            badge.fontStyle = entry.Title.fontStyle;
            badge.alignment = TextAlignmentOptions.MidlineLeft;
            badge.enableWordWrapping = false;
            badge.overflowMode = TextOverflowModes.Ellipsis;
            badge.color = RenderHandler.GetColorFromPalette(RenderHandler.ColorPalette.DarkOrange);
            if (badge.text != text) badge.text = text;
            var rect = badge.rectTransform;
            if (!entry.TitleReserved || title.sizeDelta != entry.TitleSize)
                entry.RawTitleSize = title.sizeDelta;
            if (!entry.TitleReserved || title.anchoredPosition != entry.TitlePosition)
                entry.RawTitlePosition = title.anchoredPosition;
            title.sizeDelta = entry.RawTitleSize;
            title.anchoredPosition = entry.RawTitlePosition;
            float width = Math.Min(title.rect.width * .45f, badge.GetPreferredValues(text).x + 4);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0, .5f);
            rect.localScale = title.localScale;
            rect.sizeDelta = new Vector2(width, title.rect.height);
            rect.position = title.TransformPoint(new Vector3(title.rect.xMin, title.rect.center.y, 0));
            entry.TitleSize = entry.RawTitleSize - new Vector2(width, 0);
            entry.TitlePosition = entry.RawTitlePosition + new Vector2(width * (1 - title.pivot.x) * title.localScale.x, 0);
            title.sizeDelta = entry.TitleSize;
            title.anchoredPosition = entry.TitlePosition;
            entry.TitleReserved = true;
            entry.BadgeFont = entry.Title.font; entry.BadgeMaterial = entry.Title.fontSharedMaterial;
            entry.BadgeSize = entry.Title.fontSize; entry.BadgeStyle = entry.Title.fontStyle; entry.BadgeText = text;
            entry.BadgeTitleRect = title.rect; entry.BadgeScale = title.localScale;
        }

        private static void TickTabletPin()
        {
            var panel = NegociationUIManager.Instance?.uiObject;
            if (!InputAvailable || !Shift || PinBusy || Plugin.CfgWindowPin?.Value != true
                || panel == null || !panel.activeInHierarchy)
            {
                _tabletPinPress = null;
                return;
            }
            bool down = Input.GetMouseButtonDown(2);
            bool up = Input.GetMouseButtonUp(2);
            if (!down && _tabletPinPress == null) return;
            var system = EventSystem.current;
            if (system == null)
            {
                _tabletPinPress = null;
                return;
            }
            Vector2 point = Input.mousePosition;
            if (down)
            {
                _tabletPinPress = TabletAt(panel, system, point) ? panel : null;
                _tabletPinPosition = point;
            }
            if (_tabletPinPress != panel
                || !WindowGestureRules.TabletPinWithinDragThreshold((point - _tabletPinPosition).sqrMagnitude, system.pixelDragThreshold))
            {
                _tabletPinPress = null;
                return;
            }
            if (!up) return;
            _tabletPinPress = null;
            if (!TabletAt(panel, system, point)) return;
            var title = panel.GetComponent<NegotiationTabletFrame>()?.clientName;
            if (title != null) ToggleTablet(panel, title);
        }

        private static bool TabletAt(GameObject panel, EventSystem system, Vector2 point)
        {
            // The top raycast target must belong to the tablet, even over its
            // individual controls. Keep Unity's original pointer routing intact.
            var pointer = new PointerEventData(system) { position = point, button = PointerEventData.InputButton.Middle };
            var hits = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
            system.RaycastAll(pointer, hits);
            if (hits.Count == 0) return false;
            var hit = hits[0].gameObject;
            return hit != null && (hit == panel || hit.transform.IsChildOf(panel.transform));
        }

        private static void ToggleTablet(GameObject panel, TextMeshProUGUI title)
        {
            var entry = Pinned.Find(p => p.Panel == panel);
            entry ??= new PinnedWindow { Panel = panel, Title = title, Overflow = title.overflowMode };
            if (WindowGestureRules.TogglePin(Pinned, entry)) DecorateTablet(entry);
            else Restore(entry);
            Raise(entry.Rect);
        }

        internal static void TabletFocused(UIDragHandler drag) => Guard(() =>
        {
            if (drag != null) Raise(drag.transform as RectTransform);
        });

        internal static void Tick() => Guard(() =>
        {
            PruneKeptPinRoots();
            TickTabletPin();
            UpdateControls();
            if (_pinPressAllowed && (!Available || PinBusy || !Shift || ToolboxPanel.SuppressHotkeys))
                _pinPressAllowed = false;
            for (int i = Pinned.Count - 1; i >= 0; i--)
            {
                var entry = Pinned[i];
                if (Plugin.CfgWindowPin?.Value == true && entry.Rect != null && entry.Visible)
                {
                    if (entry.Panel != null) DecorateTablet(entry);
                    continue;
                }
                Pinned.RemoveAt(i);
                Restore(entry);
            }
            if (Pinned.Count == 0) ReleasePinRoot();
        });

        internal static void Drag(TreeNodeRender node, Vector3 before, Vector2 size, PointerEventData pointer)
        {
            Guard(() =>
            {
                if (!InputAvailable || !SnapRequested(Shift)
                    || pointer?.button != PointerEventData.InputButton.Left) return;
                var window = node?.FindParentWindow();
                var rect = window?.rectTransform;
                if (rect == null || !window.canMove || !window.IsVisible() || rect.position == before
                    || new Vector2(window.widthPixels, window.heightPixels) != size || !(rect.parent is RectTransform parent)
                    || WindowsHandler.current == null) return;
                // Finish snapping after native and third-party drag callbacks update geometry.
                _pendingSnap = window;
                _pendingSnapSize = size;
            });
        }

        internal static bool SnapRequested(bool shift) => WindowGestureRules.SnapEnabled(Plugin.CfgWindowSnap?.Value == true,
            Plugin.CfgWindowSnapRequiresShift?.Value == true, shift);

        internal static void LateTick() => Guard(() =>
        {
            // Native focus callbacks can change parents later in Update.
            if (Pinned.Count > 0) Raise(Pinned[Pinned.Count - 1].Rect);
            var window = _pendingSnap;
            _pendingSnap = null;
            var rect = window?.rectTransform;
            if (!InputAvailable || !SnapRequested(Shift) || rect == null || !window.IsVisible()
                || new Vector2(window.widthPixels, window.heightPixels) != _pendingSnapSize || !(rect.parent is RectTransform parent)
                || WindowsHandler.current == null) return;
            Snap(rect, parent, window);
        });

        private static void Snap(RectTransform rect, RectTransform parent, PixelWindow window)
        {
            // PixelWindow roots may have zero size. Clamp in the actual canvas viewport.
            var canvas = rect.GetComponentInParent<Canvas>();
            var area = canvas != null ? canvas.rootCanvas.transform as RectTransform : parent;
            if (area == null || area.rect.width <= 0 || area.rect.height <= 0) return;
            var others = new List<PanelBounds>();
            foreach (var other in WindowsHandler.current.visibleWindows)
                if (other != window && other.canMove && other.IsVisible() && other.rectTransform != null
                    && (other.rectTransform.parent == parent || Find(window) != null || Find(other) != null))
                    others.Add(WindowBounds(other, area));
            var current = WindowBounds(window, area);
            var root = canvas?.rootCanvas;
            var camera = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            PanelBounds? screen = null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, new Vector2(0, Screen.height),
                    camera, out var topLeft)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, new Vector2(Screen.width, 0),
                    camera, out var bottomRight) && bottomRight.x > topLeft.x && topLeft.y > bottomRight.y)
                screen = new PanelBounds(topLeft.x - area.rect.xMin, area.rect.yMax - topLeft.y,
                    bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
            var next = WindowSnap.Align(current, others, area.rect.width, area.rect.height, screen: screen);
            rect.position += area.TransformVector(new Vector3(next.X - current.X, current.Y - next.Y, 0));
        }

        private static PanelBounds WindowBounds(PixelWindow window, RectTransform area)
        {
            // PixelWindow lays out its children, not the root RectTransform's rectangle.
            var rect = window.rectTransform;
            var topLeft = area.InverseTransformPoint(rect.TransformPoint(Vector3.zero));
            var bottomRight = area.InverseTransformPoint(rect.TransformPoint(new Vector3(window.widthPixels, -window.heightPixels, 0)));
            return new PanelBounds(topLeft.x - area.rect.xMin, area.rect.yMax - topLeft.y,
                bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
        }

        internal static void Disable()
        {
            CancelInput();
            foreach (var control in Controls) control.Remove();
            Controls.Clear();
            PinButtonArt.Clear();
            while (Pinned.Count > 0)
            {
                var entry = Pinned[Pinned.Count - 1];
                Pinned.RemoveAt(Pinned.Count - 1);
                Guard(() => Restore(entry));
            }
            ReleasePinRoot();
            PruneKeptPinRoots();
        }

        internal static void CancelInput()
        {
            _pendingSnap = null;
            _pinPressAllowed = false;
            _pinPointerId = 0;
            _tabletPinPress = null;
        }

        private static void ReleasePinRoot()
        {
            // A native window that could not be restored must survive cleanup.
            if (_pinRoot == null) return;
            if (_pinRoot.childCount != 0) { KeepPinRoot(); return; }
            UnityEngine.Object.Destroy(_pinRoot.gameObject);
            _pinRoot = null;
        }

        private static void KeepPinRoot()
        {
            var names = new List<string>();
            for (int i = 0; i < _pinRoot.childCount; i++) names.Add(_pinRoot.GetChild(i).name);
            EventLog.Write("[WindowGestures] pin root kept: " + string.Join(", ", names));
            KeptPinRoots.Add(_pinRoot);
            _pinRoot = null;
        }

        private static bool IsPinLayer(Transform parent)
        {
            bool Within(Transform root) => root != null && (parent == root || parent.IsChildOf(root));
            if (Within(_pinRoot)) return true;
            foreach (var root in KeptPinRoots)
                if (Within(root)) return true;
            return false;
        }

        private static void PruneKeptPinRoots()
        {
            for (int i = KeptPinRoots.Count - 1; i >= 0; i--)
            {
                var root = KeptPinRoots[i];
                if (root != null && root.childCount != 0) continue;
                if (root != null) UnityEngine.Object.Destroy(root.gameObject);
                KeptPinRoots.RemoveAt(i);
            }
        }

        private static void UpdateControls()
        {
            bool enabled = Available && Plugin.CfgWindowPin?.Value == true && Plugin.CfgWindowPinButton?.Value == true;
            for (int i = Controls.Count - 1; i >= 0; i--)
            {
                var control = Controls[i];
                if (enabled && control.Visible) { control.Refresh(); continue; }
                control.Remove(); Controls.RemoveAt(i);
            }
            if (!enabled) return;
            if (WindowsHandler.current != null)
                foreach (var window in WindowsHandler.current.visibleWindows)
                    if (window.canMove && window.hasTitle && window.IsVisible() && window.rectTransform != null
                        && !Controls.Exists(c => ReferenceEquals(c.Window, window)))
                    {
                        TextMeshProUGUI title = null;
                        for (int i = 0; i < window.rectTransform.childCount && title == null; i++)
                            title = window.rectTransform.GetChild(i).GetComponent<TextMeshProUGUI>();
                        if (title != null) Controls.Add(new PinControl(window, null, title));
                    }
            var panel = NegociationUIManager.Instance?.uiObject;
            var frame = panel != null && panel.activeInHierarchy ? panel.GetComponent<NegotiationTabletFrame>() : null;
            if (frame?.clientName != null && !Controls.Exists(c => c.Panel == panel))
                Controls.Add(new PinControl(null, panel, frame.clientName));
        }

        private sealed class PinControl
        {
            internal readonly PixelWindow Window;
            internal readonly GameObject Panel;
            private readonly TextMeshProUGUI _title;
            private readonly GameObject _root;
            private readonly Button _button;
            private readonly Image _image;
            private RectTransform _close;
            private Vector2 _rawSize, _size;
            internal bool Visible => _root != null && _title != null && (Window != null
                ? Window.handler != null && Window.IsVisible() : Panel != null && Panel.activeInHierarchy);
            internal PinControl(PixelWindow window, GameObject panel, TextMeshProUGUI title)
            {
                Window = window; Panel = panel; _title = title;
                _root = new GameObject("shift.toolbox.pin", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                _root.transform.SetParent(title.transform.parent, false);
                _root.GetComponent<LayoutElement>().ignoreLayout = true;
                _image = _root.GetComponent<Image>();
                _image.color = Color.white;
                _button = _root.GetComponent<Button>(); _button.targetGraphic = _image;
                _button.transition = Selectable.Transition.SpriteSwap;
                _button.navigation = new Navigation { mode = Navigation.Mode.None };
                _button.onClick.AddListener(() => Guard(() =>
                {
                    if (!InputAvailable || PinBusy || !Visible || Plugin.CfgWindowPin?.Value != true) return;
                    if (Window != null) Toggle(Window); else ToggleTablet(Panel, _title);
                    Refresh();
                }));
                _root.AddComponent<PinButtonTooltip>();
                _rawSize = _size = title.rectTransform.sizeDelta;
                Refresh();
            }

            private void FindClose()
            {
                if (_close != null) return;
                if (Panel != null)
                {
                    var frame = Panel.GetComponent<NegotiationTabletFrame>();
                    _close = frame?.closeButton != null ? frame.closeButton.transform as RectTransform : null;
                    if (_close != null) _root.transform.SetParent(_close.parent, false);
                    return;
                }
                // Public UI components only: never reflect into PixelWindow's private close node.
                var parent = _root.transform.parent;
                for (int i = 0; i < parent.childCount; i++)
                {
                    var node = parent.GetChild(i).GetComponent<TreeNodeRender>();
                    var image = node != null ? node.image : null;
                    if (image?.sprite != null && image.sprite.name.StartsWith("border_top_button_x", StringComparison.Ordinal))
                    { _close = node.rectTransform; return; }
                }
            }

            internal void Refresh()
            {
                if (!Visible) return;
                var title = _title.rectTransform;
                if (title.sizeDelta != _size) _rawSize = title.sizeDelta;
                var rect = (RectTransform)_root.transform;
                FindClose();
                if (_close != null)
                {
                    _root.SetActive(true);
                    rect.anchorMin = _close.anchorMin; rect.anchorMax = _close.anchorMax;
                    rect.pivot = _close.pivot;
                    rect.localScale = _close.localScale;
                    rect.localRotation = _close.localRotation;
                    rect.sizeDelta = _close.sizeDelta;
                    rect.anchoredPosition = _close.anchoredPosition + new Vector2(
                        WindowGestureRules.PinButtonOffset(_close.rect.width, _close.localScale.x), 0);
                    // Preserve third-party header buttons: place before the existing control group.
                    AvoidHeaderControls(rect);
                    if (Panel != null) { RefreshArt(); return; }
                    var pinLeft = title.InverseTransformPoint(rect.TransformPoint(new Vector3(rect.rect.xMin, 0, 0))).x;
                    float rawWidth = title.rect.width + _rawSize.x - title.sizeDelta.x;
                    float available = title.pivot.x < .999f ? (pinLeft - 2) / (1 - title.pivot.x) : pinLeft >= 2 ? rawWidth : 0;
                    float width = Math.Max(0, Math.Min(rawWidth, available));
                    _size = new Vector2(_rawSize.x + width - rawWidth, _rawSize.y);
                    title.sizeDelta = _size;
                }
                else
                {
                    // Do not guess tablet geometry if its native close control is unavailable.
                    if (Panel != null) { _root.SetActive(false); return; }
                    rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Lerp(title.anchorMin.x, title.anchorMax.x, title.pivot.x),
                        Mathf.Lerp(title.anchorMin.y, title.anchorMax.y, title.pivot.y));
                    rect.pivot = new Vector2(1, .5f);
                    rect.sizeDelta = new Vector2(14, 14);
                    rect.anchoredPosition = title.anchoredPosition + new Vector2(-title.pivot.x * title.rect.width - 4,
                        (.5f - title.pivot.y) * title.rect.height);
                }
                RefreshArt();
            }

            private void RefreshArt()
            {
                bool pinned = Window != null ? Find(Window) != null : Pinned.Exists(p => p.Panel == Panel);
                var normal = PinButtonArt.Get(pinned);
                if (_image.sprite != normal)
                {
                    _image.sprite = normal;
                    _button.spriteState = new SpriteState { highlightedSprite = PinButtonArt.Get(pinned, 1),
                        pressedSprite = PinButtonArt.Get(pinned, 2), selectedSprite = PinButtonArt.Get(pinned, 1) };
                }
                _root.transform.SetAsLastSibling();
            }

            private void AvoidHeaderControls(RectTransform rect)
            {
                var parent = (RectTransform)rect.parent;
                // At most one move per sibling per pass; repeat for arbitrarily ordered header controls.
                for (int pass = 0; pass < parent.childCount; pass++)
                {
                    bool moved = false;
                    var own = NativeUi.Bounds(rect, parent);
                    for (int i = 0; i < parent.childCount; i++)
                    {
                        var child = parent.GetChild(i) as RectTransform;
                        if (child == null || child == rect || child == _close || !child.gameObject.activeInHierarchy) continue;
                        var node = child.GetComponent<TreeNodeRender>();
                        if (child.GetComponent<Button>() == null && !(node?.eventHandler?.mouseClickFunc?.Count > 0)) continue;
                        var other = NativeUi.Bounds(child, parent);
                        if (own.X < other.X + other.Width && own.X + own.Width > other.X
                            && own.Y < other.Y + other.Height && own.Y + own.Height > other.Y)
                        {
                            rect.anchoredPosition += new Vector2(other.X - own.X - own.Width - 2, 0);
                            moved = true; break;
                        }
                    }
                    if (!moved) break;
                }
            }

            internal void Remove()
            {
                if (Window != null && _title != null)
                {
                    if (_title.rectTransform.sizeDelta == _size) _title.rectTransform.sizeDelta = _rawSize;
                }
                if (_root != null) { _root.SetActive(false); UnityEngine.Object.Destroy(_root); }
            }
        }

        private static void Guard(Action action) { try { action(); } catch (Exception e) { Report(e); } }
        private static void Report(Exception e)
        {
            string error = e.GetType().Name + ": " + e.Message;
            if (_error != error) EventLog.Write("[WindowGestures] " + e);
            _error = error;
        }
    }

    // The native drag handler caches the canvas in Awake and on its own docking path.
    internal static class TabletDragCanvas
    {
        private static readonly System.Reflection.FieldInfo NativeCanvas = AccessTools.Field(typeof(UIDragHandler), "canvas");

        internal static void Refresh(GameObject panel)
        {
            if (NativeCanvas == null) return;
            foreach (var drag in panel.GetComponentsInChildren<UIDragHandler>(true))
            {
                var canvas = drag.GetComponentInParent<Canvas>(true);
                if (canvas != null) NativeCanvas.SetValue(drag, canvas);
            }
        }
    }

    [HarmonyPatch(typeof(UIFamilyLayer), "Adopt")]
    internal static class NativePinnedAdoptionPatch
    {
        [HarmonyPrefix] private static bool Prefix(RectTransform windowRect) => !NativeWindowGestures.OwnsParent(windowRect);
    }

    internal sealed class PinButtonTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private bool _hovered;
        private string _text;
        private RichText _content;
        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; Show(); }
        public void OnPointerExit(PointerEventData eventData) => Clear();
        private void Update() { if (_hovered) Show(); }
        private void OnDisable() => Clear();
        private void Show()
        {
            if (OverlayHandler.current == null) return;
            string text = InspectionLocale.Text("置顶 / 取消置顶", "Pin / unpin window");
            if (_content == null || _text != text)
            {
                _text = text;
                _content = new RichTextBuilder().Add(text).Build();
            }
            // Native compact item-tooltip renderer, not the fixed-height CustomUI prefab.
            OverlayHandler.current.ShowTooltip(Input.mousePosition, new Vector2(16, 0), _content);
        }
        private void Clear()
        {
            if (_hovered && OverlayHandler.current != null) OverlayHandler.current.HideTooltip();
            _hovered = false;
        }
    }

    [HarmonyPatch(typeof(UIDragHandler), nameof(UIDragHandler.MoveFront))]
    internal static class NativePanelFrontPatch
    {
        [HarmonyPostfix] private static void Postfix(UIDragHandler __instance) => NativeWindowGestures.TabletFocused(__instance);
    }

    [HarmonyPatch(typeof(WindowsHandler), nameof(WindowsHandler.TryAddWindow))]
    internal static class NativeWindowOpenedPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PixelWindow window, bool __result) => NativeWindowGestures.Opened(window, __result);
    }
    [HarmonyPatch(typeof(PixelWindow), nameof(PixelWindow.ToFront))]
    internal static class NativeWindowFrontPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PixelWindow __instance) => NativeWindowGestures.Front(__instance);
    }
    [HarmonyPatch(typeof(PixelWindow), nameof(PixelWindow.Validate))]
    internal static class NativeWindowTitlePatch
    {
        [HarmonyPostfix]
        private static void Postfix(PixelWindow __instance) => NativeWindowGestures.Validated(__instance);
    }
    [HarmonyPatch(typeof(PixelWindow), nameof(PixelWindow.Hide))]
    internal static class NativeWindowClosedPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PixelWindow __instance)
        {
            NativeWindowGestures.Closed(__instance);
            PinnedCompositionTooltip.Closed(__instance);
        }
    }
    [HarmonyPatch(typeof(TreeNodeRender), nameof(TreeNodeRender.OnPointerClick))]
    internal static class NativeWindowPinClickPatch
    {
        [HarmonyPostfix]
        private static void Postfix(TreeNodeRender __instance, PointerEventData eventData)
        {
            bool middle = eventData?.button == PointerEventData.InputButton.Middle && NativeWindowGestures.ConsumePinClick(eventData);
            if (eventData == null || eventData.button == PointerEventData.InputButton.Middle && !middle) return;
            NativeWindowGestures.Clicked(__instance, eventData);
            if (middle) PinnedCompositionTooltip.Clicked(__instance, eventData);
        }
    }
    [HarmonyPatch(typeof(TreeNodeRender), nameof(TreeNodeRender.OnPointerDown))]
    internal static class NativeWindowPinPressPatch
    {
        [HarmonyPrefix]
        private static void Prefix(PointerEventData eventData) => NativeWindowGestures.PointerPressed(eventData);
    }
    [HarmonyPatch(typeof(TreeNodeRender), nameof(TreeNodeRender.OnDrag))]
    internal static class NativeWindowDragPatch
    {
        [HarmonyPrefix]
        private static void Prefix(TreeNodeRender __instance, out (Vector3 position, Vector2 size) __state)
        {
            var window = __instance.FindParentWindow();
            var rect = window?.rectTransform;
            __state = rect == null ? default : (rect.position, new Vector2(window.widthPixels, window.heightPixels));
        }
        [HarmonyPostfix]
        private static void Postfix(TreeNodeRender __instance, PointerEventData eventData,
            (Vector3 position, Vector2 size) __state) =>
            NativeWindowGestures.Drag(__instance, __state.position, __state.size, eventData);
    }
}
#endif
