using UnityEngine;

public class Matrix3x3
{
    public float m00; public float m01; public float m02;
    public float m10; public float m11; public float m12;
    public float m20; public float m21; public float m22;

    private Matrix3x3 _transposed;

    public Matrix3x3 transposed
    {
        get
        {
            if (_transposed == null)
            {
                _transposed = new Matrix3x3(m00, m10, m20, m01, m11, m21, m02, m12, m22);
                return _transposed;
            }
            
            var matrix = _transposed;
            matrix.m00 = m00;
            matrix.m01 = m10;
            matrix.m02 = m20;
            matrix.m10 = m01;
            matrix.m11 = m11;
            matrix.m12 = m21;
            matrix.m20 = m02;
            matrix.m21 = m12;
            matrix.m22 = m22;
            return matrix;
        }
    }

    public Matrix3x3 inversed
    {
        get => ComputeInverse();
    }
    
    public Matrix3x3(float m00, float m01, float m02,
        float m10, float m11, float m12,
        float m20, float m21, float m22)
    {
        this.m00 = m00; this.m01 = m01; this.m02 = m02;
        this.m10 = m10; this.m11 = m11; this.m12 = m12;
        this.m20 = m20; this.m21 = m21; this.m22 = m22;
    }

    public Matrix3x3()
    {
        
    }
    
    public void MergeFrom(Quaternion quaternion)
    {
        float r = quaternion.w;
        float x = quaternion.x;
        float y = quaternion.y;
        float z = quaternion.z;
        
        m00 = 1.0f - 2.0f * y * y - 2.0f * z * z; ;
        m01 = 2.0f * x * y - 2.0f * r * z;
        m02 = 2.0f * x * z + 2.0f * r * y;

        m10 = 2.0f * x * y + 2.0f * r * z;
        m11 = 1.0f - 2.0f * x * x - 2.0f * z * z;
        m12 = 2.0f * y * z - 2.0f * r * x;

        m20 = 2.0f * x * z - 2.0f * r * y;
        m21 = 2.0f * y * z + 2.0f * r * x;
        m22 = 1.0f - 2.0f * x * x - 2.0f * y * y;
    }

    public static Vector3 operator* (Matrix3x3 lhs, Vector3 rhs)
    {
        return new Vector3(lhs.m00 * rhs.x + lhs.m01 * rhs.y + lhs.m02 * rhs.z,
            lhs.m10 * rhs.x + lhs.m11 * rhs.y + lhs.m12 * rhs.z,
            lhs.m20 * rhs.x + lhs.m21 * rhs.y + lhs.m22 * rhs.z);
    }

        
    // Matrix-Matrix multiplication
    public static Matrix3x3 operator* (Matrix3x3 lhs, Matrix3x3 rhs)
    {
        return new Matrix3x3(lhs.m00 * rhs.m00 + lhs.m01 * rhs.m10 + lhs.m02 * rhs.m20,
            lhs.m00 * rhs.m01 + lhs.m01 * rhs.m11 + lhs.m02 * rhs.m21,
            lhs.m00 * rhs.m02 + lhs.m01 * rhs.m12 + lhs.m02 * rhs.m22,
            lhs.m10 * rhs.m00 + lhs.m11 * rhs.m10 + lhs.m12 * rhs.m20,
            lhs.m10 * rhs.m01 + lhs.m11 * rhs.m11 + lhs.m12 * rhs.m21,
            lhs.m10 * rhs.m02 + lhs.m11 * rhs.m12 + lhs.m12 * rhs.m22,
            lhs.m20 * rhs.m00 + lhs.m21 * rhs.m10 + lhs.m22 * rhs.m20,
            lhs.m20 * rhs.m01 + lhs.m21 * rhs.m11 + lhs.m22 * rhs.m21,
            lhs.m20 * rhs.m02 + lhs.m21 * rhs.m12 + lhs.m22 * rhs.m22);
    }
    
    private Matrix3x3 ComputeInverse()
    {
        float d = m00 * m11 * m22 - m00 * m21 * m12 + m10 * m21 * m02 -
            m10 * m01 * m22 + m20 * m01 * m12 - m20 * m11 * m02;
        d = (d == 0) ? 1 : d;

        return new Matrix3x3((m11 * m22 - m12 * m21) / d,
            -(m01 * m22 - m02 * m21) / d,
            (m01 * m12 - m02 * m11) / d,
            -(m10 * m22 - m12 * m20) / d,
            (m00 * m22 - m02 * m20) / d,
            -(m00 * m12 - m02 * m10) / d,
            (m10 * m21 - m11 * m20) / d,
            -(m00 * m21 - m01 * m20) / d,
            (m00 * m11 - m01 * m10) / d);
    }
}