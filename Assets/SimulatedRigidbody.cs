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
    
    private Vector3 _inertiaTensor = Vector3.one;
    private Quaternion _inertiaTensorRotation = Quaternion.identity;

    private readonly Matrix3x3 _inertiaTensorRotationMatrix = new Matrix3x3();
    private readonly Matrix3x3 _rotationMatrix = new Matrix3x3();
    private Matrix3x3 _inertiaTensorMatrix = new Matrix3x3();

    private void Awake()
    {
        worldCenterOfMass = position + centerOfMass;
    }

    public void Copy(Rigidbody rigidbody)
    {
        centerOfMass = rigidbody.centerOfMass;
        mass = rigidbody.mass;
        drag = rigidbody.drag;
        angularDrag = rigidbody.angularDrag;
        _inertiaTensor = rigidbody.inertiaTensor;
        _inertiaTensorRotation = rigidbody.inertiaTensorRotation;
        
        _inertiaTensorRotationMatrix.MergeFrom(rigidbody.inertiaTensorRotation);
        _inertiaTensorMatrix = CreateInertiaTensorMatrix(rigidbody.inertiaTensor, _inertiaTensorRotationMatrix);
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

    public void AddForceAtPosition(Vector3 force, Vector3 point, ForceMode mode = ForceMode.Force)
    {
        AddLinearForce(force, mode);
        
        switch (mode)
        {
            case ForceMode.Force:
                _torque += Vector3.Cross(point - worldCenterOfMass, force);
                break;
            case ForceMode.Acceleration:
                _torque += Vector3.Cross(point - worldCenterOfMass, force * mass);
                break;
            case ForceMode.Impulse:
            case ForceMode.VelocityChange:
                _rotationMatrix.MergeFrom(rotation);
                Vector3 torque = Vector3.Cross(point - worldCenterOfMass, force);
                Matrix3x3 inverseInertia = _rotationMatrix * _inertiaTensorMatrix * _rotationMatrix.transposed;
                Vector3 angularAcceleration = inverseInertia * torque;
                angularVelocity += angularAcceleration * (mode == ForceMode.VelocityChange ? mass : 1f);
                break;
        }
    }

    private void AddLinearForce(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        AddForce(force, mode);
    }

    public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        switch (mode)
        {
            case ForceMode.Force:
                _linearForce += force;
                break;
            case ForceMode.Acceleration:
                _linearForce += force * mass;
                break;
            case ForceMode.Impulse:
                velocity += force / mass;
                break;
            case ForceMode.VelocityChange:
                velocity += force;
                break;
        }
    }

    private Vector3 _angularAcceleration = Vector3.zero;
    
    public void AddTorque(Vector3 torque, ForceMode mode = ForceMode.Force)
    {
        switch (mode)
        {
            case ForceMode.Acceleration:
                _angularAcceleration += torque;
                return;
            case ForceMode.Force:
            {
                Vector3 localTorque = InverseTransformDirection(torque);
                Vector3 torqueInInertia = Quaternion.Inverse(_inertiaTensorRotation) * localTorque;
                Vector3 angularAccelerationInInertia = new Vector3(
                    torqueInInertia.x / _inertiaTensor.x, 
                    torqueInInertia.y / _inertiaTensor.y, 
                    torqueInInertia.z / _inertiaTensor.z);
                angularAccelerationInInertia = _inertiaTensorRotation * angularAccelerationInInertia;
                Vector3 angularAcceleration = TransformDirection(angularAccelerationInInertia);
                _angularAcceleration += angularAcceleration;
                return;
            }
            case ForceMode.Impulse:
            case ForceMode.VelocityChange:
            {
                throw new Exception($"{mode} is not supported");
            }
        }
    }

    public void AddRelativeTorque(Vector3 relativeTorque, ForceMode mode = ForceMode.Force)
    {
        switch (mode)
        {
            case ForceMode.Force:
            {
                Vector3 worldTorque = TransformDirection(relativeTorque);
                AddTorque(worldTorque, mode);
                break;
            }
            case ForceMode.Acceleration:
            {
                Vector3 angularAcceleration = TransformDirection(relativeTorque);
                _angularAcceleration += angularAcceleration;
                break;
            }
            case ForceMode.Impulse:
            case ForceMode.VelocityChange:
            {
                throw new Exception($"{mode} is not supported");
            }
        }
    }

    private Vector3 TransformDirection(Vector3 localVector)
    {
        return rotation * localVector;
    }

    private Vector3 InverseTransformDirection(Vector3 worldVector)
    {
        return Quaternion.Inverse(rotation) * worldVector;
    }

    public void Update()
    {
        transform.position = position;
        transform.rotation = rotation;
        Debug.Log($"{angularVelocity} simulated");
    }

    private Matrix3x3 CreateInertiaTensorMatrix(Vector3 inertia, Matrix3x3 tensorRotation)
    {
        var matrix = new Matrix3x3(inertia.x, 0, 0, 0, inertia.y, 0, 0, 0, inertia.z);
        var rotated = tensorRotation * matrix * tensorRotation.transposed;
        return rotated.inversed;
    }
    
    public void FixedUpdate()
    {
        float deltaTime = Time.fixedDeltaTime;
        velocity += _linearForce * deltaTime / mass;
        velocity *= 1f - deltaTime * drag;

        _rotationMatrix.MergeFrom(rotation);
        var inverseInertia = _rotationMatrix * _inertiaTensorMatrix * _rotationMatrix.transposed;
        var angularAcceleration = inverseInertia * _torque + _angularAcceleration;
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

            result = result.Add(rotation.Scale(q));

            rotation = result.normalized;
        }
        
        worldCenterOfMass += velocity * deltaTime;
        position = GetObjectPosition(worldCenterOfMass, rotation);
        _linearForce = Vector3.zero;
        _torque = Vector3.zero;
        _angularAcceleration = Vector3.zero;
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