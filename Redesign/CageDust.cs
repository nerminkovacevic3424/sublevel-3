using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    // One UI mesh, no per-particle GameObjects. Time remains live while the menu pauses gameplay.
    public sealed class CageDust : MaskableGraphic
    {
        float elapsed;
        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r=rectTransform.rect;
            for (int i=1;i<115;i++)
            {
                float depth=Mathf.Repeat(i*.61803f,1f);
                float t=elapsed*(.4f+depth*.75f);
                float x=Mathf.Repeat(i*.754877f+.006f*t+.025f*Mathf.Sin(t*.29f+i),1f);
                float y=Mathf.Repeat(i*.56984f-.016f*t+.01f*Mathf.Cos(t*.51f+i),1f);
                float a=Mathf.SmoothStep(0f,.55f,Mathf.Sin(y*Mathf.PI)*(.5f+.5f*Mathf.Sin(i+1.3f*t)));
                float size=.55f+depth*1.6f;
                Vector2 p=new Vector2(r.x+x*r.width,r.y+y*r.height);
                Color32 tint=new Color(.83f,.92f,.8f,a*(x<.45f?.26f:.8f));
                int k=mesh.currentVertCount;
                mesh.AddVert(p+Vector2.up*size,tint,Vector2.zero);
                mesh.AddVert(p+Vector2.right*size*.68f,tint,Vector2.zero);
                mesh.AddVert(p-Vector2.up*size,tint,Vector2.zero);
                mesh.AddVert(p-Vector2.right*size*.68f,tint,Vector2.zero);
                mesh.AddTriangle(k,k+1,k+2); mesh.AddTriangle(k,k+2,k+3);
            }
        }
    }
}
