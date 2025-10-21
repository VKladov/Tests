using UnityEngine;

namespace DefaultNamespace
{
    public class SimulationTransform
    {
        public Vector3 localPosition { get; set; }
        public Vector3 lossyScale { get; set; }

        public Vector3 position
        {
            get => _rigidbody.position + _rigidbody.rotation * localPosition;

            set => localPosition = Quaternion.Inverse(_rigidbody.rotation) * (value - _rigidbody.position);
        }

        public Quaternion rotation
        {
            get => _rigidbody.rotation * _localRotation;
            set => _localRotation = Quaternion.Inverse(_rigidbody.rotation) * value;
        }
        
        public Vector3 up => rotation * Vector3.up;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;

        private SimulatedRigidbody _rigidbody;
        private Quaternion _localRotation;

        public SimulationTransform(SimulatedRigidbody rigidbody, Vector3 localPosition, Quaternion localRotation, Vector3 lossyScale)
        {
            _rigidbody = rigidbody;
            this.localPosition = localPosition;
            _localRotation = localRotation;
            this.lossyScale = lossyScale;
        }
        
        public void Translate(Vector3 vector, Space space)
        {
            if (space == Space.Self)
            {
                position += rotation * vector;
            }
            else if (space == Space.World)
            {
                position += vector;
            }
        }

        public Vector3 TransformDirection(Vector3 localVector)
        {
            return rotation * localVector;
        }

        public Vector3 InverseTransformDirection(Vector3 worldVector)
        {
            return Quaternion.Inverse(rotation) * worldVector;
        }

        public Vector3 TransformVector(Vector3 localVector)
        {
            Vector3 scaled = Vector3.Scale(localVector, lossyScale);
            return rotation * scaled;
        }

        public Vector3 InverseTransformVector(Vector3 worldVector)
        {
            Vector3 unrotated = Quaternion.Inverse(rotation) * worldVector;
            return new Vector3(unrotated.x / lossyScale.x, unrotated.y / lossyScale.y, unrotated.z / lossyScale.z);
        }
    }
}