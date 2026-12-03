using UnityEngine;

namespace Sin.BattleVfx
{
    [RequireComponent(typeof(Renderer))]
    public sealed class DeploySolver : MonoBehaviour
    {
        static readonly int Amount = Shader.PropertyToID("_DissolveAmount");
        Renderer target;
        MaterialPropertyBlock block;
        float current, goal;
        public bool IsDeployed => goal == 0;

        void Awake() { target = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); }
        public void SetDeployed(bool deployed) => goal = deployed ? 0 : 1;

        public void SetImmediate(bool deployed)
        {
            SetDeployed(deployed);
            Apply(goal);
        }

        void Update()
        {
            if (current != goal) Apply(Mathf.MoveTowards(current, goal, Time.unscaledDeltaTime / .4f));
        }

        void Apply(float amount)
        {
            current = amount;
            target.GetPropertyBlock(block);
            block.SetFloat(Amount, current);
            target.SetPropertyBlock(block);
        }
    }
}
