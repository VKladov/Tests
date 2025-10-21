using System;
using System.Runtime.InteropServices;
using UnityEngine;

public class ArrowsRenderer : MonoBehaviour
{
    [SerializeField] private Vector3[] _positions;
    [SerializeField] private Quaternion[] _rotations;
    [SerializeField] private Color[] _colors;
    [SerializeField] private Transform _player;
    [SerializeField] private Mesh mesh;
    [SerializeField] private Material material;
    [SerializeField] private float _tiltAngle = 45f;

    private Matrix4x4[] _data;
    private Vector4[] _colorVectors;
    private RenderParams _renderParams;
    private MaterialPropertyBlock _materialPropertyBlock;

    void Start()
    {
        int instancesCount = _positions.Length;
        _data = new Matrix4x4[instancesCount];
        _colorVectors = new Vector4[instancesCount];
        _renderParams = new RenderParams(material) { layer = gameObject.layer };
        _materialPropertyBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        for (int i = 0; i < _positions.Length; i++)
        {
            var rotation = i == _positions.Length - 1 ? 
                GetQuaternion((_positions[i] - _positions[i - 1]).normalized, Vector3.up) : 
                GetQuaternion((_positions[i + 1] - _positions[i]).normalized, Vector3.up);
            
            var matrix = Matrix4x4.TRS(_positions[i], rotation, Vector3.one);
            _data[i] = matrix;
            _colorVectors[i] = new Vector4(_colors[i].r, _colors[i].g, _colors[i].b, _colors[i].a);
        }
        
        _materialPropertyBlock.SetVectorArray("_Color", _colorVectors);
        _renderParams.matProps = _materialPropertyBlock;
        
        Graphics.RenderMeshInstanced(
            _renderParams,
            mesh,
            0,
            _data,
            _data.Length
        );
    }
    
    private Quaternion GetQuaternion(Vector3 forward, Vector3 normal)
    {
        var q = Quaternion.LookRotation(forward, normal);
        var right = Vector3.Cross(normal, forward).normalized;
        return Quaternion.AngleAxis(_tiltAngle, right) * q;
    }

    private void OnDrawGizmos()
    {
        if (_positions == null)
        {
            return;
        }

        Gizmos.color = Color.blue;
        for (int i = 0; i < _positions.Length; i++)
        {
            Gizmos.DrawSphere(_positions[i], 0.1f);
        }
    }
}
