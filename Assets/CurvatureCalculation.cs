using System;
using UnityEngine;

namespace DefaultNamespace
{
    public class CurvatureCalculation : MonoBehaviour
    {
        [SerializeField] private Transform[] _points;

        private void OnDrawGizmos()
        {
            if (_points == null || _points.Length == 0)
            {
                return;
            }
            
            var prev = _points[0];
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(prev.position, 0.1f);
            for (var i = 1; i < _points.Length; i++)
            {
                var point = _points[i];
                if (point == null)
                {
                    continue;
                }
                Gizmos.DrawLine(prev.position, point.position);
                Gizmos.DrawSphere(point.position, 0.1f);
                if (i < _points.Length - 1)
                {
                    var radius = CalculateCurvatureRadii(prev.position, point.position, _points[i + 1].position);
                    var radiusOld = CalculateCurvatureRadiiOld(prev.position, point.position, _points[i + 1].position);
                    var radiusOldFixed = CalculateCurvatureRadiiOldFixed(prev.position, point.position, _points[i + 1].position);
                    var skin = GUI.skin.label;
                    skin.normal.textColor = Color.red;
                    GUI.skin.label = skin;
                    UnityEditor.Handles.Label(point.position + Vector3.forward * 0.2f, radius.ToString());
                    skin.normal.textColor = Color.magenta;
                    GUI.skin.label = skin;
                    UnityEditor.Handles.Label(point.position + Vector3.back * 0.2f, radiusOld.ToString());
                    skin.normal.textColor = Color.blue;
                    GUI.skin.label = skin;
                    UnityEditor.Handles.Label(point.position - Vector3.left * 0.2f, radiusOldFixed.ToString());
                }
                prev = point;
            }
        }
        
        public static float CalculateCurvatureRadii(Vector3 p1, Vector3 p2, Vector3 p3)
        {
            // Вектор между первой и второй точками
            Vector3 v1 = p2 - p1;
            // Вектор между второй и третьей точками
            Vector3 v2 = p3 - p2;

            // Находим нормаль к плоскости, образованной векторами v1 и v2
            Vector3 crossProduct = Vector3.Cross(v1, v2);
            float crossProductMagnitude = crossProduct.magnitude;

            // Если вектора v1 и v2 коллинеарны, кривизна равна нулю (прямая линия)
            if (crossProductMagnitude < 1e-6f)
            {
                return float.PositiveInfinity;
            }

            // Находим длины сторон треугольника, образованного точками p1, p2 и p3
            float a = v1.magnitude;
            float b = v2.magnitude;
            float c = (p3 - p1).magnitude;

            // Находим радиус описанной окружности через формулу радиуса окружности треугольника
            float radius = (a * b * c) / (2.0f * crossProductMagnitude);
            return radius;
        }
        
        public static float CalculateCurvatureRadiiOld(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            Vector3 v0 = p1 - p0;
            Vector3 v1 = p2 - p1;
            v0.y = v1.y = 0f;
            float dot = Mathf.Max(Vector3.Dot(v0.normalized, v1.normalized), 0f);
            return v1.magnitude * 0.5f / Mathf.Sqrt(1f - dot * dot);
        }
        
        public static float CalculateCurvatureRadiiOldFixed(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            Vector3 v0 = p1 - p0;
            Vector3 v1 = p2 - p1;
            float dot = Mathf.Max(Vector3.Dot(v0.normalized, v1.normalized), 0f);
            return v1.magnitude * 0.5f / Mathf.Sqrt((1f - dot) / 2f);
        }
    }
}