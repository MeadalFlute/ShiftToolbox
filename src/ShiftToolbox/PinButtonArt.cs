namespace ShiftToolbox
{
    // Pixel source shared by the runtime sprites and the review PNG exporter.
    internal static class PinButtonPixels
    {
        internal static readonly string[] Rows =
        {
            ".##############.",
            "#LLLLLLLLLLLLLL#",
            "#LFFFFFFFFFFFFS#",
            "#LFFFFPPPPFFFFS#",
            "#LFFFFPooPFFFFS#",
            "#LFFFFPooPFFFFS#",
            "#LFFFFPooPFFFFS#",
            "#LFFFPooooPFFFS#",
            "#LFFFPPPPPPFFFS#",
            "#LFFFFFFPFFFFFS#",
            "#LFFFFFFPFFFFFS#",
            "#LFFFFFFPFFFFFS#",
            "#LFFFFFFFFFFFFS#",
            "#LFFFFFFFFFFFFS#",
            "#SSSSSSSSSSSSSS#",
            ".##############."
        };
    }

#if MONO
    internal static class PinButtonArt
    {
        private static readonly UnityEngine.Sprite[] Sprites = new UnityEngine.Sprite[6];

        internal static UnityEngine.Sprite Get(bool pinned, int state = 0)
        {
            int index = (pinned ? 3 : 0) + state;
            if (Sprites[index] != null) return Sprites[index];
            var texture = new UnityEngine.Texture2D(16, 16, UnityEngine.TextureFormat.RGBA32, false)
            {
                name = "shift.toolbox.pin-texture-" + index,
                filterMode = UnityEngine.FilterMode.Point,
                wrapMode = UnityEngine.TextureWrapMode.Clamp,
                hideFlags = UnityEngine.HideFlags.DontSave
            };
            var pixels = new UnityEngine.Color32[256];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    pixels[(15 - y) * 16 + x] = Color(PinButtonPixels.Rows[y][x], pinned, state);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = UnityEngine.Sprite.Create(texture, new UnityEngine.Rect(0, 0, 16, 16),
                new UnityEngine.Vector2(.5f, .5f), 100);
            sprite.name = "shift.toolbox.pin-" + index;
            sprite.hideFlags = UnityEngine.HideFlags.DontSave;
            return Sprites[index] = sprite;
        }

        private static UnityEngine.Color32 Color(char pixel, bool pinned, int state)
        {
            switch (pixel)
            {
                case '#': return new UnityEngine.Color32(28, 27, 25, 255);
                case 'L': return state == 2 ? new UnityEngine.Color32(92, 90, 85, 255) : new UnityEngine.Color32(240, 238, 230, 255);
                case 'S': return state == 2 ? new UnityEngine.Color32(240, 238, 230, 255) : new UnityEngine.Color32(92, 90, 85, 255);
                case 'P': return pinned ? new UnityEngine.Color32(122, 69, 26, 255) : new UnityEngine.Color32(32, 31, 29, 255);
                case 'o': return pinned ? new UnityEngine.Color32(228, 165, 80, 255) : new UnityEngine.Color32(245, 243, 233, 255);
                case 'F': return state == 1 ? new UnityEngine.Color32(224, 222, 213, 255)
                    : state == 2 ? new UnityEngine.Color32(158, 156, 150, 255) : new UnityEngine.Color32(185, 183, 174, 255);
                default: return new UnityEngine.Color32(0, 0, 0, 0);
            }
        }

        internal static void Clear()
        {
            for (int i = 0; i < Sprites.Length; i++)
            {
                if (Sprites[i] == null) continue;
                UnityEngine.Object.Destroy(Sprites[i].texture);
                UnityEngine.Object.Destroy(Sprites[i]);
                Sprites[i] = null;
            }
        }
    }
#endif
}
