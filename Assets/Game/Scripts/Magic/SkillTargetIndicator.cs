using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Player
{
    public sealed class SkillTargetIndicator : MonoBehaviour
    {
        private const int Segments = 96;
        private Mesh mesh;
        private Material material;
        private MeshRenderer area;
        private LineRenderer range;
        private Color accent;
        private Color[] colors;
        private float radius;

        public void Configure(float value, Color color, SpriteRenderer reference)
        {
            accent = color; radius = Mathf.Max(0.1f,value);
            if (mesh == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                mesh = new Mesh {name="Skill target circle"};
                gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                area=gameObject.AddComponent<MeshRenderer>();area.sharedMaterial=material;
                var go=new GameObject("Cast range");go.transform.SetParent(transform,false);
                range=go.AddComponent<LineRenderer>();range.sharedMaterial=material;
                range.useWorldSpace=true;range.loop=true;range.positionCount=Segments;
                range.widthMultiplier=0.018f;range.numCornerVertices=0;
            }
            area.sortingLayerID=range.sortingLayerID=reference!=null?reference.sortingLayerID:0;
            area.sortingOrder=reference!=null?reference.sortingOrder-1:1;
            range.sortingOrder=area.sortingOrder;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int i=0;i<Segments;i++)
            {
                float a=i*Mathf.PI*2f/Segments,b=(i+1)*Mathf.PI*2f/Segments;
                var va=new Vector3(Mathf.Cos(a),Mathf.Sin(a));var vb=new Vector3(Mathf.Cos(b),Mathf.Sin(b));
                int n=vertices.Count;
                vertices.Add(Vector3.zero);vertices.Add(va*radius);vertices.Add(vb*radius);
                vertices.Add(va*radius);vertices.Add(vb*radius);
                vertices.Add(va*(radius-0.035f));vertices.Add(vb*(radius-0.035f));
                triangles.AddRange(new[]{n,n+1,n+2,n+3,n+5,n+4,n+4,n+5,n+6});
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            colors=new Color[vertices.Count];
        }

        public void Show(Vector2 point, Vector2 origin, float castRange, bool valid)
        {
            if (transform.parent != null)
            {
                Vector3 scale=transform.parent.lossyScale;
                transform.localScale=new Vector3(1f/Mathf.Max(0.001f,Mathf.Abs(scale.x)),1f/Mathf.Max(0.001f,Mathf.Abs(scale.y)),1f/Mathf.Max(0.001f,Mathf.Abs(scale.z)));
            }
            transform.position=new Vector3(point.x,point.y,0f);
            Color color=valid?accent:new Color(1f,0.22f,0.22f);
            var fill=new Color(color.r,color.g,color.b,0.055f);
            var edge=Color.Lerp(color,Color.white,0.2f);edge.a=0.8f;
            for(int i=0;i<colors.Length;i++)colors[i]=i%7<3?fill:edge;
            mesh.colors=colors;
            range.startColor=range.endColor=new Color(accent.r,accent.g,accent.b,0.16f);
            for(int i=0;i<Segments;i++)
            {
                float a=i*Mathf.PI*2f/Segments;
                range.SetPosition(i,new Vector3(origin.x+Mathf.Cos(a)*castRange,origin.y+Mathf.Sin(a)*castRange,0f));
            }
        }
        private void OnDestroy()
        {
            if(mesh!=null) {if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
            if(material!=null) {if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
        }
    }
}
