using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        Texture2D coinIcon, feedIcon;

        void PrepareResourceIcons()
        {
            if (coinIcon != null) return;
            coinIcon = ResourceIcon(false);
            feedIcon = ResourceIcon(true);
        }

        Texture2D ResourceIcon(bool feed)
        {
            const int size = 24, samples = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = feed ? "Futtersack" : "Talermünze";
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float px = (x + (sx + .5f) / samples) / size * 2 - 1;
                            float py = (y + (sy + .5f) / samples) / size * 2 - 1;
                            Color color = Color.clear;
                            if (!feed)
                            {
                                float radius = Mathf.Sqrt(px * px + py * py);
                                if (radius < .92f) color = new Color(.55f, .32f, .06f);
                                if (radius < .81f) color = new Color(1f, .78f, .21f);
                                if (radius < .65f) color = new Color(.86f, .56f, .09f);
                                if (radius < .57f) color = new Color(1f, .83f, .35f);
                                if (Mathf.Abs(px) < .07f && Mathf.Abs(py) < .36f || Mathf.Abs(py - .27f) < .06f && Mathf.Abs(px) < .23f)
                                    color = new Color(.58f, .35f, .06f);
                            }
                            else
                            {
                                if (py > -.84f && py < .38f && Mathf.Abs(px) < .65f - (py + .84f) * .17f)
                                    color = new Color(.51f, .32f, .13f);
                                if (py > -.72f && py < .25f && Mathf.Abs(px) < .52f - (py + .72f) * .13f)
                                    color = new Color(.85f, .66f, .36f);
                                if (py > .32f && py < .48f && Mathf.Abs(px) < .45f) color = new Color(.27f, .39f, .17f);
                                if (py > -.48f && py < .85f && Mathf.Abs(px) < .055f) color = new Color(.19f, .38f, .15f);
                                for (int ear = 0; ear < 3; ear++)
                                    if (Mathf.Pow((Mathf.Abs(px) - .17f) / .16f, 2) + Mathf.Pow((py - (.1f + ear * .25f)) / .12f, 2) < 1)
                                        color = new Color(.96f, .79f, .25f);
                            }
                            sum += new Color(color.r * color.a, color.g * color.a, color.b * color.a, color.a);
                        }
                    sum /= samples * samples;
                    if (sum.a > 0) { sum.r /= sum.a; sum.g /= sum.a; sum.b /= sum.a; }
                    texture.SetPixel(x, y, sum);
                }
            texture.Apply(); uiTextures.Add(texture); return texture;
        }

        void ResourceBadge(Rect rect, Texture2D icon, string text, string tooltip)
        {
            GUI.DrawTexture(new Rect(rect.x, rect.y + 2, 24, 24), icon);
            GUI.Label(new Rect(rect.x + 30, rect.y, rect.width - 30, rect.height), new GUIContent(text, tooltip));
        }
    }
}
