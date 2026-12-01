using UnityEngine;

namespace Birchfold
{
    public static class BirchfoldSpace
    {
        public static Vector3 BlenderToUnityPos(float x, float y, float z) => new Vector3(x, z, y);

        // The basis exchange H has determinant -1, so rotation axes are -H(axis). R = Rz Ry Rx.
        public static Quaternion Rotation(float x, float y, float z) =>
            Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.up) *
            Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.forward) *
            Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right);

        public static Matrix4x4 TRS(float x,float y,float z,float rx,float ry,float rz,float sx,float sy,float sz) =>
            Matrix4x4.TRS(BlenderToUnityPos(x,y,z), Rotation(rx,ry,rz), BlenderToUnityPos(sx,sy,sz));
    }
}
