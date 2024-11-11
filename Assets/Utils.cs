using UnityEngine;

namespace DefaultNamespace
{
    public static class Utils
    {
        public static Vector3 Multiply(this Vector3 vector, Vector3 scale)
        {
            return new Vector3(vector.x * scale.x, vector.y * scale.y, vector.z * scale.z);
        }
    }
}