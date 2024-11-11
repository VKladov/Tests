using System;
using DefaultNamespace;
using UnityEngine;

public class SimulatedRigidbody : MonoBehaviour
{
    public Vector3 position { get; set; }

    public Quaternion rotation = Quaternion.identity;
    
    public float mass;
    public bool useGravity;
    
    public Vector3 worldCenterOfMass;

    public Vector3 centerOfMass
    {
        get => _centerOfMass;
        set
        {
            _centerOfMass = value;
            worldCenterOfMass = position + centerOfMass;
        }
    }
    
    public bool isKinematic { get; set; }

    public Vector3 velocity;

    public Vector3 angularVelocity;
    public float drag;
    public float angularDrag;
    public CollisionDetectionMode collisionDetectionMode { get; set; }
        
    private Vector3 _linearForce;
    private Vector3 _torque;
    private Vector3 _centerOfMass;
    private Vector3 _massCenterWorldPos;
    
    // TODO: Должен расчитываться
    private Vector3 _inertiaTensor = Vector3.one;
    private Vector3 _inverseInertiaTensor = Vector3.one;

    public Vector3 inertiaTensor
    {
        get => _inertiaTensor;
        set
        {
            _inertiaTensor = value;
            _inverseInertiaTensor = new Vector3(1f / _inertiaTensor.x, 1f / _inertiaTensor.y, 1f / _inertiaTensor.z);
        }
    }

    private Quaternion _inertiaTensorRotation = Quaternion.identity;
    public Quaternion inertiaTensorRotation
    {
        get => _inertiaTensorRotation;
        set
        {
            _inertiaTensorRotation = value;
            _inertiaTensorRotationMatrix = new Matrix3x3(_inertiaTensorRotation);
            _inertiaTensorMatrix = CreateInertiaTensorMatrix();
        }
    }

    private Matrix3x3 _inertiaTensorRotationMatrix = new Matrix3x3();
    private Matrix3x3 _inertiaTensorMatrix = new Matrix3x3();

    private void Awake()
    {
        worldCenterOfMass = position + centerOfMass;
    }
    
    public Vector3 GetPointVelocity(Vector3 point)
    {
        // Вектор от центра масс к точке
        Vector3 r = point - worldCenterOfMass;
        
        // Рассчитываем линейную скорость точки за счет вращения: v = ω × r
        Vector3 rotationalVelocity = Vector3.Cross(angularVelocity, r);
        
        // Итоговая скорость точки — это сумма линейной и вращательной скоростей
        return velocity + rotationalVelocity;
    }

    public void MovePosition(Vector3 position)
    {
        
    }

    public void ResetInertiaTensor()
    {
        
    }

    public void AddForceAtPosition(Vector3 force, Vector3 point)
    {
        _linearForce += force;
        var torque = Vector3.Cross(point - worldCenterOfMass, force);
        _torque += torque;
    }

    public void AddForce(Vector3 force)
    {
        _linearForce += force;
    }

    public void Update()
    {
        transform.position = position;
        transform.rotation = rotation;
        Debug.Log($"{angularVelocity} simulated");
    }

    private Quaternion Scale(Quaternion quaternion, float s)
    {
        return new Quaternion(quaternion.x * s, quaternion.y * s, quaternion.z * s, quaternion.w * s);
    }
    
    private Quaternion Add(Quaternion q1, Quaternion q)
    {
        return new Quaternion(q1.x + q.x, q1.y + q.y, q1.z + q.z, q1.w + q.w);
    }

    private Matrix3x3 GetInverseInertia()
    {
        var matrix = new Matrix3x3();
        matrix[0, 0] = _inverseInertiaTensor.x;
        matrix[1, 1] = _inverseInertiaTensor.y;
        matrix[2, 2] = _inverseInertiaTensor.z;
        return matrix;
    }

    private Matrix3x3 CreateInertiaTensorMatrix()
    {
        var matrix = new Matrix3x3();
        matrix[0, 0] = _inertiaTensor.x;
        matrix[1, 1] = _inertiaTensor.y;
        matrix[2, 2] = _inertiaTensor.z;

        var rotated = _inertiaTensorRotationMatrix * matrix * _inertiaTensorRotationMatrix.transposed;
        return rotated.inversed;
    }
    
    public void FixedUpdate()
    {
        float deltaTime = Time.fixedDeltaTime;
        velocity += _linearForce * deltaTime / mass;
        velocity *= 1f - deltaTime * drag;

        //Vector3 angularAcceleration = _inverseInertiaTensor.Multiply(_torque - Vector3.Cross(angularVelocity, inertiaTensor.Multiply(angularVelocity)));
        var R = new Matrix3x3(rotation);
        var inverseInertia = R * _inertiaTensorMatrix * R.transposed;
        //var inverseInertia = TransformInertiaTensor(_inverseInertiaTensor, new Matrix3x3(rotation));
        var angularAcceleration = inverseInertia * _torque;
        angularVelocity += angularAcceleration * deltaTime;
        angularVelocity *= 1f - deltaTime * angularDrag;

        var angularMotionVel = angularVelocity;
        var w = angularMotionVel.sqrMagnitude;

        if (w != 0f)
        {
            w = Mathf.Sqrt(w);
            const float maxW = 1e+7f;
            if (w > maxW)
            {
                angularMotionVel = angularMotionVel.normalized * maxW;
                w = maxW;
            }

            var v = deltaTime * w * 0.5f;
            var s = Mathf.Sin(v);
            var q = Mathf.Cos(v);
            s /= w;

            var pqr = angularMotionVel * s;
            var quatVel = new Quaternion(pqr.x, pqr.y, pqr.z, 0);
            var result = quatVel * rotation;

            result = Add(result, Scale(rotation, q));

            rotation = result.normalized;
        }
        
        worldCenterOfMass += velocity * deltaTime;
        position = GetObjectPosition(worldCenterOfMass, rotation);
        _linearForce = Vector3.zero;
        _torque = Vector3.zero;
    }

    private Vector3 GetObjectPosition(Vector3 massCenterPos, Quaternion rotation)
    {
        Vector3 massOffset = rotation * centerOfMass;
        return massCenterPos - massOffset;
    }

    private Vector3 RotateInertiaTensor()
    {
        return rotation * _inertiaTensor;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(position,worldCenterOfMass);
        Gizmos.DrawSphere(worldCenterOfMass, 0.1f);

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(position, position + angularVelocity);
        Gizmos.DrawLine(position, position + RotateInertiaTensor());
    }
}