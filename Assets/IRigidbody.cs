using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IRigidbody
{
    public Vector3 position { get; set; }
    public Quaternion rotation { get; set; }
    public float mass { get; set; }
    public bool useGravity { get; set; }
    public Vector3 worldCenterOfMass { get; }
    public Vector3 centerOfMass { get; set; }
    public bool isKinematic { get; set; }
    public Vector3 inertiaTensor { get; set; }
    public Vector3 velocity { get; set; }
    public Vector3 angularVelocity { get; set; }
    public float drag { get; set; }
    public CollisionDetectionMode collisionDetectionMode { get; set; }
    public Vector3 GetPointVelocity(Vector3 position);
    public void MovePosition(Vector3 position);
    public void ResetInertiaTensor();
    public void AddForceAtPosition(Vector3 force, Vector3 position, ForceMode mode = ForceMode.Force);
    public void AddForce(Vector3 force);
}
