using UnityEngine;

namespace DungeonMerchant.Levels
{
    // Small geometric VFX; scene props and item icons use the project's existing sprites.
    public static class CryptMarkerArt
    {
        private static Sprite seal, portal;
        public static Sprite Get(bool ring)
        {
            if (ring && portal != null) return portal;
            if (!ring && seal != null) return seal;
            var texture = new Texture2D(32, 32) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[1024];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx=x-15.5f, dy=y-15.5f, distance=Mathf.Sqrt(dx*dx+dy*dy);
                bool border = ring ? distance>=11f && distance<=14f : Mathf.Abs(Mathf.Abs(dx)+Mathf.Abs(dy)-13f)<=1.5f;
                bool rune = Mathf.Abs(dx)<1.5f && Mathf.Abs(dy)<7f || Mathf.Abs(dy)<1.5f && Mathf.Abs(dx)<5f;
                pixels[y*32+x] = border || rune ? Color.white : Color.clear;
            }
            texture.SetPixels(pixels); texture.Apply();
            var result=Sprite.Create(texture,new Rect(0f,0f,32f,32f),Vector2.one*.5f,32f);
            if (ring) portal=result; else seal=result;
            return result;
        }
    }
}
