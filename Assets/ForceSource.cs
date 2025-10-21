using System;
using UnityEngine;

namespace DefaultNamespace
{
    public class ForceSource : MonoBehaviour
    {
        [SerializeField] private RealRigidbody _realRigidbody;
        [SerializeField] private Transform _realRigidbodyChild;
        [SerializeField] private SimulatedRigidbody _simulatedRigidbody;

        [SerializeField] private Vector3 _force;
        [SerializeField] private Vector3 _forcePosition;
        [SerializeField] private ForceMode _forceMode;
        [SerializeField] private Vector3 _centerOfMass;
        [SerializeField] private Vector3 _offsetForPointVelocity;

        [SerializeField] private Vector3 _trasnformLocalPosition;
        [SerializeField] private Quaternion _trasnformLocalRotation;
        
        [SerializeField] private bool _realGizmos;
        [SerializeField] private bool _simulationGizmos;

        [SerializeField] private Vector3 _setPosition;
        [SerializeField] private Quaternion _setRotation;
        
        [SerializeField] private Vector3 _transformDirection;

        private SimulationTransform _simulationTransform;

        private void Start()
        {
            _realRigidbody.centerOfMass = _centerOfMass;
            
            _simulatedRigidbody.Copy(_realRigidbody.Rigidbody);
            _simulationTransform = new SimulationTransform(_simulatedRigidbody, Vector3.zero, Quaternion.identity,
                _simulatedRigidbody.transform.lossyScale);
        }

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                _realRigidbody.AddRelativeTorque(_force, _forceMode);
                _simulatedRigidbody.AddRelativeTorque(_force, _forceMode);
            }
            
            if (Input.GetKeyUp(KeyCode.P))
            {
                _realRigidbodyChild.position = _setPosition;
                _simulationTransform.position = _setPosition;
            }
            
            if (Input.GetKeyUp(KeyCode.R))
            {
                _realRigidbodyChild.rotation = _setRotation;
                _simulationTransform.rotation = _setRotation;
            }
        }

        private void OnDrawGizmos()
        {
            if (_realGizmos)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawCube(_realRigidbody.position, Vector3.one * 0.1f);
                Gizmos.DrawLine(_realRigidbody.position, _realRigidbody.position + _realRigidbody.transform.InverseTransformVector(_transformDirection));
            }
            
            if (_simulationTransform != null && _simulationGizmos)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawCube(_simulationTransform.position, Vector3.one * 0.1f);
                Gizmos.DrawLine(_simulationTransform.position, _simulationTransform.position + _simulationTransform.InverseTransformVector(_transformDirection));
            }
        }
    }
}