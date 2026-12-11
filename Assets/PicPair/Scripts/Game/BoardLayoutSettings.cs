using UnityEngine;

namespace PicPair.Game
{
    /// <summary>Shared, editable viewport for the Pair board.</summary>
    [CreateAssetMenu(menuName = "PicPair/Board Layout Settings", fileName = "BoardLayoutSettings")]
    public sealed class BoardLayoutSettings : ScriptableObject
    {
        public const string ResourcePath = "PicPair/BoardLayoutSettings";

        [Range(0f, 0.4f)] public float left = 0.10f;
        [Range(0.6f, 1f)] public float right = 0.96f;
        [Range(0f, 0.4f)] public float bottom = 0.05f;
        [Range(0.6f, 1f)] public float top = 0.87f;

        public static Rect CurrentViewport
        {
            get
            {
                var settings = Resources.Load<BoardLayoutSettings>(ResourcePath);
                if (settings == null) return new Rect(0.10f, 0.05f, 0.86f, 0.82f);
                float xMin = Mathf.Clamp(settings.left, 0f, 0.4f);
                float xMax = Mathf.Clamp(settings.right, xMin + 0.4f, 1f);
                float yMin = Mathf.Clamp(settings.bottom, 0f, 0.4f);
                float yMax = Mathf.Clamp(settings.top, yMin + 0.4f, 1f);
                return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            }
        }
    }
}
