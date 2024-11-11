using UnityEngine;

public class Matrix3x3
{
    private readonly float[,] columns;

    public float this[int i, int j]
    {
        get => columns[i, j];
        set => columns[i, j] = value;
    }

    public Matrix3x3 transposed
    {
        get
        {
            var matrix = new Matrix3x3();
            matrix[0, 0] = columns[0, 0];
            matrix[0, 1] = columns[1, 0];
            matrix[0, 2] = columns[2, 0];
            matrix[1, 0] = columns[0, 1];
            matrix[1, 1] = columns[1, 1];
            matrix[1, 2] = columns[2, 1];
            matrix[2, 0] = columns[0, 2];
            matrix[2, 1] = columns[1, 2];
            matrix[2, 2] = columns[2, 2];
            return matrix;
        }
    }

    public Matrix3x3 inversed
    {
        get => ComputeInverse();
    }

    public Matrix3x3()
    {
        columns = new float[3, 3];
    }
    
    /*
    public Matrix3x3(Quaternion q)
    {
        columns = new float[3, 3];
        // Step 1: q2 = 2 * q
        Vector4 q2 = new Vector4(q.x * 2, q.y * 2, q.z * 2, q.w * 2);

        // Step 2: qw2 = (2wx, 2wy, 2wz, 2ww - 1)
        Vector4 qw2 = new Vector4(q2.x * q.w, q2.y * q.w, q2.z * q.w, q2.w * q.w - 1);
        
        // Step 3: nw2 = (-2wx, -2wy, -2wz, 0)
        Vector4 nw2 = new Vector4(-qw2.x, -qw2.y, -qw2.z, 0);
        
        // Step 4: v = Vector3 from q
        Vector3 v = new Vector3(q.x, q.y, q.z);

        // Step 5: column0 = v * q2.x + a0
        Vector4 a0 = new Vector4(qw2.w, qw2.y, nw2.z, nw2.w); // Shuffle equivalent (2ww - 1, 2wz, -2wy, 0)
        columns[0, 0] = v.x * q2.x + a0.x;
        columns[0, 1] = v.y * q2.x + a0.y;
        columns[0, 2] = v.z * q2.x + a0.z;

        // Step 6: column1 = v * q2.y + a1
        Vector4 a1 = new Vector4(qw2.w, qw2.z, nw2.x, nw2.w); // Shuffle equivalent (2ww - 1, 2wx, -2wz, 0)
        a1 = new Vector4(a1.w, a1.y, a1.x, a1.z);
        columns[1, 0] = v.x * q2.y + a1.x;
        columns[1, 1] = v.y * q2.y + a1.y;
        columns[1, 2] = v.z * q2.y + a1.z;
        
        // Step 7: column2 = v * q2.z + a2
        Vector4 a2 = new Vector4(qw2.w, qw2.x, nw2.y, nw2.w); // Shuffle equivalent (2ww - 1, 2wy, -2wx, 0)
        a2 = new Vector4(a2.w, a2.x, a2.z, a2.y);
        columns[2, 0] = v.x * q2.z + a2.x;
        columns[2, 1] = v.y * q2.z + a2.y;
        columns[2, 2] = v.z * q2.z + a2.z;
    }
    */

    public Matrix3x3(float m00, float m01, float m02,
        float m10, float m11, float m12,
        float m20, float m21, float m22)
    {
        columns = new float[3, 3];
        columns[0, 0] = m00; columns[0, 1] = m01; columns[0, 2] = m02;
        columns[1, 0] = m10; columns[1, 1] = m11; columns[1, 2] = m12;
        columns[2, 0] = m20; columns[2, 1] = m21; columns[2, 2] = m22;
    }
    
    public Matrix3x3(Quaternion quaternion)
    {
        columns = new float[3, 3];
        
        float r = quaternion.w;
        float x = quaternion.x;
        float y = quaternion.y;
        float z = quaternion.z;
        
        columns[0, 0] = 1.0f - 2.0f * y * y - 2.0f * z * z; ;
        columns[0, 1] = 2.0f * x * y - 2.0f * r * z;
        columns[0, 2] = 2.0f * x * z + 2.0f * r * y;

        columns[1, 0] = 2.0f * x * y + 2.0f * r * z;
        columns[1, 1] = 1.0f - 2.0f * x * x - 2.0f * z * z;
        columns[1, 2] = 2.0f * y * z - 2.0f * r * x;

        columns[2, 0] = 2.0f * x * z - 2.0f * r * y;
        columns[2, 1] = 2.0f * y * z + 2.0f * r * x;
        columns[2, 2] = 1.0f - 2.0f * x * x - 2.0f * y * y;
    }

    public static Vector3 operator *(Matrix3x3 m, Vector3 v)
    {
        var result = Vector3.zero;
        result.x = v.x * m[0, 0] + v.y * m[1, 0] + v.z * m[2, 0];
        result.y = v.x * m[0, 1] + v.y * m[1, 1] + v.z * m[2, 1];
        result.z = v.x * m[0, 2] + v.y * m[1, 2] + v.z * m[2, 2];
        return result;
    }

        
    // Matrix-Matrix multiplication
    public static Matrix3x3 operator* (Matrix3x3 lhs, Matrix3x3 rhs)
    {
        return new Matrix3x3(lhs[0, 0] * rhs[0, 0] + lhs[0, 1] * rhs[1, 0] + lhs[0, 2] * rhs[2, 0],
            lhs[0, 0] * rhs[0, 1] + lhs[0, 1] * rhs[1, 1] + lhs[0, 2] * rhs[2, 1],
            lhs[0, 0] * rhs[0, 2] + lhs[0, 1] * rhs[1, 2] + lhs[0, 2] * rhs[2, 2],
            lhs[1, 0] * rhs[0, 0] + lhs[1, 1] * rhs[1, 0] + lhs[1, 2] * rhs[2, 0],
            lhs[1, 0] * rhs[0, 1] + lhs[1, 1] * rhs[1, 1] + lhs[1, 2] * rhs[2, 1],
            lhs[1, 0] * rhs[0, 2] + lhs[1, 1] * rhs[1, 2] + lhs[1, 2] * rhs[2, 2],
            lhs[2, 0] * rhs[0, 0] + lhs[2, 1] * rhs[1, 0] + lhs[2, 2] * rhs[2, 0],
            lhs[2, 0] * rhs[0, 1] + lhs[2, 1] * rhs[1, 1] + lhs[2, 2] * rhs[2, 1],
            lhs[2, 0] * rhs[0, 2] + lhs[2, 1] * rhs[1, 2] + lhs[2, 2] * rhs[2, 2]);
    }
    private Matrix3x3 ComputeInverse()
    {
        var m = columns;
        float d = m[0,0] * m[1,1] * m[2,2] - m[0,0] * m[2,1] * m[1,2] + m[1,0] * m[2,1] * m[0,2] -
            m[1,0] * m[0,1] * m[2,2] + m[2,0] * m[0,1] * m[1,2] - m[2,0] * m[1,1] * m[0,2];
        d = (d == 0) ? 1 : d;

        return new Matrix3x3((m[1,1] * m[2,2] - m[1,2] * m[2,1]) / d,
            -(m[0,1] * m[2,2] - m[0,2] * m[2,1]) / d,
            (m[0,1] * m[1,2] - m[0,2] * m[1,1]) / d,
            -(m[1,0] * m[2,2] - m[1,2] * m[2,0]) / d,
            (m[0,0] * m[2,2] - m[0,2] * m[2,0]) / d,
            -(m[0,0] * m[1,2] - m[0,2] * m[1,0]) / d,
            (m[1,0] * m[2,1] - m[1,1] * m[2,0]) / d,
            -(m[0,0] * m[2,1] - m[0,1] * m[2,0]) / d,
            (m[0,0] * m[1,1] - m[0,1] * m[1,0]) / d);
    }
}