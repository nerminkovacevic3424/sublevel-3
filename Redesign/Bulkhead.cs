using UnityEngine;
using System.Collections.Generic;

namespace HorrorGame.Interaction
{
    // Fit a louvred vent and riveted kick plate to both faces of standard swinging doors.
    // The hardware follows the original hinge, leaving gameplay colliders untouched.
    public static class Bulkhead
    {
        public static void Fit(Transform hinge)
        {
            var leaf=hinge.Find("Panel");
            if (!leaf || !leaf.TryGetComponent<MeshRenderer>(out var panel)) return;
            var dims=leaf.localScale;
            if(dims.x<.85f || dims.x>1.5f || dims.y<1.8f || dims.z>.15f) return;
            var frame=new GameObject("Pressure grille",typeof(MeshFilter),typeof(MeshRenderer));
            frame.transform.SetParent(hinge,false);
            frame.transform.localPosition=leaf.localPosition;
            frame.transform.localRotation=leaf.localRotation;
            var mesh=Build(dims);
            frame.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=frame.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=panel.sharedMaterial;
            var finish=new MaterialPropertyBlock();
            finish.SetColor("_BaseColor",new Color(.38f,.43f,.42f));
            finish.SetFloat("_Smoothness",.65f);
            renderer.SetPropertyBlock(finish);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            frame.AddComponent<HardwareLifetime>().owned=mesh;
        }
        static Mesh Build(Vector3 size)
        {
            var pieces=new List<CombineInstance>();
            var box=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            float w=size.x,h=size.y;
            foreach(float face in new[]{-1f,1f})
            {
                void Bar(float x,float y,float depth,float width,float height,float length,float angle=0)
                {
                    var pos=new Vector3(x,y,face*(size.z*.5f+depth));
                    var turn=Quaternion.Euler(face*angle,0,0);
                    pieces.Add(new CombineInstance { mesh=box,transform=Matrix4x4.TRS(pos,turn,new Vector3(width,height,length)) });
                }
                Bar(0,-h*.395f,.004f,w*.91f,.255f,.012f);
                for(int i=-1;i<=1;i++)
                {
                    Bar(w*.392f*i,-h*.395f-.093f,.014f,.021f,.021f,.01f);
                    Bar(w*.392f*i,-h*.395f+.093f,.014f,.021f,.021f,.01f);
                }
                float y=h*.245f;
                Bar(0,y,.003f,w*.52f,.242f,.008f);
                for(int i=-3;i<=3;i++) Bar(0,y+i*.029f,.021f,w*.47f,.012f,.038f,29f);
                foreach(int side in new[]{-1,1})
                {
                    Bar(w*.245f*side,y,.015f,.019f,.24f,.039f);
                    Bar(0,y+side*.118f,.013f,w*.52f,.016f,.033f);
                    for(int i=0;i<3;i++) Bar(-w*.48f,(i-1)*h*.36f,.012f,.034f,.13f,.044f);
                }
            }
            var result=new Mesh { name="Cast iron" };
            result.CombineMeshes(pieces.ToArray(),true,true);
            result.UploadMeshData(true);
            return result;
        }
    }
}
