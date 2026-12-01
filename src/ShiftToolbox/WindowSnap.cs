using System;
using System.Collections.Generic;

namespace ShiftToolbox
{
    internal static class WindowGestureRules
    {
        internal static bool SnapEnabled(bool enabled, bool requiresShift, bool shift) => enabled && (!requiresShift || shift);
        internal static bool TitleHit(float x, float y, float width, float titleHeight, float rightControls = 22) =>
            x >= 0 && x < width - rightControls && y <= 0 && y >= -titleHeight;
        internal static bool TabletPinWithinDragThreshold(float squaredDistance, int threshold) =>
            threshold <= 0 ? squaredDistance == 0 : squaredDistance < (float)threshold * threshold;
        internal static float PinButtonOffset(float width, float scale, float gap = 2) =>
            -Math.Abs(width * scale) - gap;
        internal static string PinLabel(string locale) => LocalePolicy.Text(locale, "[置顶]", "[PIN]");
        internal static bool TogglePin<T>(List<T> pins, T entry)
        {
            if (pins.Remove(entry)) return false;
            pins.Add(entry);
            return true;
        }
        internal static bool PinInteractionBusy(bool leftHeld, bool singleDragging, bool groupDragging, bool uiDragging) =>
            leftHeld || singleDragging || groupDragging || uiDragging;
        internal static bool PinClick(bool shift, bool middleButton, int clickCount, bool busy, bool surface) =>
            shift && middleButton && clickCount == 1 && !busy && surface;
    }

    internal static class PinnedTooltipLayout
    {
        internal static PanelBounds Place(PanelBounds item, float width, float height, float parentWidth, float parentHeight)
        {
            float x = item.X + item.Width + 6;
            if (x + width > parentWidth) x = item.X - width - 6;
            x = Math.Max(0, Math.Min(x, Math.Max(0, parentWidth - width)));
            float y = Math.Max(0, Math.Min(item.Y, Math.Max(0, parentHeight - height)));
            return new PanelBounds(x, y, width, height);
        }
    }

    internal static class WindowSnap
    {
        internal static PanelBounds Align(PanelBounds moving, IEnumerable<PanelBounds> others,
            float parentWidth, float parentHeight, float distance = 10, PanelBounds? screen = null)
        {
            float dx = 0, dy = 0, bestX = distance + 1, bestY = distance + 1;
            var viewport = screen ?? new PanelBounds(0, 0, parentWidth, parentHeight);
            foreach (var other in others)
            {
                bool nearY = moving.Y <= other.Y + other.Height + distance
                    && moving.Y + moving.Height >= other.Y - distance;
                bool nearX = moving.X <= other.X + other.Width + distance
                    && moving.X + moving.Width >= other.X - distance;
                if (nearY)
                {
                    TryX(other.X - moving.Width);
                    TryX(other.X + other.Width);
                }
                if (nearX)
                {
                    TryY(other.Y - moving.Height);
                    TryY(other.Y + other.Height);
                }
                // Align shared edges only when the windows are adjacent on the other axis.
                if (Math.Abs(moving.X + moving.Width - other.X) <= distance
                    || Math.Abs(moving.X - other.X - other.Width) <= distance)
                {
                    TryY(other.Y);
                    TryY(other.Y + other.Height - moving.Height);
                }
                if (Math.Abs(moving.Y + moving.Height - other.Y) <= distance
                    || Math.Abs(moving.Y - other.Y - other.Height) <= distance)
                {
                    TryX(other.X);
                    TryX(other.X + other.Width - moving.Width);
                }
            }
            if (moving.Y < viewport.Y + viewport.Height && moving.Y + moving.Height > viewport.Y)
            {
                TryX(viewport.X);
                TryX(viewport.X + viewport.Width - moving.Width);
            }
            if (moving.X < viewport.X + viewport.Width && moving.X + moving.Width > viewport.X)
            {
                TryY(viewport.Y);
                TryY(viewport.Y + viewport.Height - moving.Height);
            }
            return new PanelBounds(moving.X + dx, moving.Y + dy, moving.Width, moving.Height);

            void TryX(float x)
            {
                float delta = x - moving.X, gap = Math.Abs(delta);
                if (gap <= distance && gap < bestX && x >= viewport.X
                    && x <= viewport.X + viewport.Width - moving.Width)
                { dx = delta; bestX = gap; }
            }
            void TryY(float y)
            {
                float delta = y - moving.Y, gap = Math.Abs(delta);
                if (gap <= distance && gap < bestY && y >= viewport.Y
                    && y <= viewport.Y + viewport.Height - moving.Height)
                { dy = delta; bestY = gap; }
            }
        }
    }
}
