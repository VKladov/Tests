using UnityEngine;

namespace DefaultNamespace
{
    public static class Utils
    {
        public static Vector3 Multiply(this Vector3 vector, Vector3 scale)
        {
            return new Vector3(vector.x * scale.x, vector.y * scale.y, vector.z * scale.z);
        }

        public static Quaternion Scale(this Quaternion quaternion, float scale)
        {
            return new Quaternion(quaternion.x * scale, quaternion.y * scale, quaternion.z * scale, quaternion.w * scale);
        }
    
        public static Quaternion Add(this Quaternion q1, Quaternion q)
        {
            return new Quaternion(q1.x + q.x, q1.y + q.y, q1.z + q.z, q1.w + q.w);
        }
    }
}