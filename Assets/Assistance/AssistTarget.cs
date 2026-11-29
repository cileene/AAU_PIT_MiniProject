using System.Collections.Generic;
using UnityEngine;

namespace assistance
{
    public class AssistTarget : MonoBehaviour
    {
        static readonly List<AssistTarget> Active = new();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static AssistTarget Current => Active.Count > 0 ? Active[0] : null;

        public Color highlightColor = new(1f, 0.85f, 0.2f);
        public float pulseSpeed = 4f;

        Renderer[] renderers;
        MaterialPropertyBlock block;
        bool highlighted;

        public Vector3 Center
        {
            get
            {
                if (renderers == null || renderers.Length == 0) return transform.position;
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                return bounds.center;
            }
        }

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        void OnEnable() => Active.Add(this);

        void OnDisable()
        {
            Active.Remove(this);
            SetHighlight(false);
        }

        public void SetHighlight(bool on)
        {
            if (highlighted == on) return;
            highlighted = on;
            if (on) return;
            block.Clear();
            foreach (var r in renderers)
                for (int i = 0; i < r.sharedMaterials.Length; i++) r.SetPropertyBlock(block, i);
        }

        void Update()
        {
            if (!highlighted) return;
            float pulse = 0.35f + 0.35f * Mathf.Sin(Time.time * pulseSpeed);
            foreach (var r in renderers)
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i] || !materials[i].HasProperty(BaseColor)) continue;
                    block.SetColor(BaseColor, Color.Lerp(materials[i].GetColor(BaseColor), highlightColor, pulse));
                    r.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
