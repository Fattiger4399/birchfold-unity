using UnityEngine;

namespace Birchfold.Chapter2
{
    public sealed class BlackanvilTraveler : MonoBehaviour
    {
        public Transform leftLeg, rightLeg, leftArm, rightArm;
        Vector3 previous;
        float phase, stride;

        void OnEnable() => previous=transform.position;
        void LateUpdate()
        {
            var delta=transform.position-previous;
            previous=transform.position;
            float distance=new Vector2(delta.x,delta.z).magnitude;
            // Ground steps drive the gait. A warp or a fast haulage crossing has no footfalls.
            float dt=Time.deltaTime;
            bool walking=dt>0 && distance>.0005f && distance<7f*dt;
            if (walking) phase+=distance*4.4f;
            stride=Mathf.MoveTowards(stride,walking?1:0,dt*9);
            float swing=24f*stride*Mathf.Sin(phase);
            leftLeg.localRotation=Quaternion.Euler(swing,0,0);
            rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
            leftArm.localRotation=Quaternion.Euler(-.65f*swing,0,-8);
            rightArm.localRotation=Quaternion.Euler(.65f*swing,0,8);
        }
    }
}
