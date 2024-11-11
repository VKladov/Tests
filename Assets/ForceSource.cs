using System;
using UnityEngine;

namespace DefaultNamespace
{
    public class ForceSource : MonoBehaviour
    {
        [SerializeField] private RealRigidbody _realRigidbody;
        [SerializeField] private SimulatedRigidbody _simulatedRigidbody;

        [SerializeField] private Vector3 _force;
        [SerializeField] private Vector3 _forcePosition;
        [SerializeField] private Vector3 _centerOfMass;
        [SerializeField] private Vector3 _offsetForPointVelocity;

        private void Start()
        {
            _realRigidbody.centerOfMass = _centerOfMass;
            _simulatedRigidbody.centerOfMass = _centerOfMass;

            _simulatedRigidbody.inertiaTensor = _realRigidbody.inertiaTensor;
            _simulatedRigidbody.inertiaTensorRotation = _realRigidbody.inertiaTensorRotation;
        }

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                _realRigidbody.AddForceAtPosition(_force, _realRigidbody.position + _forcePosition);
                _simulatedRigidbody.AddForceAtPosition(_force, _simulatedRigidbody.position + _forcePosition);
            }
        }
    }
}