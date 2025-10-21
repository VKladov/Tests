using System;
using UnityEngine;

public class RealRigidbody : MonoBehaviour, IRigidbody
{
    public Rigidbody Rigidbody => _rigidbody;
    public Vector3 position { get => _rigidbody.position; set => _rigidbody.position = value; }
    public Quaternion rotation { get => _rigidbody.rotation; set => _rigidbody.rotation = value; }
    public float mass { get => _rigidbody.mass; set => _rigidbody.mass = value; }
    public bool useGravity { get => _rigidbody.useGravity; set => _rigidbody.useGravity = value; }
    public Vector3 worldCenterOfMass => _rigidbody.worldCenterOfMass;
    public Vector3 centerOfMass { get => _rigidbody.centerOfMass; set => _rigidbody.centerOfMass = value; }
    public bool isKinematic { get => _rigidbody.isKinematic; set => _rigidbody.isKinematic = value; }
    public Vector3 inertiaTensor { get => _rigidbody.inertiaTensor; set => _rigidbody.inertiaTensor = value; }
    public Quaternion inertiaTensorRotation { get => _rigidbody.inertiaTensorRotation; set => _rigidbody.inertiaTensorRotation = value; }
    public Vector3 velocity { get => _rigidbody.velocity; set => _rigidbody.velocity = value; }
    public Vector3 angularVelocity { get => _rigidbody.angularVelocity; set => _rigidbody.angularVelocity = value; }
    public float drag { get => _rigidbody.drag; set => _rigidbody.drag = value; }
    public CollisionDetectionMode collisionDetectionMode { get => _rigidbody.collisionDetectionMode; set => _rigidbody.collisionDetectionMode = value; }
        
    [SerializeField]
    private Rigidbody _rigidbody;
    
    public Vector3 GetPointVelocity(Vector3 position)
    {
        return _rigidbody.GetPointVelocity(position);
    }

    public void MovePosition(Vector3 position)
    {
        _rigidbody.MovePosition(position);
    }

    public void ResetInertiaTensor()
    {
        _rigidbody.ResetInertiaTensor();
    }

    public void AddForceAtPosition(Vector3 force, Vector3 position, ForceMode mode = ForceMode.Force)
    {
        _rigidbody.AddForceAtPosition(force, position, mode);
    }

    public void AddForce(Vector3 force)
    {
        _rigidbody.AddForce(force);
    }

    public void AddTorque(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        _rigidbody.AddTorque(force, mode);
    }

    public void AddRelativeTorque(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        _rigidbody.AddRelativeTorque(force, mode);
    }

    private void Update()
    {
        Debug.Log($"{_rigidbody.angularVelocity} real");
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(_rigidbody.position, _rigidbody.worldCenterOfMass);
        Gizmos.DrawSphere(_rigidbody.worldCenterOfMass, 0.1f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(_rigidbody.position, _rigidbody.position + _rigidbody.angularVelocity);
        Gizmos.DrawLine(position, position + _rigidbody.rotation * _rigidbody.inertiaTensor);
    }
}